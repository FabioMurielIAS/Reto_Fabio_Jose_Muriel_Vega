using Lumina.Compartido.Seguridad;

namespace Lumina.Api.Infraestructura;

/// <summary>
/// Solo en Development: emite un token de la sesión simulada para que la pantalla de la tableta pueda entrar.
/// No es parte del contrato (que tiene dos endpoints) ni existe en otros entornos; en producción la identidad
/// vendría del proveedor corporativo (D-30).
/// </summary>
public static class SesionDesarrollo
{
    public sealed record SolicitudSesion(string Usuario, string Rol, string Centro);

    public static void MapearSiEsDesarrollo(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        app.MapPost("/dev/sesion", (SolicitudSesion s, IConfiguration configuracion) =>
            s.Rol is Roles.Asesora or Roles.AuxiliarCentro && !string.IsNullOrWhiteSpace(s.Usuario) && !string.IsNullOrWhiteSpace(s.Centro)
                ? Results.Ok(new { token = SesionSimulada.EmitirToken(configuracion[SesionSimulada.ClaveConfiguracion]!, s.Usuario.Trim(), s.Rol, s.Centro.Trim(), DateTime.UtcNow.AddHours(8)) })
                : Results.BadRequest())
            .ExcludeFromDescription();
    }
}
