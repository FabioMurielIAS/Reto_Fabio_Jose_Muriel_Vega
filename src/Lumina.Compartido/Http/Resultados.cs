using Microsoft.AspNetCore.Http;

namespace Lumina.Compartido.Http;

public sealed record ErrorCampo(string Campo, string Mensaje);

/// <summary>400 del contrato 4.2: dice qué campo corregir.</summary>
public sealed record RespuestaValidacion(IReadOnlyList<ErrorCampo> Errores);

/// <summary>409 del contrato 4.2.</summary>
public sealed record RespuestaConflicto(string Codigo, string Mensaje);

public static class Resultados
{
    public static IResult Validacion(IReadOnlyList<ErrorCampo> errores) => Results.BadRequest(new RespuestaValidacion(errores));

    public static IResult Validacion(string campo, string mensaje) => Validacion([new ErrorCampo(campo, mensaje)]);

    public static IResult Conflicto(string codigo, string mensaje) => Results.Conflict(new RespuestaConflicto(codigo, mensaje));

    /// <summary>
    /// Un único 404 para "no existe" y "no te corresponde": no revela si la asesora existe (Ley 1581).
    /// </summary>
    public static IResult NoEncontrado() => Results.NotFound();
}
