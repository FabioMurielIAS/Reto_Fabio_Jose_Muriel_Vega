namespace Lumina.Puntos.Dominio;

public sealed record LoteEnTransito(string Lote, int Puntos, DateTimeOffset DisponibleDesde);

public sealed record LotePorVencer(string Lote, int Puntos, DateTimeOffset Vence);

public sealed record Saldo(int Disponible, IReadOnlyList<LoteEnTransito> EnTransito, IReadOnlyList<LotePorVencer> PorVencer);

/// <summary>
/// Saldo a partir de los lotes vigentes. El costo depende de cuántos lotes tiene la asesora con puntos
/// (pocos, por la regla de vencimiento), no de su historia de movimientos: esa fue la causa del 504 de la v1.
/// </summary>
public static class CalculoSaldo
{
    public static Saldo Calcular(IEnumerable<LotePuntos> lotes, DateTimeOffset ahora)
    {
        var conPuntos = lotes.Where(l => l.Restante > 0).ToList();

        var enTransito = conPuntos
            .Where(l => ReglasLote.Estado(l, ahora) == EstadoLote.EnTransito)
            .OrderBy(l => l.DisponibleDesde)
            .ThenBy(l => l.Codigo, StringComparer.Ordinal)
            .Select(l => new LoteEnTransito(l.Codigo, l.Restante, l.DisponibleDesde))
            .ToList();

        var porVencer = ReglasLote.EnOrdenDeConsumo(conPuntos.Where(l => ReglasLote.Estado(l, ahora) == EstadoLote.Disponible))
            .Select(l => new LotePorVencer(l.Codigo, l.Restante, l.Vence))
            .ToList();

        return new Saldo(porVencer.Sum(l => l.Puntos), enTransito, porVencer);
    }
}
