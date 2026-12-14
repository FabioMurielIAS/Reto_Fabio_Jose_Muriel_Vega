using Lumina.Compartido.Tiempo;

namespace Lumina.Puntos.Dominio;

/// <summary>
/// Campaña comercial de tres semanas: del lunes 00:00:00 al domingo de la tercera semana 23:59:59 (hora de Colombia).
/// Se modela como intervalo semiabierto [Inicio, FinExclusivo) para que no haya huecos ni solapes entre campañas.
/// </summary>
/// <param name="Orden">Posición consecutiva en el calendario; cruza de año (C-18/2026 → C-01/2027). Es lo que permite contar "seis campañas después".</param>
public sealed record Campana(string Codigo, int Orden, DateTimeOffset Inicio, DateTimeOffset Cierre)
{
    public const int SemanasPorCampana = 3;

    /// <summary>Primer instante que ya no pertenece a la campaña (lunes 00:00:00 siguiente).</summary>
    public DateTimeOffset FinExclusivo => Cierre.AddSeconds(1);

    public bool Contiene(DateTimeOffset instante) => instante >= Inicio && instante < FinExclusivo;

    /// <summary>Cerrada desde el lunes 00:00:00 siguiente a su cierre (supuesto S-01).</summary>
    public bool EstaCerrada(DateTimeOffset instante) => instante >= FinExclusivo;

    /// <summary>Crea una campaña a partir del lunes de inicio, tal como viene el calendario de 4.1.</summary>
    public static Campana DeTresSemanas(string codigo, int orden, DateOnly lunesDeInicio)
    {
        if (lunesDeInicio.DayOfWeek != DayOfWeek.Monday)
        {
            throw new ArgumentException($"La campaña {codigo} debe iniciar un lunes y empieza el {lunesDeInicio:yyyy-MM-dd}.", nameof(lunesDeInicio));
        }

        var inicio = HoraColombia.Crear(lunesDeInicio.Year, lunesDeInicio.Month, lunesDeInicio.Day);
        var cierre = inicio.AddDays(7 * SemanasPorCampana).AddSeconds(-1);
        return new Campana(codigo, orden, inicio, cierre);
    }
}
