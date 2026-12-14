using Lumina.Api.Infraestructura;
using Lumina.Compartido.Datos;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Lumina.Api.Tests.Infraestructura;

/// <summary>
/// Un único contenedor de PostgreSQL por ejecución. Al iniciar crea la base plantilla "semilla" (migrada y con los
/// datos de 4.1); cada prueba que necesita aislamiento la clona con CREATE DATABASE ... TEMPLATE, que tarda milisegundos.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string Plantilla = "semilla";

    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        await EjecutarAdminAsync($"CREATE DATABASE {Plantilla}");

        await using (var db = CrearContexto(CadenaPara(Plantilla)))
        {
            await db.Database.MigrateAsync();
            await Semilla.CargarSiVaciaAsync(db);
        }

        // Una plantilla no se puede clonar con conexiones abiertas: se vacía el pool.
        NpgsqlConnection.ClearAllPools();
    }

    public Task DisposeAsync() => _contenedor.DisposeAsync().AsTask();

    /// <summary>Base nueva con los datos iniciales ya cargados, aislada de las demás pruebas.</summary>
    public async Task<string> CrearBaseSembradaAsync()
    {
        var nombre = NombreNuevo();
        await EjecutarAdminAsync($"CREATE DATABASE {nombre} TEMPLATE {Plantilla}");
        return CadenaPara(nombre);
    }

    /// <summary>Base nueva sin esquema ni datos.</summary>
    public async Task<string> CrearBaseVaciaAsync()
    {
        var nombre = NombreNuevo();
        await EjecutarAdminAsync($"CREATE DATABASE {nombre}");
        return CadenaPara(nombre);
    }

    public static LuminaDbContext CrearContexto(string cadena)
    {
        var opciones = new DbContextOptionsBuilder<LuminaDbContext>();
        Persistencia.Configurar(opciones, cadena);
        return new LuminaDbContext(opciones.Options, ModulosRegistrados.Todos());
    }

    private static string NombreNuevo() => $"t_{Guid.NewGuid():N}";

    private string CadenaPara(string baseDeDatos) =>
        new NpgsqlConnectionStringBuilder(_contenedor.GetConnectionString()) { Database = baseDeDatos }.ConnectionString;

    private async Task EjecutarAdminAsync(string sql)
    {
        await using var conexion = new NpgsqlConnection(_contenedor.GetConnectionString());
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionPostgres : ICollectionFixture<PostgresFixture>
{
    public const string Nombre = "Postgres";
}
