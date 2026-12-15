using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Lumina.Api.Tests.Infraestructura;
using Lumina.Compartido.Seguridad;
using Lumina.Compartido.Tiempo;
using Lumina.Redenciones.Datos;

namespace Lumina.Api.Tests.Saldo;

/// <summary>Spec saldo-puntos (tareas 4.1 a 4.3).</summary>
[Collection(ColeccionPostgres.Nombre)]
public sealed class ConsultarSaldoTests(PostgresFixture postgres)
{
    private const string Ruta = "/api/v1/asesoras/{0}/puntos";

    private async Task<LuminaApiFactory> ApiAsync() => new(await postgres.CrearBaseSembradaAsync());

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<JsonElement>())!;

    [Fact]
    public async Task Sin_token_con_firma_invalida_o_vencido_responde_401()
    {
        await using var api = await ApiAsync();
        var url = string.Format(Ruta, "AS-10233");

        var sinToken = await api.CreateClient().GetAsync(url);

        var firmaInvalida = api.CreateClient();
        firmaInvalida.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            SesionSimulada.EmitirToken("otro-secreto-que-no-es-el-de-la-api-0000000", "AS-10233", Roles.Asesora, "CS-PEI", DateTime.UtcNow.AddHours(1)));

        var vencido = api.CreateClient();
        vencido.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            SesionSimulada.EmitirToken(LuminaApiFactory.Secreto, "AS-10233", Roles.Asesora, "CS-PEI", DateTime.UtcNow.AddMinutes(-5)));

        Assert.Equal(HttpStatusCode.Unauthorized, sinToken.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await firmaInvalida.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await vencido.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Forma_de_la_respuesta_y_saldo_de_AS10233_a_las_0812()
    {
        await using var api = await ApiAsync();
        api.FijarHora19Nov(8, 12);

        var r = await api.ClienteComo("AS-10233").GetAsync(string.Format(Ruta, "AS-10233"));
        var json = await JsonAsync(r);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(
            ["asesora", "disponible", "en_transito", "por_vencer", "redenciones_recientes", "calculado_en"],
            json.EnumerateObject().Select(p => p.Name));
        Assert.Equal("AS-10233", json.GetProperty("asesora").GetString());
        Assert.True(r.Headers.CacheControl?.NoStore, "La respuesta con datos de la asesora no debe quedar en caché (tableta compartida).");
        Assert.Equal(2100, json.GetProperty("disponible").GetInt32());
        Assert.Equal("2026-11-19T08:12:00-05:00", json.GetProperty("calculado_en").GetString());

        var transito = Assert.Single(json.GetProperty("en_transito").EnumerateArray());
        Assert.Equal(("L-4", 700, "2026-11-20T15:00:00-05:00"),
            (transito.GetProperty("lote").GetString(), transito.GetProperty("puntos").GetInt32(), transito.GetProperty("disponible_desde").GetString()));

        Assert.Equal(
            [("L-3", 1300, "2026-11-29T23:59:59-05:00"), ("L-2", 800, "2026-12-20T23:59:59-05:00")],
            json.GetProperty("por_vencer").EnumerateArray()
                .Select(l => (l.GetProperty("lote").GetString(), l.GetProperty("puntos").GetInt32(), l.GetProperty("vence").GetString())));

        var recientes = json.GetProperty("redenciones_recientes").EnumerateArray().ToList();
        Assert.Equal(["RD-000002", "RD-000001"], recientes.Select(x => x.GetProperty("id").GetString()));
        Assert.Equal([300, 600], recientes.Select(x => x.GetProperty("puntos").GetInt32()));
        Assert.Equal(JsonValueKind.Null, recientes[0].GetProperty("centro").ValueKind); // línea telefónica (S-06)
        Assert.Equal("2026-11-08T21:30:00-05:00", recientes[0].GetProperty("fecha_hora").GetString());
    }

    [Theory]
    [InlineData("AS-31507", 820)] // L-8 vencido no cuenta
    [InlineData("AS-40962", 900)] // inactiva, pero sí consulta
    public async Task Saldo_disponible_de_otras_asesoras(string asesora, int disponible)
    {
        await using var api = await ApiAsync();
        api.FijarHora19Nov(8, 30);

        var json = await JsonAsync(await api.ClienteComo(asesora).GetAsync(string.Format(Ruta, asesora)));

        Assert.Equal(disponible, json.GetProperty("disponible").GetInt32());
        Assert.DoesNotContain(json.GetProperty("por_vencer").EnumerateArray(), l => l.GetProperty("lote").GetString() == "L-8");
    }

    [Fact]
    public async Task Borde_de_las_48_horas_en_el_GET()
    {
        await using var api = await ApiAsync();
        var cliente = api.ClienteComo("AS-10233");

        api.FijarHora(2026, 11, 20, 14, 59, 59);
        var antes = await JsonAsync(await cliente.GetAsync(string.Format(Ruta, "AS-10233")));
        api.FijarHora(2026, 11, 20, 15, 0, 0);
        var despues = await JsonAsync(await cliente.GetAsync(string.Format(Ruta, "AS-10233")));

        Assert.Equal(2100, antes.GetProperty("disponible").GetInt32());
        Assert.Single(antes.GetProperty("en_transito").EnumerateArray());
        Assert.Equal(2800, despues.GetProperty("disponible").GetInt32());
        Assert.Empty(despues.GetProperty("en_transito").EnumerateArray());
    }

    [Fact]
    public async Task Una_asesora_no_ve_a_otra_y_recibe_el_mismo_404_que_un_codigo_inexistente()
    {
        await using var api = await ApiAsync();
        var cliente = api.ClienteComo("AS-20418");

        var otra = await cliente.GetAsync(string.Format(Ruta, "AS-10233"));
        var inexistente = await cliente.GetAsync(string.Format(Ruta, "AS-99999"));

        Assert.Equal(HttpStatusCode.NotFound, otra.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        Assert.Equal(await inexistente.Content.ReadAsStringAsync(), await otra.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task El_auxiliar_ve_las_asesoras_de_su_centro_y_no_las_de_otro()
    {
        await using var api = await ApiAsync();
        var auxiliar = api.ClienteComo("AUX-PEI-01", Roles.AuxiliarCentro, "CS-PEI");

        Assert.Equal(HttpStatusCode.OK, (await auxiliar.GetAsync(string.Format(Ruta, "AS-10233"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await auxiliar.GetAsync(string.Format(Ruta, "AS-45110"))).StatusCode);
    }

    [Fact]
    public async Task Redenciones_recientes_tiene_tope_de_10_de_la_mas_nueva_a_la_mas_antigua()
    {
        await using var api = await ApiAsync();
        await using (var db = PostgresFixture.CrearContexto(api.CadenaDeConexion))
        {
            for (var i = 1; i <= 10; i++)
            {
                db.Add(new RedencionEntidad
                {
                    Asesora = "AS-10233", Centro = "CS-PEI", Canal = Canales.Centro, Premio = "PR-422", Cantidad = 1, Puntos = 150,
                    SaldoDisponible = 100, FechaHora = HoraColombia.Crear(2026, 11, 10, 8, i),
                });
            }

            await db.SaveChangesAsync();
        }

        api.FijarHora19Nov(9, 0);
        var json = await JsonAsync(await api.ClienteComo("AS-10233").GetAsync(string.Format(Ruta, "AS-10233")));
        var fechas = json.GetProperty("redenciones_recientes").EnumerateArray().Select(r => r.GetProperty("fecha_hora").GetString()).ToList();

        Assert.Equal(10, fechas.Count);
        Assert.Equal("2026-11-10T08:10:00-05:00", fechas[0]);
        Assert.DoesNotContain("2026-10-26T10:10:00-05:00", fechas); // las 2 más antiguas quedan fuera
    }
}
