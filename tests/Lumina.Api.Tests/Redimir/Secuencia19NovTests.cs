using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lumina.Api.Tests.Infraestructura;
using Lumina.Puntos.Datos;
using Lumina.Redenciones.Datos;
using Lumina.Redenciones.Redimir;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Api.Tests.Redimir;

/// <summary>
/// Guion del 19 de noviembre (tarea 6): S1…S7 en orden, sobre UNA base sin reiniciar y con el reloj en la hora de cada
/// solicitud. Es un solo [Fact] porque xUnit no garantiza el orden entre [Fact] distintos.
/// </summary>
[Collection(ColeccionPostgres.Nombre)]
public sealed class Secuencia19NovTests(PostgresFixture postgres)
{
    private static readonly Guid K1 = Guid.Parse("00000000-0000-4000-8000-000000000001");
    private static readonly Guid K2 = Guid.Parse("00000000-0000-4000-8000-000000000002");
    private static readonly Guid K3 = Guid.Parse("00000000-0000-4000-8000-000000000003");
    private static readonly Guid K4 = Guid.Parse("00000000-0000-4000-8000-000000000004");
    private static readonly Guid K5 = Guid.Parse("00000000-0000-4000-8000-000000000005");
    private static readonly Guid K6 = Guid.Parse("00000000-0000-4000-8000-000000000006");

    [Fact]
    public async Task Solicitudes_S1_a_S7_del_19_de_noviembre()
    {
        await using var api = new LuminaApiFactory(await postgres.CrearBaseSembradaAsync());
        var bd = api.CadenaDeConexion;
        var as10233 = api.ClienteComo("AS-10233");

        // S1 08:10 AS-10233 PR-101 × 1 → 409 SALDO_INSUFICIENTE (2400 > 2100), sin cambios.
        api.FijarHora19Nov(8, 10);
        var antes = await Instantanea.TomarAsync(bd);
        await Conflicto("S1", await as10233.RedimirAsync("PR-101", 1, K1), CodigosConflicto.SaldoInsuficiente);
        Assert.Equal(antes, await Instantanea.TomarAsync(bd));

        // Control 08:12: 2100 disponibles (L-1 vencido, L-4 en tránsito).
        api.FijarHora19Nov(8, 12);
        Assert.Equal(2100, (await SaldoAsync(as10233, "AS-10233")).GetProperty("disponible").GetInt32());

        // S2 08:14 AS-10233 PR-205 × 2 → 201: L-3 1300 + L-2 500, saldo 300; PR-205 12 → 10.
        api.FijarHora19Nov(8, 14);
        var s2 = await as10233.RedimirAsync("PR-205", 2, K2);
        var s2Cuerpo = await s2.Content.ReadAsStringAsync();
        var s2Json = Creada("S2", s2, s2Cuerpo);
        Assert.Equal(1800, s2Json.GetProperty("puntos").GetInt32());
        Assert.Equal(300, s2Json.GetProperty("saldo_disponible").GetInt32());
        Assert.Equal([("L-3", 1300, "2026-11-29T23:59:59-05:00"), ("L-2", 500, "2026-12-20T23:59:59-05:00")], Consumos(s2Json));
        Assert.Equal(10, await Instantanea.ExistenciasAsync(bd, "PR-205"));

        // Control tras S2: 300 disponibles; por vencer solo L-2.
        var trasS2 = await SaldoAsync(as10233, "AS-10233");
        Assert.Equal(300, trasS2.GetProperty("disponible").GetInt32());
        Assert.Equal(["L-2"], trasS2.GetProperty("por_vencer").EnumerateArray().Select(l => l.GetProperty("lote").GetString()));

        // S3 08:30 AS-20418 PR-318 × 1 → 201: L-5 600, saldo 450; PR-318 1 → 0.
        api.FijarHora19Nov(8, 30);
        var s3 = await api.ClienteComo("AS-20418").RedimirAsync("PR-318", 1, K3);
        var s3Json = Creada("S3", s3, await s3.Content.ReadAsStringAsync());
        Assert.Equal([("L-5", 600, "2027-01-10T23:59:59-05:00")], Consumos(s3Json));
        Assert.Equal(450, s3Json.GetProperty("saldo_disponible").GetInt32());
        Assert.Equal(0, await Instantanea.ExistenciasAsync(bd, "PR-318"));

        // S4 08:31 AS-31507 PR-318 × 1 → 409 SIN_EXISTENCIAS (tiene 820, pero no quedan unidades).
        api.FijarHora19Nov(8, 31);
        antes = await Instantanea.TomarAsync(bd);
        await Conflicto("S4", await api.ClienteComo("AS-31507").RedimirAsync("PR-318", 1, K4), CodigosConflicto.SinExistencias);
        Assert.Equal(antes, await Instantanea.TomarAsync(bd));
        Assert.Equal(820, await Instantanea.RestanteAsync(bd, "L-7"));

        // S5 08:45 AS-40962 PR-422 × 1 → 409 ASESORA_INACTIVA (último pedido en C-14).
        api.FijarHora19Nov(8, 45);
        antes = await Instantanea.TomarAsync(bd);
        await Conflicto("S5", await api.ClienteComo("AS-40962").RedimirAsync("PR-422", 1, K5), CodigosConflicto.AsesoraInactiva);
        Assert.Equal(antes, await Instantanea.TomarAsync(bd));

        // S6 09:02 AS-31507 PR-422 × 3 → 201: L-7 450, saldo 370; PR-422 200 → 197.
        api.FijarHora19Nov(9, 2);
        var s6 = await api.ClienteComo("AS-31507").RedimirAsync("PR-422", 3, K6);
        var s6Json = Creada("S6", s6, await s6.Content.ReadAsStringAsync());
        Assert.Equal(450, s6Json.GetProperty("puntos").GetInt32());
        Assert.Equal([("L-7", 450, "2027-02-21T23:59:59-05:00")], Consumos(s6Json));
        Assert.Equal(370, s6Json.GetProperty("saldo_disponible").GetInt32());

        // S7 09:20 reenvío de S2 con K2 → la respuesta original idéntica, sin nueva redención.
        api.FijarHora19Nov(9, 20);
        var s7 = await as10233.RedimirAsync("PR-205", 2, K2);
        Assert.Equal(HttpStatusCode.Created, s7.StatusCode);
        Assert.Equal(s2Cuerpo, await s7.Content.ReadAsStringAsync());
        Assert.Equal(10, await Instantanea.ExistenciasAsync(bd, "PR-205"));
        var trasS7 = await SaldoAsync(as10233, "AS-10233");
        Assert.Equal(300, trasS7.GetProperty("disponible").GetInt32());
        Assert.Equal(3, trasS7.GetProperty("redenciones_recientes").GetArrayLength());

        // Estado final.
        await using var db = PostgresFixture.CrearContexto(bd);
        var restantes = await db.Set<LoteEntidad>().ToDictionaryAsync(l => l.Codigo, l => l.Restante);
        Assert.Equal(
            new Dictionary<string, int>
            {
                ["L-1"] = 200, ["L-2"] = 300, ["L-3"] = 0, ["L-4"] = 700, ["L-5"] = 50,
                ["L-6"] = 400, ["L-7"] = 370, ["L-8"] = 300, ["L-9"] = 900, ["L-10"] = 500,
            },
            restantes);
        var existencias = await db.Set<PremioCentroEntidad>().ToDictionaryAsync(p => p.Premio, p => p.Existencias);
        Assert.Equal(new Dictionary<string, int> { ["PR-101"] = 5, ["PR-205"] = 10, ["PR-318"] = 0, ["PR-422"] = 197 }, existencias);
        Assert.Equal(5, await db.Set<RedencionEntidad>().CountAsync());
    }

    private static async Task<JsonElement> SaldoAsync(HttpClient cliente, string asesora) =>
        (await cliente.GetFromJsonAsync<JsonElement>($"/api/v1/asesoras/{asesora}/puntos"))!;

    private static JsonElement Creada(string paso, HttpResponseMessage r, string cuerpo)
    {
        Assert.True(r.StatusCode == HttpStatusCode.Created, $"{paso}: se esperaba 201 y llegó {(int)r.StatusCode} {cuerpo}");
        return JsonDocument.Parse(cuerpo).RootElement;
    }

    private static async Task Conflicto(string paso, HttpResponseMessage r, string codigo)
    {
        var cuerpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.Conflict, $"{paso}: se esperaba 409 y llegó {(int)r.StatusCode} {cuerpo}");
        Assert.Equal(codigo, JsonDocument.Parse(cuerpo).RootElement.GetProperty("codigo").GetString());
    }

    private static List<(string?, int, string?)> Consumos(JsonElement redencion) =>
        redencion.GetProperty("consumos").EnumerateArray()
            .Select(c => (c.GetProperty("lote").GetString(), c.GetProperty("puntos").GetInt32(), c.GetProperty("vence").GetString()))
            .ToList();
}
