using Lumina.Compartido.Modulos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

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
    protected override void ConfigureConventions(ModelConfigurationBuilder configuracion)
    {
        // timestamptz en Npgsql exige DateTimeOffset en UTC al escribir: se normaliza aquí, una vez, para todo el modelo.
        configuracion.Properties<DateTimeOffset>().HaveConversion<AUtc>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var modulo in modulos)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(modulo.EnsambladoDeDatos);
            modulo.ConfigurarModelo(modelBuilder);
        }
    }

    private sealed class AUtc() : ValueConverter<DateTimeOffset, DateTimeOffset>(v => v.ToUniversalTime(), v => v);
}
