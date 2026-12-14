namespace Lumina.Redenciones.Datos;

public static class Canales
{
    public const string Centro = "CENTRO";
    public const string LineaTelefonica = "LINEA_TELEFONICA";
}

/// <summary>Premio del catálogo de una campaña con sus existencias en un centro.</summary>
public sealed class PremioCentroEntidad
{
    public required string Campana { get; init; }
    public required string Centro { get; init; }
    public required string Premio { get; init; }
    public required string Descripcion { get; init; }
    public required int PuntosUnidad { get; init; }
    public required int Existencias { get; set; }
}

/// <summary>Redención inmutable (un trigger en la base impide UPDATE y DELETE).</summary>
public sealed class RedencionEntidad
{
    /// <summary>RD-000001…, lo genera la base con una secuencia (número legible para la asesora, S-11).</summary>
    public string? Id { get; init; }
    public required string Asesora { get; init; }
    /// <summary>Null cuando el canal es la línea telefónica (S-06).</summary>
    public string? Centro { get; init; }
    public required string Canal { get; init; }
    public required string Premio { get; init; }
    public required int Cantidad { get; init; }
    public required int Puntos { get; init; }
    public required int SaldoDisponible { get; init; }
    public required DateTimeOffset FechaHora { get; init; }
    public List<ConsumoEntidad> Consumos { get; init; } = [];
}

/// <summary>Trazabilidad: de qué lote salieron cuántos puntos (sección 6).</summary>
public sealed class ConsumoEntidad
{
    public string RedencionId { get; init; } = null!;
    public required string Lote { get; init; }
    public required int Puntos { get; init; }
    public required DateTimeOffset Vence { get; init; }
}

/// <summary>Clave de idempotencia por asesora; guarda la respuesta 201 original durante 24 h.</summary>
public sealed class IdempotenciaEntidad
{
    public required string Asesora { get; init; }
    public required Guid Clave { get; init; }
    public required string HashCuerpo { get; init; }
    public string? RespuestaJson { get; set; }
    public required DateTimeOffset CreadaEn { get; init; }
}
