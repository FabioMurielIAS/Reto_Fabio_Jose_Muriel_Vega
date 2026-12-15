using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Lumina.Compartido.Seguridad;

public static class Roles
{
    public const string Asesora = "ASESORA";
    public const string AuxiliarCentro = "AUXILIAR_CENTRO";
}

public static class Politicas
{
    public const string SoloAsesora = "SoloAsesora";
}

/// <summary>Identidad de la petición, tomada solo del token (nunca del cuerpo ni de la URL).</summary>
public sealed record Sesion(string Usuario, string Rol, string Centro)
{
    public bool EsAsesora => Rol == Roles.Asesora;
    public bool EsAuxiliar => Rol == Roles.AuxiliarCentro;

    public static Sesion Desde(ClaimsPrincipal principal) => new(
        principal.FindFirstValue(SesionSimulada.ClaimUsuario) ?? throw new InvalidOperationException("Token sin 'sub'."),
        principal.FindFirstValue(SesionSimulada.ClaimRol) ?? throw new InvalidOperationException("Token sin 'rol'."),
        principal.FindFirstValue(SesionSimulada.ClaimCentro) ?? throw new InvalidOperationException("Token sin 'centro'."));
}

/// <summary>
/// Sesión simulada: JWT HS256 firmado con un secreto de configuración. En producción el mismo pipeline JwtBearer
/// validaría tokens del proveedor de identidad corporativo (OIDC) con su clave pública; los endpoints no cambian.
/// </summary>
public static class SesionSimulada
{
    public const string ClaimUsuario = "sub";
    public const string ClaimRol = "rol";
    public const string ClaimCentro = "centro";
    public const string Emisor = "lumina-sesion-simulada";
    public const string Audiencia = "lumina-api";
    public const string ClaveConfiguracion = "Sesion:Secreto";

    public static IServiceCollection AgregarSesionSimulada(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = Emisor,
                    ValidAudience = Audiencia,
                    IssuerSigningKey = Clave(LeerSecreto(configuracion)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = ClaimUsuario,
                    RoleClaimType = ClaimRol,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        servicios.AddAuthorizationBuilder()
            .AddPolicy(Politicas.SoloAsesora, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, Roles.Asesora));

        return servicios;
    }

    public static string EmitirToken(string secreto, string usuario, string rol, string centro, DateTime expira) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emisor,
            Audience = Audiencia,
            Expires = expira,
            NotBefore = expira.AddDays(-1) < DateTime.UtcNow ? expira.AddDays(-1) : DateTime.UtcNow.AddMinutes(-1),
            Claims = new Dictionary<string, object> { [ClaimUsuario] = usuario, [ClaimRol] = rol, [ClaimCentro] = centro },
            SigningCredentials = new SigningCredentials(Clave(secreto), SecurityAlgorithms.HmacSha256),
        });

    private static string LeerSecreto(IConfiguration configuracion)
    {
        var secreto = configuracion[ClaveConfiguracion];
        if (string.IsNullOrWhiteSpace(secreto) || Encoding.UTF8.GetByteCount(secreto) < 32)
        {
            throw new InvalidOperationException(
                $"Falta '{ClaveConfiguracion}' (variable Sesion__Secreto) o tiene menos de 32 bytes, el mínimo para HS256.");
        }

        return secreto;
    }

    private static SymmetricSecurityKey Clave(string secreto) => new(Encoding.UTF8.GetBytes(secreto));
}
