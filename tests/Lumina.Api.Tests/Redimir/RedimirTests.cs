using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lumina.Api.Tests.Infraestructura;
using Lumina.Compartido.Seguridad;
using Lumina.Redenciones.Redimir;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Api.Tests.Redimir;

/// <summary>Spec redencion-premios: reglas y bordes (tareas 5.1 a 5.5). Cada prueba con su propia base.</summary>
[Collection(ColeccionPostgres.Nombre)]
public sealed class RedimirTests(PostgresFixture postgres)
{
    private async Task<LuminaApiFactory> ApiAsync(IPuntoDeFalla? falla = null)
    {
        var api = new LuminaApiFactory(await postgres.CrearBaseSembradaAsync(), falla);
        api.FijarHora19Nov(8, 30);
        return api;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<JsonElement>())!;

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) => (await JsonAsync(r)).GetProperty("codigo").GetString();

    private static async Task<List<string?>> CamposConErrorAsync(HttpResponseMessage r) =>
        (await JsonAsync(r)).GetProperty("errores").EnumerateArray().Select(e => e.GetProperty("campo").GetString()).ToList();

    [Fact]
    public async Task El_auxiliar_no_puede_redimir_403_y_no_cambia_nada()
    {
        await using var api = await ApiAsync();
        var antes = await Instantanea.TomarAsync(api.CadenaDeConexion);

        var r = await api.ClienteComo("AUX-PEI-01", Roles.AuxiliarCentro).RedimirAsync("PR-205", 1, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal(antes, await Instantanea.TomarAsync(api.CadenaDeConexion));
    }

    [Theory]
    [InlineData("""{"premio":"PR-205","cantidad":0}""")]
    [InlineData("""{"premio":"PR-205","cantidad":4}""")]
    [InlineData("""{"premio":"PR-205","cantidad":1.5}""")]
    [InlineData("""{"premio":"PR-205","cantidad":"2"}""")]
    [InlineData("""{"premio":"PR-205"}""")]
    public async Task Cantidad_invalida_responde_400_en_el_campo_cantidad(string cuerpo)
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-10233").EnviarCrudoAsync(cuerpo, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(["cantidad"], await CamposConErrorAsync(r));
    }

    [Theory]
    [InlineData("""{"premio":"XYZ","cantidad":1}""")]
    [InlineData("""{"premio":"PR-205; DROP TABLE lote","cantidad":1}""")]
    [InlineData("""{"premio":"PR-1234567","cantidad":1}""")]
    public async Task Premio_con_formato_invalido_responde_400_en_premio_sin_consultar_la_base(string cuerpo)
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-10233").EnviarCrudoAsync(cuerpo, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(["premio"], await CamposConErrorAsync(r));
    }

    [Fact]
    public async Task Campo_repetido_en_el_cuerpo_responde_400()
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-10233").EnviarCrudoAsync("""{"premio":"PR-205","cantidad":1,"cantidad":3}""", Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(["cuerpo"], await CamposConErrorAsync(r));
    }

    [Fact]
    public async Task Premio_fuera_del_catalogo_vigente_responde_400_en_premio()
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-10233").RedimirAsync("PR-133", 1, Guid.NewGuid()); // catálogo de C-16

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(["premio"], await CamposConErrorAsync(r));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no-es-un-uuid")]
    public async Task Clave_ausente_o_invalida_responde_400_en_Idempotency_Key(string? clave)
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-10233").EnviarCrudoAsync("""{"premio":"PR-205","cantidad":1}""", clave);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(["Idempotency-Key"], await CamposConErrorAsync(r));
    }

    [Fact]
    public async Task Json_mal_formado_responde_400_en_cuerpo()
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-10233").EnviarCrudoAsync("{premio:", Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("cuerpo", await CamposConErrorAsync(r));
    }

    [Fact]
    public async Task Redencion_exitosa_de_AS20418()
    {
        await using var api = await ApiAsync();

        var r = await api.ClienteComo("AS-20418").RedimirAsync("PR-318", 1, Guid.NewGuid());
        var json = await JsonAsync(r);

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.Equal(
            ["id", "asesora", "centro", "premio", "cantidad", "puntos", "consumos", "saldo_disponible", "fecha_hora"],
            json.EnumerateObject().Select(p => p.Name));
        Assert.Equal(600, json.GetProperty("puntos").GetInt32());
        Assert.Equal(450, json.GetProperty("saldo_disponible").GetInt32());
        Assert.Equal("CS-PEI", json.GetProperty("centro").GetString());
        Assert.Equal("2026-11-19T08:30:00-05:00", json.GetProperty("fecha_hora").GetString());
        var consumo = Assert.Single(json.GetProperty("consumos").EnumerateArray());
        Assert.Equal(("L-5", 600, "2027-01-10T23:59:59-05:00"),
            (consumo.GetProperty("lote").GetString(), consumo.GetProperty("puntos").GetInt32(), consumo.GetProperty("vence").GetString()));
        Assert.Equal(0, await Instantanea.ExistenciasAsync(api.CadenaDeConexion, "PR-318"));
        Assert.Equal(50, await Instantanea.RestanteAsync(api.CadenaDeConexion, "L-5"));
    }

    [Fact]
    public async Task Inactiva_y_sin_existencias_reporta_primero_ASESORA_INACTIVA()
    {
        await using var api = await ApiAsync();
        await using (var db = PostgresFixture.CrearContexto(api.CadenaDeConexion))
        {
            await db.Database.ExecuteSqlRawAsync("UPDATE premio_centro SET existencias = 0 WHERE premio = 'PR-318'");
        }

        var r = await api.ClienteComo("AS-40962").RedimirAsync("PR-318", 1, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(CodigosConflicto.AsesoraInactiva, await CodigoAsync(r));
    }

    [Fact]
    public async Task Falla_a_mitad_de_la_escritura_responde_500_y_no_deja_cambios()
    {
        await using var api = await ApiAsync(new FallaDespuesDeExistencias());
        var antes = await Instantanea.TomarAsync(api.CadenaDeConexion);

        var r = await api.ClienteComo("AS-20418").RedimirAsync("PR-205", 1, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode);
        Assert.DoesNotContain("simulada", await r.Content.ReadAsStringAsync()); // sin detalles internos
        Assert.Equal(antes, await Instantanea.TomarAsync(api.CadenaDeConexion)); // incluida la fila de idempotencia
    }

    [Fact]
    public async Task Reenvios_simultaneos_con_la_misma_clave_registran_una_sola_redencion()
    {
        await using var api = await ApiAsync();
        var cliente = api.ClienteComo("AS-20418");
        var clave = Guid.NewGuid();

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => cliente.RedimirAsync("PR-422", 1, clave)));
        var cuerpos = await Task.WhenAll(respuestas.Select(r => r.Content.ReadAsStringAsync()));

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Single(cuerpos.Distinct());
        Assert.Equal(3, (await Instantanea.TomarAsync(api.CadenaDeConexion)).Redenciones); // 2 históricas + 1
        Assert.Equal(199, await Instantanea.ExistenciasAsync(api.CadenaDeConexion, "PR-422"));
    }

    [Fact]
    public async Task Misma_clave_con_otro_cuerpo_responde_400_y_no_cambia_nada()
    {
        await using var api = await ApiAsync();
        var cliente = api.ClienteComo("AS-10233");
        var clave = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Created, (await cliente.RedimirAsync("PR-205", 2, clave)).StatusCode);
        var antes = await Instantanea.TomarAsync(api.CadenaDeConexion);

        var r = await cliente.RedimirAsync("PR-205", 1, clave);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(["Idempotency-Key"], await CamposConErrorAsync(r));
        Assert.Equal(antes, await Instantanea.TomarAsync(api.CadenaDeConexion));
    }

    [Fact]
    public async Task Pasadas_24_horas_la_clave_se_trata_como_nueva()
    {
        await using var api = await ApiAsync();
        var cliente = api.ClienteComo("AS-20418");
        var clave = Guid.NewGuid();
        var primera = await JsonAsync(await cliente.RedimirAsync("PR-422", 1, clave));

        api.Reloj.Advance(TimeSpan.FromHours(24));
        var segunda = await JsonAsync(await cliente.RedimirAsync("PR-422", 1, clave));

        Assert.NotEqual(primera.GetProperty("id").GetString(), segunda.GetProperty("id").GetString());
        Assert.Equal(198, await Instantanea.ExistenciasAsync(api.CadenaDeConexion, "PR-422"));
    }

    [Fact]
    public async Task Carrera_por_la_ultima_unidad_exactamente_una_gana()
    {
        await using var api = await ApiAsync();

        var respuestas = await Task.WhenAll(
            api.ClienteComo("AS-20418").RedimirAsync("PR-318", 1, Guid.NewGuid()),
            api.ClienteComo("AS-31507").RedimirAsync("PR-318", 1, Guid.NewGuid()));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        var perdedora = Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(CodigosConflicto.SinExistencias, await CodigoAsync(perdedora));
        Assert.Equal(0, await Instantanea.ExistenciasAsync(api.CadenaDeConexion, "PR-318"));
    }

    [Fact]
    public async Task Carrera_por_los_mismos_puntos_exactamente_una_gana()
    {
        await using var api = await ApiAsync();
        var cliente = api.ClienteComo("AS-31507"); // 820 disponibles; cada solicitud pide 450

        var respuestas = await Task.WhenAll(
            cliente.RedimirAsync("PR-422", 3, Guid.NewGuid()),
            cliente.RedimirAsync("PR-422", 3, Guid.NewGuid()));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        var perdedora = Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(CodigosConflicto.SaldoInsuficiente, await CodigoAsync(perdedora));
        Assert.Equal(370, await Instantanea.RestanteAsync(api.CadenaDeConexion, "L-7"));
        Assert.Equal(197, await Instantanea.ExistenciasAsync(api.CadenaDeConexion, "PR-422"));
    }

    private sealed class FallaDespuesDeExistencias : IPuntoDeFalla
    {
        public void DespuesDeDescontarExistencias() => throw new InvalidOperationException("Falla simulada a mitad de la transacción.");
    }
}
