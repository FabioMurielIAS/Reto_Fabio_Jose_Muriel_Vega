namespace Lumina.Puntos.Dominio;

/// <summary>
/// Foto inmutable de un lote para las reglas puras. Las entidades de EF se proyectan a este tipo;
/// las reglas nunca reciben entidades rastreadas ni tocan la base.
/// </summary>
/// <param name="Restante">Puntos que quedan del lote tras las redenciones (estado materializado: el saldo no recorre la historia).</param>
/// <param name="DisponibleDesde">Abono + 48 h: antes de este instante los puntos están en tránsito.</param>
/// <param name="Vence">Cierre (23:59:59) de la sexta campaña después de la de origen.</param>
public sealed record LotePuntos(
    string Codigo,
    int Puntos,
    int Restante,
    DateTimeOffset AbonadoEn,
    DateTimeOffset DisponibleDesde,
    DateTimeOffset Vence);

public enum EstadoLote
{
    EnTransito,
    Disponible,
    Vencido,
}
