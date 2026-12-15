using System.Net.Http.Headers;
using Lumina.Compartido.Seguridad;
using Lumina.Compartido.Tiempo;
using Lumina.Redenciones.Redimir;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Lumina.Api.Tests.Infraestructura;

/// <summary>API real en memoria sobre una base aislada, con el reloj fijado por la prueba.</summary>
public sealed class LuminaApiFactory(string cadenaDeConexion, IPuntoDeFalla? puntoDeFalla = null) : WebApplicationFactory<Program>
{
    public const string Secreto = "secreto-de-pruebas-de-integracion-lumina-2026";

    public FakeTimeProvider Reloj { get; } = new(HoraColombia.Crear(2026, 11, 19, 8, 0));

    public string CadenaDeConexion => cadenaDeConexion;

    public void FijarHora(int anio, int mes, int dia, int hora, int minuto, int segundo = 0) =>
        Reloj.SetUtcNow(HoraColombia.Crear(anio, mes, dia, hora, minuto, segundo));

    public void FijarHora19Nov(int hora, int minuto) => FijarHora(2026, 11, 19, hora, minuto);

    /// <summary>Cliente con token de sesión. El token usa el reloj real (JwtBearer valida exp con la hora del sistema).</summary>
    public HttpClient ClienteComo(string usuario, string rol = Roles.Asesora, string centro = "CS-PEI")
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", SesionSimulada.EmitirToken(Secreto, usuario, rol, centro, DateTime.UtcNow.AddHours(1)));
        return cliente;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Lumina", cadenaDeConexion);
        builder.UseSetting(SesionSimulada.ClaveConfiguracion, Secreto);
        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<TimeProvider>();
            servicios.AddSingleton<TimeProvider>(Reloj);
            if (puntoDeFalla is not null)
            {
                servicios.RemoveAll<IPuntoDeFalla>();
                servicios.AddSingleton(puntoDeFalla);
            }
        });
    }
}
