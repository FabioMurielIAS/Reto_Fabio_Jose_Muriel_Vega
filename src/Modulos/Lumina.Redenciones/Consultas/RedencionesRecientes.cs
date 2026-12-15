using Lumina.Compartido.Contratos;
using Lumina.Compartido.Datos;
using Lumina.Compartido.Tiempo;
using Lumina.Puntos.ConsultarSaldo;
using Lumina.Redenciones.Datos;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Redenciones.Consultas;

/// <summary>Implementa el puerto de Puntos: las N redenciones más recientes con sus consumos (índice asesora, fecha_hora desc).</summary>
internal sealed class RedencionesRecientes(LuminaDbContext db) : IRedencionesRecientes
{
    public async Task<IReadOnlyList<RedencionContrato>> ObtenerAsync(string asesora, int maximo, CancellationToken ct)
    {
        var filas = await db.Set<RedencionEntidad>().AsNoTracking()
            .Where(r => r.Asesora == asesora)
            .OrderByDescending(r => r.FechaHora).ThenByDescending(r => r.Id)
            .Take(maximo)
            .Include(r => r.Consumos)
            .AsSplitQuery()
            .ToListAsync(ct);

        return filas.Select(AContrato).ToList();
    }

    internal static RedencionContrato AContrato(RedencionEntidad r) => new(
        r.Id!,
        r.Asesora,
        r.Centro,
        r.Premio,
        r.Cantidad,
        r.Puntos,
        r.Consumos.OrderBy(c => c.Vence).ThenBy(c => c.Lote, StringComparer.Ordinal)
            .Select(c => new ConsumoContrato(c.Lote, c.Puntos, HoraColombia.ALocal(c.Vence))).ToList(),
        r.SaldoDisponible,
        HoraColombia.ALocal(r.FechaHora));
}
