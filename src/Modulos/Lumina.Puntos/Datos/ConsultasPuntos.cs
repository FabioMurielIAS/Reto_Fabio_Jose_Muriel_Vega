using Lumina.Compartido.Datos;
using Lumina.Puntos.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Puntos.Datos;

/// <summary>Lecturas del módulo Puntos que otros slices o módulos reutilizan.</summary>
public static class ConsultasPuntos
{
    /// <summary>El calendario son 14 filas de referencia: se lee entero (≈1 ms) en lugar de cachearlo y arriesgar datos viejos.</summary>
    public static async Task<Calendario> CargarCalendarioAsync(this LuminaDbContext db, CancellationToken ct) =>
        new((await db.Set<CampanaEntidad>().AsNoTracking().ToListAsync(ct)).Select(c => c.ADominio()));
}
