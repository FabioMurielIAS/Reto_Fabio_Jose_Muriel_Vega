using Lumina.Puntos.Dominio;
using static Lumina.Puntos.Tests.Dominio.Datos41;

namespace Lumina.Puntos.Tests.Dominio;

public sealed class ReglasLoteTests
{
    [Fact]
    public void L4_queda_disponible_48_horas_despues_del_abono()
    {
        Assert.Equal(DateTimeOffset.Parse("2026-11-20T15:00:00-05:00"), L4.DisponibleDesde);
    }

    [Fact]
    public void Borde_del_transito_disponible_desde_el_instante_exacto() // S-02
    {
        Assert.Equal(EstadoLote.EnTransito, ReglasLote.Estado(L4, Co(2026, 11, 20, 14, 59, 59)));
        Assert.Equal(EstadoLote.Disponible, ReglasLote.Estado(L4, Co(2026, 11, 20, 15, 0, 0)));
    }

    [Fact]
    public void Borde_del_vencimiento_vale_todo_el_domingo_y_vence_el_lunes_a_medianoche() // S-01
    {
        Assert.Equal(EstadoLote.Disponible, ReglasLote.Estado(L3, Co(2026, 11, 29, 23, 59, 59)));
        Assert.Equal(EstadoLote.Vencido, ReglasLote.Estado(L3, Co(2026, 11, 30, 0, 0, 0)));
    }

    [Fact]
    public void Un_lote_sin_puntos_positivos_no_se_puede_abonar()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Lote("L-X", "C-16/2026", 0, Co(2026, 11, 1)));
    }
}
