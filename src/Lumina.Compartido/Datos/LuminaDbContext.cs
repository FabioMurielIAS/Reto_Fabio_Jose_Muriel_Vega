using Lumina.Compartido.Modulos;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Compartido.Datos;

/// <summary>
/// Único DbContext del monolito. Cada módulo aporta sus tablas mediante <c>IEntityTypeConfiguration</c>
/// en su propio ensamblado; el contexto las descubre a través de <see cref="IModulo"/>.
/// Es uno solo a propósito: la redención cruza tablas de los dos módulos (asesora, lotes, existencias,
/// redención) en una sola transacción, y un contexto por módulo obligaría a compartir conexión y transacción a mano.
/// </summary>
public sealed class LuminaDbContext(DbContextOptions<LuminaDbContext> opciones, IEnumerable<IModulo> modulos)
    : DbContext(opciones)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var modulo in modulos)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(modulo.EnsambladoDeDatos);
        }
    }
}
