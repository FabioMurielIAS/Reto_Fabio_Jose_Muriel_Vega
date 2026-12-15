using System.Text.Json;
using Lumina.Compartido.Contratos;
using Lumina.Compartido.Datos;
using Lumina.Compartido.Http;
using Lumina.Compartido.Seguridad;
using Lumina.Compartido.Tiempo;
using Lumina.Puntos.Datos;
using Lumina.Puntos.Dominio;
using Lumina.Redenciones.Consultas;
using Lumina.Redenciones.Datos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Lumina.Redenciones.Redimir;

public static class CodigosConflicto
{
    public const string SaldoInsuficiente = "SALDO_INSUFICIENTE";
    public const string SinExistencias = "SIN_EXISTENCIAS";
    public const string AsesoraInactiva = "ASESORA_INACTIVA";
}

/// <summary>
/// Redención atómica, sin doble gasto e idempotente. Todo ocurre en UNA transacción (READ COMMITTED) con candados en
/// orden fijo: clave de idempotencia → asesora → premio del centro. Cualquier 4xx o excepción hace ROLLBACK completo.
/// </summary>
internal sealed class RedimirHandler(LuminaDbContext db, TimeProvider reloj, IPuntoDeFalla puntoDeFalla, IOptions<JsonOptions> json)
{
    public static readonly TimeSpan VigenciaClave = TimeSpan.FromHours(24);

    public async Task<IResult> ManejarAsync(Sesion sesion, SolicitudRedencion solicitud, Guid clave, CancellationToken ct)
    {
        var ahora = HoraColombia.AhoraAlSegundo(reloj);
        var hash = solicitud.Hash();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // 1) Idempotencia. La PK (asesora, clave) hace de candado: un reenvío simultáneo espera aquí a que el primero termine.
        var previa = await ReservarClaveAsync(sesion.Usuario, clave, hash, ahora, ct);
        if (previa is not null)
        {
            return previa;
        }

        // 2) Candado por asesora: serializa sus redenciones, así sus lotes no se leen ni se gastan dos veces.
        var asesora = await db.Set<AsesoraEntidad>()
            .FromSql($"SELECT * FROM asesora WHERE codigo = {sesion.Usuario} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);
        if (asesora is null)
        {
            return Results.Forbid();
        }

        // 3) Catálogo de la campaña vigente en el centro de la sesión (400: es un dato que la tableta debe corregir).
        var calendario = await db.CargarCalendarioAsync(ct);
        var vigente = calendario.Vigente(ahora);
        var premio = vigente is null
            ? null
            : await db.Set<PremioCentroEntidad>().AsNoTracking()
                .SingleOrDefaultAsync(p => p.Campana == vigente.Codigo && p.Centro == sesion.Centro && p.Premio == solicitud.Premio, ct);
        if (premio is null)
        {
            return Resultados.Validacion("premio", $"El premio {solicitud.Premio} no está en el catálogo vigente de {sesion.Centro}.");
        }

        // 4) Asesora activa.
        if (!ReglaActividad.EsActiva(asesora.UltimaCampanaFacturada, calendario, ahora))
        {
            return Resultados.Conflicto(CodigosConflicto.AsesoraInactiva,
                "No tienes pedidos facturados en las dos últimas campañas cerradas; acércate al auxiliar del centro.");
        }

        // 5) Existencias: verificación previa SIN candado (lectura del paso 3). El descuento real y atómico es el último
        //    paso antes del COMMIT, para no retener el candado de la fila del premio (la más disputada) durante toda la
        //    transacción: con 40 tabletas sobre el mismo premio, retenerlo serializaba todo (p95 598 ms → ver D-33).
        if (premio.Existencias < solicitud.Cantidad)
        {
            return SinExistencias(premio.Premio, solicitud.Cantidad);
        }

        // 6) Saldo y plan de consumo (primero el lote que vence antes). Los lotes están protegidos por el candado de la asesora.
        var puntos = premio.PuntosUnidad * solicitud.Cantidad;
        var lotes = await db.Set<LoteEntidad>()
            .Where(l => l.Asesora == asesora.Codigo && l.Restante > 0)
            .ToListAsync(ct);
        var plan = PlanificadorConsumo.Planificar(lotes.Select(l => l.ADominio()), puntos, ahora);
        if (!plan.Alcanza)
        {
            return Resultados.Conflicto(CodigosConflicto.SaldoInsuficiente,
                $"Necesitas {puntos} puntos y tienes {plan.Disponible} disponibles; elige otro premio o una cantidad menor.");
        }

        // 7) Aplicar: descontar lotes y registrar la redención con su trazabilidad.
        foreach (var consumo in plan.Consumos)
        {
            lotes.Single(l => l.Codigo == consumo.Lote).Restante -= consumo.Puntos;
        }

        var redencion = new RedencionEntidad
        {
            Asesora = asesora.Codigo,
            Centro = sesion.Centro,
            Canal = Canales.Centro,
            Premio = premio.Premio,
            Cantidad = solicitud.Cantidad,
            Puntos = puntos,
            SaldoDisponible = plan.SaldoRestante,
            FechaHora = ahora,
            Consumos = plan.Consumos.Select(c => new ConsumoEntidad { Lote = c.Lote, Puntos = c.Puntos, Vence = c.Vence }).ToList(),
        };
        db.Add(redencion);
        await db.SaveChangesAsync(ct);

        // 8) Guardar la respuesta 201 bajo la clave, en la misma transacción, y confirmar.
        var cuerpo = JsonSerializer.Serialize(RedencionesRecientes.AContrato(redencion), json.Value.SerializerOptions);
        await db.Set<IdempotenciaEntidad>()
            .Where(i => i.Asesora == sesion.Usuario && i.Clave == clave)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.RespuestaJson, cuerpo), ct);

        // 9) Descuento atómico de existencias, último antes del COMMIT. En READ COMMITTED, PostgreSQL reevalúa el WHERE
        //    tras esperar el candado de la fila: si otra tableta se llevó la unidad, afecta 0 filas → ROLLBACK de todo.
        var descontadas = await db.Set<PremioCentroEntidad>()
            .Where(p => p.Campana == premio.Campana && p.Centro == premio.Centro && p.Premio == premio.Premio && p.Existencias >= solicitud.Cantidad)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Existencias, p => p.Existencias - solicitud.Cantidad), ct);
        if (descontadas == 0)
        {
            return SinExistencias(premio.Premio, solicitud.Cantidad);
        }

        puntoDeFalla.DespuesDeDescontarExistencias();

        await tx.CommitAsync(ct);
        return Creada(cuerpo);
    }

    /// <summary>
    /// Inserta la clave o, si ya existe, resuelve: misma solicitud → respuesta original; otro cuerpo → 400;
    /// clave de más de 24 h → se descarta y se trata como nueva. Devuelve null si hay que seguir con la redención.
    /// </summary>
    private async Task<IResult?> ReservarClaveAsync(string asesora, Guid clave, string hash, DateTimeOffset ahora, CancellationToken ct)
    {
        if (await InsertarClaveAsync(asesora, clave, hash, ahora, ct))
        {
            return null;
        }

        var existente = await db.Set<IdempotenciaEntidad>().AsNoTracking()
            .SingleAsync(i => i.Asesora == asesora && i.Clave == clave, ct);

        if (ahora - existente.CreadaEn >= VigenciaClave)
        {
            await db.Set<IdempotenciaEntidad>().Where(i => i.Asesora == asesora && i.Clave == clave).ExecuteDeleteAsync(ct);
            await InsertarClaveAsync(asesora, clave, hash, ahora, ct);
            return null;
        }

        if (existente.HashCuerpo != hash)
        {
            return Resultados.Validacion(ValidacionSolicitud.CabeceraIdempotencia,
                "Esta clave ya se usó con otra solicitud; genera una clave nueva para una redención distinta.");
        }

        // Solo se guardan respuestas 201 confirmadas (S-07): si existe la fila, tiene respuesta.
        return Creada(existente.RespuestaJson ?? throw new InvalidOperationException("Clave de idempotencia sin respuesta."));
    }

    private async Task<bool> InsertarClaveAsync(string asesora, Guid clave, string hash, DateTimeOffset ahora, CancellationToken ct)
    {
        var creada = ahora.ToUniversalTime(); // Npgsql exige UTC en timestamptz; el SQL crudo no pasa por el conversor del modelo.
        var filas = await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO idempotencia (asesora, clave, hash_cuerpo, respuesta_json, creada_en)
            VALUES ({asesora}, {clave}, {hash}, NULL, {creada})
            ON CONFLICT (asesora, clave) DO NOTHING
            """, ct);
        return filas == 1;
    }

    private static IResult SinExistencias(string premio, int cantidad) =>
        Resultados.Conflicto(CodigosConflicto.SinExistencias,
            $"No quedan {cantidad} unidad(es) de {premio} en este centro; elige otro premio o una cantidad menor.");

    private static IResult Creada(string cuerpo) =>
        Results.Content(cuerpo, "application/json; charset=utf-8", statusCode: StatusCodes.Status201Created);
}
