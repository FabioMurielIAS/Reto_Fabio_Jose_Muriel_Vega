using System.Security.Claims;
using Lumina.Compartido.Contratos;
using Lumina.Compartido.Datos;
using Lumina.Compartido.Http;
using Lumina.Compartido.Seguridad;
using Lumina.Compartido.Tiempo;
using Lumina.Puntos.Datos;
using Lumina.Puntos.Dominio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Puntos.ConsultarSaldo;

public sealed record EnTransitoRespuesta(string Lote, int Puntos, DateTimeOffset DisponibleDesde);

public sealed record PorVencerRespuesta(string Lote, int Puntos, DateTimeOffset Vence);

/// <summary>Respuesta 200 del contrato 4.2 (se serializa en snake_case).</summary>
public sealed record SaldoRespuesta(
    string Asesora,
    int Disponible,
    IReadOnlyList<EnTransitoRespuesta> EnTransito,
    IReadOnlyList<PorVencerRespuesta> PorVencer,
    IReadOnlyList<RedencionContrato> RedencionesRecientes,
    DateTimeOffset CalculadoEn);

/// <summary>Slice GET /api/v1/asesoras/{codigo}/puntos.</summary>
public static class ConsultarSaldoEndpoint
{
    public const int MaximoRedencionesRecientes = 10;

    public static void Mapear(IEndpointRouteBuilder rutas) =>
        rutas.MapGet("/api/v1/asesoras/{codigo}/puntos", ManejarAsync)
            .RequireAuthorization()
            .WithName("ConsultarSaldo")
            .WithTags("Puntos")
            .Produces<SaldoRespuesta>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

    internal static async Task<IResult> ManejarAsync(
        string codigo,
        ClaimsPrincipal usuario,
        LuminaDbContext db,
        TimeProvider reloj,
        IRedencionesRecientes redencionesRecientes,
        CancellationToken ct)
    {
        var sesion = Sesion.Desde(usuario);
        var asesora = await db.Set<AsesoraEntidad>().AsNoTracking()
            .Where(a => a.Codigo == codigo)
            .Select(a => new { a.Codigo, a.Centro })
            .SingleOrDefaultAsync(ct);

        if (asesora is null || !PuedeVer(sesion, asesora.Codigo, asesora.Centro))
        {
            return Resultados.NoEncontrado();
        }

        var ahora = HoraColombia.AhoraAlSegundo(reloj);

        // Acotado: solo lotes con puntos que aún no vencen (índice asesora, vence). El dominio afina el borde exacto.
        var desde = ahora.AddSeconds(-1);
        var lotes = await db.Set<LoteEntidad>().AsNoTracking()
            .Where(l => l.Asesora == asesora.Codigo && l.Restante > 0 && l.Vence >= desde)
            .ToListAsync(ct);

        var saldo = CalculoSaldo.Calcular(lotes.Select(l => l.ADominio()), ahora);
        var recientes = await redencionesRecientes.ObtenerAsync(asesora.Codigo, MaximoRedencionesRecientes, ct);

        return Results.Ok(new SaldoRespuesta(
            asesora.Codigo,
            saldo.Disponible,
            saldo.EnTransito.Select(l => new EnTransitoRespuesta(l.Lote, l.Puntos, HoraColombia.ALocal(l.DisponibleDesde))).ToList(),
            saldo.PorVencer.Select(l => new PorVencerRespuesta(l.Lote, l.Puntos, HoraColombia.ALocal(l.Vence))).ToList(),
            recientes,
            ahora));
    }

    /// <summary>Ley 1581: la asesora solo se ve a sí misma; el auxiliar, solo a las asesoras de su centro.</summary>
    internal static bool PuedeVer(Sesion sesion, string codigoAsesora, string centroAsesora) =>
        (sesion.EsAsesora && sesion.Usuario == codigoAsesora) ||
        (sesion.EsAuxiliar && sesion.Centro == centroAsesora);
}
