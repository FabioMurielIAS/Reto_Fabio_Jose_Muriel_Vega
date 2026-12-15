using System.Security.Claims;
using System.Text.Json;
using Lumina.Compartido.Contratos;
using Lumina.Compartido.Http;
using Lumina.Compartido.Seguridad;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Lumina.Redenciones.Redimir;

/// <summary>Documentación del cuerpo para OpenAPI (la validación real se hace sobre el JSON crudo).</summary>
public sealed record RedimirCuerpo(string Premio, int Cantidad);

/// <summary>Slice POST /api/v1/redenciones (solo ASESORA).</summary>
public static class RedimirEndpoint
{
    public static void Mapear(IEndpointRouteBuilder rutas) =>
        rutas.MapPost("/api/v1/redenciones", ManejarAsync)
            .RequireAuthorization(Politicas.SoloAsesora)
            .WithName("Redimir")
            .WithTags("Redenciones")
            .Accepts<RedimirCuerpo>("application/json")
            .Produces<RedencionContrato>(StatusCodes.Status201Created)
            .Produces<RespuestaValidacion>(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces<RespuestaConflicto>(StatusCodes.Status409Conflict);

    internal static async Task<IResult> ManejarAsync(HttpRequest peticion, ClaimsPrincipal usuario, RedimirHandler handler, CancellationToken ct)
    {
        JsonElement? cuerpo;
        try
        {
            using var documento = await JsonDocument.ParseAsync(peticion.Body, cancellationToken: ct);
            cuerpo = documento.RootElement.Clone();
        }
        catch (JsonException)
        {
            cuerpo = null;
        }

        var (solicitud, clave, errores) = ValidacionSolicitud.Validar(cuerpo, peticion.Headers[ValidacionSolicitud.CabeceraIdempotencia]);
        if (solicitud is null)
        {
            return Resultados.Validacion(errores);
        }

        return await handler.ManejarAsync(Sesion.Desde(usuario), solicitud, clave, ct);
    }
}
