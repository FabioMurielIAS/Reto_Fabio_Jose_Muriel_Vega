namespace Lumina.Puntos.Dominio;

/// <summary>Puntos que una redención toma de un lote. Se conserva para trazabilidad (sección 6).</summary>
public sealed record ConsumoLote(string Lote, int Puntos, DateTimeOffset Vence);

/// <summary>Resultado del plan: si alcanza, los consumos suman exactamente los puntos requeridos.</summary>
public sealed record PlanConsumo(bool Alcanza, int Requeridos, int Disponible, IReadOnlyList<ConsumoLote> Consumos)
{
    /// <summary>Saldo disponible después de aplicar el plan.</summary>
    public int SaldoRestante => Alcanza ? Disponible - Requeridos : Disponible;
}

/// <summary>
/// Decide de qué lotes salen los puntos de una redención: primero el que vence antes (FEFO), tomando de cada uno
/// lo necesario. No escribe nada: la transacción del slice Redimir aplica el plan con UPDATE condicionales.
/// </summary>
public static class PlanificadorConsumo
{
    public static PlanConsumo Planificar(IEnumerable<LotePuntos> lotes, int puntosRequeridos, DateTimeOffset ahora)
    {
        if (puntosRequeridos <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(puntosRequeridos), puntosRequeridos, "Una redención consume puntos positivos.");
        }

        var disponibles = ReglasLote.EnOrdenDeConsumo(
                lotes.Where(l => l.Restante > 0 && ReglasLote.Estado(l, ahora) == EstadoLote.Disponible))
            .ToList();

        var totalDisponible = disponibles.Sum(l => l.Restante);
        if (totalDisponible < puntosRequeridos)
        {
            return new PlanConsumo(false, puntosRequeridos, totalDisponible, []);
        }

        var consumos = new List<ConsumoLote>();
        var faltan = puntosRequeridos;
        foreach (var lote in disponibles)
        {
            var tomar = Math.Min(lote.Restante, faltan);
            consumos.Add(new ConsumoLote(lote.Codigo, tomar, lote.Vence));
            faltan -= tomar;
            if (faltan == 0)
            {
                break;
            }
        }

        return new PlanConsumo(true, puntosRequeridos, totalDisponible, consumos);
    }

    /// <summary>Devuelve los lotes con el plan aplicado (fotos nuevas; no muta las recibidas). Lo usa la semilla.</summary>
    public static IReadOnlyList<LotePuntos> Aplicar(IEnumerable<LotePuntos> lotes, PlanConsumo plan)
    {
        if (!plan.Alcanza)
        {
            throw new InvalidOperationException("No se puede aplicar un plan que no alcanza.");
        }

        var porLote = plan.Consumos.ToDictionary(c => c.Lote, c => c.Puntos, StringComparer.Ordinal);
        return lotes
            .Select(l => porLote.TryGetValue(l.Codigo, out var consumidos) ? l with { Restante = l.Restante - consumidos } : l)
            .ToList();
    }
}
