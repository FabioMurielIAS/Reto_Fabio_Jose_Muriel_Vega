using Testcontainers.PostgreSql;

namespace Lumina.Api.Tests.Infraestructura;

/// <summary>
/// Un único contenedor de PostgreSQL por ejecución de pruebas (compartido por la colección "Postgres").
/// Más adelante (tarea 3.2) aquí se crea la base plantilla sembrada y se clonan bases aisladas con CREATE DATABASE ... TEMPLATE.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17-alpine")
        .Build();

    public string CadenaDeConexion => _contenedor.GetConnectionString();

    public Task InitializeAsync() => _contenedor.StartAsync();

    public Task DisposeAsync() => _contenedor.DisposeAsync().AsTask();
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionPostgres : ICollectionFixture<PostgresFixture>
{
    public const string Nombre = "Postgres";
}
