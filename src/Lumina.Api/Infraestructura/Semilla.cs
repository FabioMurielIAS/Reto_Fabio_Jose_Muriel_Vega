using Lumina.Compartido.Datos;
using Lumina.Compartido.Tiempo;
using Lumina.Puntos.Datos;
using Lumina.Puntos.Dominio;
using Lumina.Redenciones.Datos;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Api.Infraestructura;

/// <summary>
/// Datos iniciales de la sección 4.1, tal como están escritos. Vive en el host porque cruza los dos módulos.
/// Las fechas derivadas (disponible desde, vence) y los consumos históricos se calculan con las mismas reglas
/// del dominio que usa la API (S-05); las pruebas verifican los valores literales esperados.
/// </summary>
public static class Semilla
{
    public const string CentroPereira = "CS-PEI";
    public const string CampanaPremios = "C-17/2026";

    private static DateTimeOffset Co(int a, int m, int d, int h = 0, int min = 0) => HoraColombia.Crear(a, m, d, h, min);

    public static readonly IReadOnlyList<Campana> Calendario =
    [
        Campana.DeTresSemanas("C-09/2026", 1, new DateOnly(2026, 5, 25)),
        Campana.DeTresSemanas("C-10/2026", 2, new DateOnly(2026, 6, 15)),
        Campana.DeTresSemanas("C-11/2026", 3, new DateOnly(2026, 7, 6)),
        Campana.DeTresSemanas("C-12/2026", 4, new DateOnly(2026, 7, 27)),
        Campana.DeTresSemanas("C-13/2026", 5, new DateOnly(2026, 8, 17)),
        Campana.DeTresSemanas("C-14/2026", 6, new DateOnly(2026, 9, 7)),
        Campana.DeTresSemanas("C-15/2026", 7, new DateOnly(2026, 9, 28)),
        Campana.DeTresSemanas("C-16/2026", 8, new DateOnly(2026, 10, 19)),
        Campana.DeTresSemanas("C-17/2026", 9, new DateOnly(2026, 11, 9)),
        Campana.DeTresSemanas("C-18/2026", 10, new DateOnly(2026, 11, 30)),
        Campana.DeTresSemanas("C-01/2027", 11, new DateOnly(2026, 12, 21)),
        Campana.DeTresSemanas("C-02/2027", 12, new DateOnly(2027, 1, 11)),
        Campana.DeTresSemanas("C-03/2027", 13, new DateOnly(2027, 2, 1)),
        Campana.DeTresSemanas("C-04/2027", 14, new DateOnly(2027, 2, 22)),
    ];

    private static readonly (string Premio, string Descripcion, int Puntos, int Existencias)[] Premios =
    [
        ("PR-101", "Licuadora de 3 velocidades", 2400, 5),
        ("PR-205", "Juego de toallas x 4", 900, 12),
        ("PR-318", "Set de maquillaje de viaje", 600, 1),
        ("PR-422", "Bono de flete en el pedido de C-18", 150, 200),
    ];

    private static readonly (string Codigo, string Centro, string Ultima)[] Asesoras =
    [
        ("AS-10233", CentroPereira, "C-16/2026"),
        ("AS-20418", CentroPereira, "C-16/2026"),
        ("AS-31507", CentroPereira, "C-15/2026"),
        ("AS-40962", CentroPereira, "C-14/2026"),
        ("AS-45110", "CS-MZL", "C-16/2026"),
    ];

    private static readonly (string Lote, string Asesora, string Campana, int Puntos, DateTimeOffset Abonado)[] Lotes =
    [
        ("L-1", "AS-10233", "C-10/2026", 1100, Co(2026, 7, 14, 10, 20)),
        ("L-2", "AS-10233", "C-12/2026", 800, Co(2026, 8, 25, 16, 5)),
        ("L-3", "AS-10233", "C-11/2026", 1300, Co(2026, 9, 2, 11, 40)),
        ("L-4", "AS-10233", "C-16/2026", 700, Co(2026, 11, 18, 15, 0)),
        ("L-5", "AS-20418", "C-13/2026", 650, Co(2026, 9, 21, 9, 30)),
        ("L-6", "AS-20418", "C-15/2026", 400, Co(2026, 10, 27, 14, 10)),
        ("L-7", "AS-31507", "C-15/2026", 820, Co(2026, 10, 30, 17, 45)),
        ("L-8", "AS-31507", "C-09/2026", 300, Co(2026, 6, 30, 8, 15)),
        ("L-9", "AS-40962", "C-14/2026", 900, Co(2026, 10, 2, 12, 0)),
        ("L-10", "AS-45110", "C-16/2026", 500, Co(2026, 11, 12, 9, 0)),
    ];

    private static readonly (string Asesora, string Premio, int Cantidad, int Puntos, string Canal, string? Centro, DateTimeOffset Fecha)[] RedencionesAnteriores =
    [
        ("AS-10233", "PR-133", 1, 600, Canales.Centro, CentroPereira, Co(2026, 10, 26, 10, 10)),
        ("AS-10233", "PR-422", 2, 300, Canales.LineaTelefonica, null, Co(2026, 11, 8, 21, 30)),
    ];

    /// <summary>Carga los datos si la base está vacía. Idempotente: no hace nada si ya hay calendario.</summary>
    public static async Task CargarSiVaciaAsync(LuminaDbContext db, CancellationToken ct = default)
    {
        if (await db.Set<CampanaEntidad>().AnyAsync(ct))
        {
            return;
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var calendario = new Calendario(Calendario);

        db.AddRange(Calendario.Select(c => new CampanaEntidad { Codigo = c.Codigo, Orden = c.Orden, Inicio = c.Inicio, Cierre = c.Cierre }));
        db.AddRange(Asesoras.Select(a => new AsesoraEntidad { Codigo = a.Codigo, Centro = a.Centro, UltimaCampanaFacturada = a.Ultima }));
        db.AddRange(Premios.Select(p => new PremioCentroEntidad
        {
            Campana = CampanaPremios, Centro = CentroPereira, Premio = p.Premio, Descripcion = p.Descripcion, PuntosUnidad = p.Puntos, Existencias = p.Existencias,
        }));

        var lotes = Lotes.Select(l => LoteEntidad.Desde(ReglasLote.Abonar(l.Lote, l.Campana, l.Puntos, l.Abonado, calendario), l.Asesora, l.Campana)).ToList();
        db.AddRange(lotes);
        await db.SaveChangesAsync(ct);

        // Redenciones anteriores en orden de fecha, con la misma regla de consumo (S-05), sin validar actividad ni existencias.
        foreach (var r in RedencionesAnteriores.OrderBy(r => r.Fecha))
        {
            var lotesAsesora = lotes.Where(l => l.Asesora == r.Asesora).ToList();
            var plan = PlanificadorConsumo.Planificar(lotesAsesora.Select(l => l.ADominio()), r.Puntos, r.Fecha);
            if (!plan.Alcanza)
            {
                throw new InvalidOperationException($"La redención histórica de {r.Asesora} del {r.Fecha:yyyy-MM-dd} no tiene saldo.");
            }

            foreach (var consumo in plan.Consumos)
            {
                lotesAsesora.Single(l => l.Codigo == consumo.Lote).Restante -= consumo.Puntos;
            }

            db.Add(new RedencionEntidad
            {
                Asesora = r.Asesora,
                Centro = r.Centro,
                Canal = r.Canal,
                Premio = r.Premio,
                Cantidad = r.Cantidad,
                Puntos = r.Puntos,
                SaldoDisponible = plan.SaldoRestante,
                FechaHora = r.Fecha,
                Consumos = plan.Consumos.Select(c => new ConsumoEntidad { Lote = c.Lote, Puntos = c.Puntos, Vence = c.Vence }).ToList(),
            });
            await db.SaveChangesAsync(ct); // una por una: el número RD-xxxxxx sigue el orden de fecha
        }

        await tx.CommitAsync(ct);
    }
}
