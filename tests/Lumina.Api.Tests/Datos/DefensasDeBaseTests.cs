using Lumina.Api.Tests.Infraestructura;
using Lumina.Puntos.Datos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lumina.Api.Tests.Datos;

/// <summary>Las invariantes críticas también las defiende la base, no solo el código (tarea 3.1).</summary>
[Collection(ColeccionPostgres.Nombre)]
public sealed class DefensasDeBaseTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData("UPDATE redencion SET puntos = 1")]
    [InlineData("DELETE FROM redencion")]
    [InlineData("UPDATE consumo SET puntos = 1")]
    [InlineData("DELETE FROM consumo")]
    public async Task Redenciones_y_consumos_son_inmutables(string sql)
    {
        await using var db = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(sql));
        Assert.Contains("inmutable", error.MessageText);
    }

    [Theory]
    [InlineData("UPDATE premio_centro SET existencias = existencias - 2 WHERE premio = 'PR-318'", "ck_premio_centro_existencias")]
    [InlineData("UPDATE lote SET restante = -1 WHERE codigo = 'L-7'", "ck_lote_restante_en_rango")]
    [InlineData("UPDATE lote SET restante = puntos + 1 WHERE codigo = 'L-7'", "ck_lote_restante_en_rango")]
    public async Task Existencias_y_restantes_no_pueden_quedar_fuera_de_rango(string sql, string restriccion)
    {
        await using var db = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(sql));
        Assert.Equal(restriccion, error.ConstraintName);
    }

    [Fact]
    public async Task Cada_base_clonada_es_independiente()
    {
        await using var a = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());
        await using var b = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());

        await a.Database.ExecuteSqlRawAsync("UPDATE lote SET restante = 0 WHERE codigo = 'L-7'");

        Assert.Equal(0, await a.Set<LoteEntidad>().Where(l => l.Codigo == "L-7").Select(l => l.Restante).SingleAsync());
        Assert.Equal(820, await b.Set<LoteEntidad>().Where(l => l.Codigo == "L-7").Select(l => l.Restante).SingleAsync());
    }
}
