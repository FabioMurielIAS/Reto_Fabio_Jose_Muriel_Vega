using Lumina.Puntos.Dominio;

namespace Lumina.Puntos.Datos;

public sealed class CampanaEntidad
{
    public required string Codigo { get; init; }
    public required int Orden { get; init; }
    public required DateTimeOffset Inicio { get; init; }
    public required DateTimeOffset Cierre { get; init; }

    public Campana ADominio() => new(Codigo, Orden, Inicio, Cierre);
}

public sealed class AsesoraEntidad
{
    public required string Codigo { get; init; }
    public required string Centro { get; init; }
    public string? UltimaCampanaFacturada { get; init; }
}

/// <summary>Lote con su estado materializado (<see cref="Restante"/>): el saldo se lee de aquí, sin recorrer la historia.</summary>
public sealed class LoteEntidad
{
    public required string Codigo { get; init; }
    public required string Asesora { get; init; }
    public required string CampanaOrigen { get; init; }
    public required int Puntos { get; init; }
    public required int Restante { get; set; }
    public required DateTimeOffset AbonadoEn { get; init; }
    public required DateTimeOffset DisponibleDesde { get; init; }
    public required DateTimeOffset Vence { get; init; }

    public LotePuntos ADominio() => new(Codigo, Puntos, Restante, AbonadoEn, DisponibleDesde, Vence);

    public static LoteEntidad Desde(LotePuntos lote, string asesora, string campanaOrigen) => new()
    {
        Codigo = lote.Codigo,
        Asesora = asesora,
        CampanaOrigen = campanaOrigen,
        Puntos = lote.Puntos,
        Restante = lote.Restante,
        AbonadoEn = lote.AbonadoEn,
        DisponibleDesde = lote.DisponibleDesde,
        Vence = lote.Vence,
    };
}
