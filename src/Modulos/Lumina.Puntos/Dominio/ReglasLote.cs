namespace Lumina.Puntos.Dominio;

/// <summary>Reglas de ciclo de vida de un lote: tránsito de 48 h y vencimiento a la sexta campaña.</summary>
public static class ReglasLote
{
    /// <summary>Plazo para reversar pagos: los puntos no se pueden redimir antes (glosario 4.3).</summary>
    public static readonly TimeSpan PlazoDeTransito = TimeSpan.FromHours(48);

    public static DateTimeOffset DisponibleDesde(DateTimeOffset abonadoEn) => abonadoEn + PlazoDeTransito;

    /// <summary>Crea la foto de un lote recién abonado, con sus fechas derivadas del calendario.</summary>
    public static LotePuntos Abonar(string codigo, string campanaOrigen, int puntos, DateTimeOffset abonadoEn, Calendario calendario)
    {
        if (puntos <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(puntos), puntos, "Un lote debe tener puntos positivos.");
        }

        return new LotePuntos(codigo, puntos, puntos, abonadoEn, DisponibleDesde(abonadoEn), calendario.VencimientoDe(campanaOrigen));
    }

    /// <summary>
    /// En tránsito si aún no se cumplen las 48 h (S-02: disponible desde el instante exacto, inclusive).
    /// Vencido desde el segundo siguiente a su cierre, es decir el lunes 00:00:00 (S-01).
    /// </summary>
    public static EstadoLote Estado(LotePuntos lote, DateTimeOffset ahora)
    {
        if (ahora < lote.DisponibleDesde)
        {
            return EstadoLote.EnTransito;
        }

        return ahora >= lote.Vence.AddSeconds(1) ? EstadoLote.Vencido : EstadoLote.Disponible;
    }

    /// <summary>
    /// Orden de consumo: primero el que vence antes; empate → abono más antiguo; empate → código (S-03).
    /// Lo comparten el plan de consumo y la lista "por vencer", para que la pantalla muestre el mismo orden en que se gastan.
    /// </summary>
    public static IOrderedEnumerable<LotePuntos> EnOrdenDeConsumo(IEnumerable<LotePuntos> lotes) =>
        lotes.OrderBy(l => l.Vence)
            .ThenBy(l => l.AbonadoEn)
            .ThenBy(l => l.Codigo, StringComparer.Ordinal);
}
