using System.Net;
using Lumina.Api.Tests.Infraestructura;

namespace Lumina.Api.Tests;

[Collection(ColeccionPostgres.Nombre)]
public sealed class ArranqueTests(PostgresFixture postgres)
{
    [Fact]
    public async Task La_api_arranca_sobre_una_base_vacia_la_migra_la_siembra_y_reporta_saludable()
    {
        await using var fabrica = new LuminaApiFactory(await postgres.CrearBaseVaciaAsync());
        using var cliente = fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Healthy", await respuesta.Content.ReadAsStringAsync());
    }
}
