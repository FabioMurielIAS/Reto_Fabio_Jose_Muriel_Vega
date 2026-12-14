using Lumina.Compartido.Datos;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Api.Infraestructura;

public static class Persistencia
{
    public const string NombreConexion = "Lumina";

    /// <summary>
    /// Registra el DbContext contra PostgreSQL (Npgsql) con nombres snake_case.
    /// - La cadena se resuelve al crear el contexto (no al arrancar), para que las pruebas puedan sobrescribirla.
    /// - Las migraciones viven en el host, que es el único proyecto que ve el modelo completo de todos los módulos.
    /// - Sin EnableRetryOnFailure a propósito: la redención abre su propia transacción y un reintento
    ///   automático a mitad de ella es justo lo que no se quiere (D-08).
    /// </summary>
    public static IServiceCollection AgregarPersistencia(this IServiceCollection servicios)
    {
        servicios.AddDbContext<LuminaDbContext>((proveedor, opciones) =>
        {
            var configuracion = proveedor.GetRequiredService<IConfiguration>();
            var cadena = configuracion.GetConnectionString(NombreConexion)
                ?? throw new InvalidOperationException(
                    $"Falta la cadena de conexión 'ConnectionStrings:{NombreConexion}' " +
                    $"(variable de entorno ConnectionStrings__{NombreConexion}).");
            Configurar(opciones, cadena);
        });

        return servicios;
    }

    /// <summary>Configuración única de EF; la reusan la API y las pruebas.</summary>
    public static DbContextOptionsBuilder Configurar(DbContextOptionsBuilder opciones, string cadena) =>
        opciones
            .UseNpgsql(cadena, npgsql => npgsql.MigrationsAssembly(typeof(Persistencia).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention();

    /// <summary>Aplica las migraciones pendientes y carga los datos de 4.1 si la base está vacía.</summary>
    public static async Task PrepararBaseDeDatosAsync(this WebApplication app)
    {
        await using var alcance = app.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<LuminaDbContext>();
        await db.Database.MigrateAsync();
        await Semilla.CargarSiVaciaAsync(db);
    }
}
