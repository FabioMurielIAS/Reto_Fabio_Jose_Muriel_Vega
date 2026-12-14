using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lumina.Api.Tests.Infraestructura;

/// <summary>API real en memoria apuntando a la base del contenedor de pruebas.</summary>
public sealed class LuminaApiFactory(string cadenaDeConexion) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Lumina", cadenaDeConexion);
    }
}
