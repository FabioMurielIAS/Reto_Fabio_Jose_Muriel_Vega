namespace Lumina.Compartido.Tiempo;

/// <summary>
/// Colombia está en UTC-5 todo el año (sin horario de verano), así que basta un desfase fijo.
/// En la base todo se guarda en UTC (timestamptz); en el contrato HTTP se expone con -05:00.
/// </summary>
public static class HoraColombia
{
    public static readonly TimeSpan Desfase = TimeSpan.FromHours(-5);

    /// <summary>Convierte un instante a su representación en hora de Colombia (-05:00).</summary>
    public static DateTimeOffset ALocal(DateTimeOffset instante) => instante.ToOffset(Desfase);

    /// <summary>"Ahora" en hora de Colombia, tomado del reloj inyectable (nunca de DateTime.Now ni de now() de la base).</summary>
    public static DateTimeOffset Ahora(TimeProvider reloj) => ALocal(reloj.GetUtcNow());

    /// <summary>
    /// "Ahora" truncado al segundo: es la precisión del negocio (S-01: el segundo 23:59:59 completo cuenta) y evita
    /// fracciones en el contrato y diferencias de precisión con PostgreSQL (microsegundos).
    /// </summary>
    public static DateTimeOffset AhoraAlSegundo(TimeProvider reloj)
    {
        var ahora = Ahora(reloj);
        return ahora.AddTicks(-(ahora.Ticks % TimeSpan.TicksPerSecond));
    }

    /// <summary>Crea un instante a partir de una fecha y hora local de Colombia (útil para semilla y pruebas).</summary>
    public static DateTimeOffset Crear(int anio, int mes, int dia, int hora = 0, int minuto = 0, int segundo = 0) =>
        new(anio, mes, dia, hora, minuto, segundo, Desfase);
}
