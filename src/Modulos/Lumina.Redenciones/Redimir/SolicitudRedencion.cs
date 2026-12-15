using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lumina.Compartido.Http;

namespace Lumina.Redenciones.Redimir;

/// <summary>Cuerpo del POST ya validado en forma (tipos y rangos). El catálogo se valida después, contra la base.</summary>
public sealed record SolicitudRedencion(string Premio, int Cantidad)
{
    public const int CantidadMinima = 1;
    public const int CantidadMaxima = 3;

    /// <summary>SHA-256 del cuerpo canónico: identifica "el mismo cuerpo" para la idempotencia sin depender de espacios u orden.</summary>
    public string Hash() =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{{\"premio\":{JsonSerializer.Serialize(Premio)},\"cantidad\":{Cantidad}}}")));
}

/// <summary>
/// Validación de forma sobre el JSON crudo: así "2" (texto) o 1.5 son 400 con el campo exacto, en lugar de un error
/// genérico de enlace de datos. Mismas reglas que el cliente (Parte 2).
/// </summary>
public static class ValidacionSolicitud
{
    public const string CabeceraIdempotencia = "Idempotency-Key";

    public static (SolicitudRedencion? Solicitud, Guid Clave, IReadOnlyList<ErrorCampo> Errores) Validar(JsonElement? cuerpo, string? cabeceraClave)
    {
        var errores = new List<ErrorCampo>();

        if (!Guid.TryParseExact(cabeceraClave?.Trim(), "D", out var clave))
        {
            errores.Add(new ErrorCampo(CabeceraIdempotencia, "Envía la cabecera Idempotency-Key con un UUID (por ejemplo 3f2b8c1e-9d4a-4f6b-8e2a-1c5d7e9f0a3b)."));
        }

        if (cuerpo is not { ValueKind: JsonValueKind.Object } objeto)
        {
            errores.Add(new ErrorCampo("cuerpo", "El cuerpo debe ser un objeto JSON con premio y cantidad."));
            return (null, clave, errores);
        }

        string? premio = null;
        if (!objeto.TryGetProperty("premio", out var p) || p.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(p.GetString()))
        {
            errores.Add(new ErrorCampo("premio", "Elige un premio del catálogo (por ejemplo PR-205)."));
        }
        else
        {
            premio = p.GetString()!.Trim();
        }

        int cantidad = 0;
        if (!objeto.TryGetProperty("cantidad", out var c) || c.ValueKind != JsonValueKind.Number || !c.TryGetInt32(out cantidad)
            || cantidad < SolicitudRedencion.CantidadMinima || cantidad > SolicitudRedencion.CantidadMaxima)
        {
            errores.Add(new ErrorCampo("cantidad", $"La cantidad debe ser un número entero de {SolicitudRedencion.CantidadMinima} a {SolicitudRedencion.CantidadMaxima}."));
        }

        return errores.Count == 0 ? (new SolicitudRedencion(premio!, cantidad), clave, errores) : (null, clave, errores);
    }
}
