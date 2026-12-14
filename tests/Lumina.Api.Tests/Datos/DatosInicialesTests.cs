using Lumina.Api.Infraestructura;
using Lumina.Api.Tests.Infraestructura;
using Lumina.Puntos.Datos;
using Lumina.Redenciones.Datos;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Api.Tests.Datos;

/// <summary>Spec datos-iniciales. Valores literales de 4.1, no recalculados.</summary>
[Collection(ColeccionPostgres.Nombre)]
public sealed class DatosInicialesTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Conteos_tras_la_carga()
    {
        await using var db = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());

        Assert.Equal(14, await db.Set<CampanaEntidad>().CountAsync());
        Assert.Equal(5, await db.Set<AsesoraEntidad>().CountAsync());
        Assert.Equal(10, await db.Set<LoteEntidad>().CountAsync());
        Assert.Equal(7470, await db.Set<LoteEntidad>().SumAsync(l => l.Puntos));

        var premios = await db.Set<PremioCentroEntidad>()
            .Where(p => p.Campana == "C-17/2026" && p.Centro == "CS-PEI")
            .OrderBy(p => p.Premio)
            .Select(p => new { p.Premio, p.PuntosUnidad, p.Existencias })
            .ToListAsync();
        Assert.Equal(
            [new { Premio = "PR-101", PuntosUnidad = 2400, Existencias = 5 }, new { Premio = "PR-205", PuntosUnidad = 900, Existencias = 12 },
             new { Premio = "PR-318", PuntosUnidad = 600, Existencias = 1 }, new { Premio = "PR-422", PuntosUnidad = 150, Existencias = 200 }],
            premios);
    }

    [Fact]
    public async Task Consumos_derivados_de_las_redenciones_anteriores()
    {
        await using var db = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());

        var redenciones = await db.Set<RedencionEntidad>().Include(r => r.Consumos).OrderBy(r => r.FechaHora).ToListAsync();

        Assert.Collection(redenciones,
            r =>
            {
                Assert.Equal(("RD-000001", 600, "CS-PEI", Canales.Centro), (r.Id, r.Puntos, r.Centro, r.Canal));
                Assert.Equal([("L-1", 600)], r.Consumos.Select(c => (c.Lote, c.Puntos)));
            },
            r =>
            {
                Assert.Equal(("RD-000002", 300, (string?)null, Canales.LineaTelefonica), (r.Id, r.Puntos, r.Centro, r.Canal));
                Assert.Equal([("L-1", 300)], r.Consumos.Select(c => (c.Lote, c.Puntos)));
            });

        var restantes = await db.Set<LoteEntidad>().Where(l => l.Asesora == "AS-10233").ToDictionaryAsync(l => l.Codigo, l => l.Restante);
        Assert.Equal(200, restantes["L-1"]);
        Assert.Equal(800, restantes["L-2"]);
        Assert.Equal(1300, restantes["L-3"]);
        Assert.Equal(700, restantes["L-4"]);
    }

    [Fact]
    public async Task Dos_cargas_en_bases_vacias_distintas_dan_el_mismo_estado()
    {
        var a = await CargarEnBaseVaciaAsync();
        var b = await CargarEnBaseVaciaAsync();

        Assert.Equal(a, b);
    }

    [Fact]
    public async Task La_carga_no_duplica_si_la_base_ya_tiene_datos()
    {
        await using var db = PostgresFixture.CrearContexto(await postgres.CrearBaseSembradaAsync());

        await Semilla.CargarSiVaciaAsync(db);

        Assert.Equal(10, await db.Set<LoteEntidad>().CountAsync());
        Assert.Equal(2, await db.Set<RedencionEntidad>().CountAsync());
    }

    private async Task<string> CargarEnBaseVaciaAsync()
    {
        await using var db = PostgresFixture.CrearContexto(await postgres.CrearBaseVaciaAsync());
        await db.Database.MigrateAsync();
        await Semilla.CargarSiVaciaAsync(db);

        var lotes = await db.Set<LoteEntidad>().OrderBy(l => l.Codigo)
            .Select(l => $"{l.Codigo}|{l.Asesora}|{l.Restante}|{l.DisponibleDesde:O}|{l.Vence:O}").ToListAsync();
        var existencias = await db.Set<PremioCentroEntidad>().OrderBy(p => p.Premio).Select(p => $"{p.Premio}|{p.Existencias}").ToListAsync();
        var redenciones = await db.Set<RedencionEntidad>().OrderBy(r => r.Id)
            .Select(r => $"{r.Id}|{r.Asesora}|{r.Puntos}|{r.SaldoDisponible}|{r.FechaHora:O}").ToListAsync();
        return string.Join("\n", lotes.Concat(existencias).Concat(redenciones));
    }
}
