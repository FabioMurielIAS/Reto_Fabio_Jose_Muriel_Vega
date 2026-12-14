using Lumina.Compartido.Tiempo;
using Lumina.Puntos.Dominio;

namespace Lumina.Puntos.Tests.Dominio;

/// <summary>Datos de la sección 4.1 del enunciado, escritos literalmente (las pruebas no recalculan con el código que prueban).</summary>
internal static class Datos41
{
    public static readonly Calendario Cal41 = new(
    [
        Campana.DeTresSemanas("C-09/2026", 1, new DateOnly(2026, 5, 25)),
        Campana.DeTresSemanas("C-10/2026", 2, new DateOnly(2026, 6, 15)),
        Campana.DeTresSemanas("C-11/2026", 3, new DateOnly(2026, 7, 6)),
        Campana.DeTresSemanas("C-12/2026", 4, new DateOnly(2026, 7, 27)),
        Campana.DeTresSemanas("C-13/2026", 5, new DateOnly(2026, 8, 17)),
        Campana.DeTresSemanas("C-14/2026", 6, new DateOnly(2026, 9, 7)),
        Campana.DeTresSemanas("C-15/2026", 7, new DateOnly(2026, 9, 28)),
        Campana.DeTresSemanas("C-16/2026", 8, new DateOnly(2026, 10, 19)),
        Campana.DeTresSemanas("C-17/2026", 9, new DateOnly(2026, 11, 9)),
        Campana.DeTresSemanas("C-18/2026", 10, new DateOnly(2026, 11, 30)),
        Campana.DeTresSemanas("C-01/2027", 11, new DateOnly(2026, 12, 21)),
        Campana.DeTresSemanas("C-02/2027", 12, new DateOnly(2027, 1, 11)),
        Campana.DeTresSemanas("C-03/2027", 13, new DateOnly(2027, 2, 1)),
        Campana.DeTresSemanas("C-04/2027", 14, new DateOnly(2027, 2, 22)),
    ]);

    public static DateTimeOffset Co(int anio, int mes, int dia, int hora = 0, int minuto = 0, int segundo = 0) =>
        HoraColombia.Crear(anio, mes, dia, hora, minuto, segundo);

    public static LotePuntos Lote(string codigo, string campana, int puntos, DateTimeOffset abonado) =>
        ReglasLote.Abonar(codigo, campana, puntos, abonado, Cal41);

    // Lotes de 4.1 recién abonados (sin redenciones aplicadas).
    public static LotePuntos L1 => Lote("L-1", "C-10/2026", 1100, Co(2026, 7, 14, 10, 20));
    public static LotePuntos L2 => Lote("L-2", "C-12/2026", 800, Co(2026, 8, 25, 16, 5));
    public static LotePuntos L3 => Lote("L-3", "C-11/2026", 1300, Co(2026, 9, 2, 11, 40));
    public static LotePuntos L4 => Lote("L-4", "C-16/2026", 700, Co(2026, 11, 18, 15, 0));
    public static LotePuntos L5 => Lote("L-5", "C-13/2026", 650, Co(2026, 9, 21, 9, 30));
    public static LotePuntos L6 => Lote("L-6", "C-15/2026", 400, Co(2026, 10, 27, 14, 10));
    public static LotePuntos L7 => Lote("L-7", "C-15/2026", 820, Co(2026, 10, 30, 17, 45));
    public static LotePuntos L8 => Lote("L-8", "C-09/2026", 300, Co(2026, 6, 30, 8, 15));
    public static LotePuntos L9 => Lote("L-9", "C-14/2026", 900, Co(2026, 10, 2, 12, 0));
    public static LotePuntos L10 => Lote("L-10", "C-16/2026", 500, Co(2026, 11, 12, 9, 0));

    /// <summary>AS-10233 tras las dos redenciones históricas (S-05): L-1 queda con 200.</summary>
    public static IReadOnlyList<LotePuntos> As10233Inicial => [L1 with { Restante = 200 }, L2, L3, L4];
}
