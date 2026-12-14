using System.Net;
using Lumina.Api.Tests.Infraestructura;

namespace Lumina.Api.Tests;

[Collection(ColeccionPostgres.Nombre)]
public sealed class ArranqueTests(PostgresFixture postgres)
{
    [Fact]
    public async Task La_api_arranca_migra_y_reporta_la_base_saludable()
    {
        await using var fabrica = new LuminaApiFactory(postgres.CadenaDeConexion);
        using var cliente = fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Healthy", await respuesta.Content.ReadAsStringAsync());
    }
}
