using System.Diagnostics;
using System.Net;
using Lumina.Api.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Lumina.Api.Tests.Rendimiento;

/// <summary>
/// Verificación no funcional (sección 6). Mide la API real (TestServer en memoria) contra PostgreSQL real:
/// incluye serialización, EF y base, pero no red ni gateway. Los umbrales son los del enunciado.
/// </summary>
[Collection(ColeccionPostgres.Nombre)]
[Trait("Categoria", "Rendimiento")]
public sealed class RendimientoTests(PostgresFixture postgres, ITestOutputHelper salida)
{
    [Fact]
    public async Task GET_saldo_p95_menor_a_300ms_con_3000_movimientos_de_historia()
    {
        await using var api = new LuminaApiFactory(await postgres.CrearBaseSembradaAsync());
        await using (var db = PostgresFixture.CrearContexto(api.CadenaDeConexion))
        {
            // 120 lotes + 1.440 redenciones + 1.440 consumos = 3.000 filas de historia (equivalente a los movimientos de la v1).
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO asesora (codigo, centro, ultima_campana_facturada) VALUES ('AS-90001', 'CS-PEI', 'C-16/2026');
                INSERT INTO lote (codigo, asesora, campana_origen, puntos, restante, abonado_en, disponible_desde, vence)
                SELECT 'P-' || g, 'AS-90001', 'C-16/2026', 2000,
                       CASE WHEN g > 110 THEN 500 ELSE 0 END,
                       timestamptz '2026-11-01 10:00-05', timestamptz '2026-11-03 10:00-05',
                       CASE WHEN g > 110 THEN timestamptz '2027-03-14 23:59:59-05' ELSE timestamptz '2026-10-18 23:59:59-05' END
                FROM generate_series(1, 120) g;
                INSERT INTO redencion (asesora, centro, canal, premio, cantidad, puntos, saldo_disponible, fecha_hora)
                SELECT 'AS-90001', 'CS-PEI', 'CENTRO', 'PR-422', 1, 150, 0, timestamptz '2025-01-01 08:00-05' + (g || ' hours')::interval
                FROM generate_series(1, 1440) g;
                INSERT INTO consumo (redencion_id, lote, puntos, vence)
                SELECT id, 'P-' || (row_number() OVER (ORDER BY id) % 110 + 1), 150, timestamptz '2026-10-18 23:59:59-05'
                FROM redencion WHERE asesora = 'AS-90001';
                ANALYZE;
                """);
        }

        api.FijarHora19Nov(9, 0);
        var cliente = api.ClienteComo("AS-90001");
        for (var i = 0; i < 10; i++)
        {
            await cliente.GetAsync("/api/v1/asesoras/AS-90001/puntos"); // calentamiento (JIT, pool de conexiones)
        }

        var tiempos = new List<double>();
        for (var i = 0; i < 200; i++)
        {
            var reloj = Stopwatch.StartNew();
            var r = await cliente.GetAsync("/api/v1/asesoras/AS-90001/puntos");
            tiempos.Add(reloj.Elapsed.TotalMilliseconds);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        }

        var p95 = Percentil(tiempos, 95);
        salida.WriteLine($"GET saldo (3.000 movimientos, 200 peticiones): p50={Percentil(tiempos, 50):F1} ms, p95={p95:F1} ms, máx={tiempos.Max():F1} ms");
        Assert.True(p95 <= 300, $"p95 del GET = {p95:F1} ms (umbral 300 ms)");
    }

    [Fact]
    public async Task POST_redencion_p95_menor_a_500ms_con_40_tabletas_concurrentes()
    {
        await using var api = new LuminaApiFactory(await postgres.CrearBaseSembradaAsync());
        await using (var db = PostgresFixture.CrearContexto(api.CadenaDeConexion))
        {
            // 41 asesoras activas con saldo; todas piden el mismo premio (peor caso: contienden por la misma fila de existencias).
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO asesora (codigo, centro, ultima_campana_facturada)
                SELECT 'AS-8' || lpad(g::text, 4, '0'), 'CS-PEI', 'C-16/2026' FROM generate_series(0, 40) g;
                INSERT INTO lote (codigo, asesora, campana_origen, puntos, restante, abonado_en, disponible_desde, vence)
                SELECT 'Q-' || g, 'AS-8' || lpad(g::text, 4, '0'), 'C-16/2026', 1000, 1000,
                       timestamptz '2026-11-01 10:00-05', timestamptz '2026-11-03 10:00-05', timestamptz '2027-03-14 23:59:59-05'
                FROM generate_series(0, 40) g;
                """);
        }

        api.FijarHora19Nov(9, 0);
        await api.ClienteComo("AS-80000").RedimirAsync("PR-422", 1, Guid.NewGuid()); // calentamiento (JIT)

        // Pool de conexiones caliente, como en producción: 40 lecturas concurrentes abren las 40 conexiones antes de medir.
        var clientes = Enumerable.Range(1, 40).Select(i => api.ClienteComo($"AS-8{i:D4}")).ToList();
        await Task.WhenAll(clientes.Select((c, i) => c.GetAsync($"/api/v1/asesoras/AS-8{i + 1:D4}/puntos")));
        var resultados = await Task.WhenAll(clientes.Select(async c =>
        {
            var reloj = Stopwatch.StartNew();
            var r = await c.RedimirAsync("PR-422", 1, Guid.NewGuid());
            return (r.StatusCode, Ms: reloj.Elapsed.TotalMilliseconds);
        }));

        Assert.All(resultados, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(200 - 41, await Instantanea.ExistenciasAsync(api.CadenaDeConexion, "PR-422"));

        var tiempos = resultados.Select(r => r.Ms).ToList();
        var p95 = Percentil(tiempos, 95);
        salida.WriteLine($"POST redención (40 concurrentes, mismo premio): p50={Percentil(tiempos, 50):F1} ms, p95={p95:F1} ms, máx={tiempos.Max():F1} ms");
        Assert.True(p95 <= 500, $"p95 del POST = {p95:F1} ms (umbral 500 ms)");
    }

    private static double Percentil(List<double> valores, int percentil)
    {
        var ordenados = valores.Order().ToList();
        var indice = (int)Math.Ceiling(percentil / 100.0 * ordenados.Count) - 1;
        return ordenados[Math.Clamp(indice, 0, ordenados.Count - 1)];
    }
}
