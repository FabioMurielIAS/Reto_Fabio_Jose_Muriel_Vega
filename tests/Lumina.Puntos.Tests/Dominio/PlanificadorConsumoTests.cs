using Lumina.Puntos.Dominio;
using static Lumina.Puntos.Tests.Dominio.Datos41;

namespace Lumina.Puntos.Tests.Dominio;

public sealed class PlanificadorConsumoTests
{
    [Fact]
    public void Consume_primero_el_lote_que_vence_antes_aunque_se_haya_abonado_despues()
    {
        // L-3 (C-11, abonado 2-sep) vence antes que L-2 (C-12, abonado 25-ago).
        var plan = PlanificadorConsumo.Planificar(As10233Inicial, 1800, Co(2026, 11, 19, 8, 14));

        Assert.True(plan.Alcanza);
        Assert.Equal(
            [new ConsumoLote("L-3", 1300, Co(2026, 11, 29, 23, 59, 59)), new ConsumoLote("L-2", 500, Co(2026, 12, 20, 23, 59, 59))],
            plan.Consumos);
        Assert.Equal(1800, plan.Consumos.Sum(c => c.Puntos));
        Assert.Equal(300, plan.SaldoRestante);
    }

    [Fact]
    public void No_alcanza_si_solo_cuenta_con_puntos_en_transito_o_vencidos()
    {
        var plan = PlanificadorConsumo.Planificar(As10233Inicial, 2400, Co(2026, 11, 19, 8, 10)); // S1

        Assert.False(plan.Alcanza);
        Assert.Equal(2100, plan.Disponible);
        Assert.Empty(plan.Consumos);
    }

    [Fact]
    public void Redenciones_historicas_de_AS10233_salen_de_L1_y_lo_dejan_en_200() // S-05
    {
        var lotes = new[] { L1, L2, L3, L4 }.ToList();

        var p1 = PlanificadorConsumo.Planificar(lotes, 600, Co(2026, 10, 26, 10, 10));
        var tras1 = PlanificadorConsumo.Aplicar(lotes, p1);
        var p2 = PlanificadorConsumo.Planificar(tras1, 300, Co(2026, 11, 8, 21, 30)); // L-1 aún vale hasta las 23:59:59
        var tras2 = PlanificadorConsumo.Aplicar(tras1, p2);

        Assert.Equal([new ConsumoLote("L-1", 600, Co(2026, 11, 8, 23, 59, 59))], p1.Consumos);
        Assert.Equal([new ConsumoLote("L-1", 300, Co(2026, 11, 8, 23, 59, 59))], p2.Consumos);
        Assert.Equal([200, 800, 1300, 700], tras2.Select(l => l.Restante));
    }

    [Fact]
    public void Empate_de_vencimiento_se_decide_por_abono_y_luego_por_codigo() // S-03
    {
        var ahora = Co(2026, 11, 19, 9, 0);
        var antiguo = L6 with { Codigo = "L-B", AbonadoEn = Co(2026, 10, 1) };
        var reciente = L6 with { Codigo = "L-A", AbonadoEn = Co(2026, 10, 2) };
        var mismoAbonoA = L6 with { Codigo = "L-A" };
        var mismoAbonoB = L6 with { Codigo = "L-B" };

        Assert.Equal("L-B", PlanificadorConsumo.Planificar([reciente, antiguo], 100, ahora).Consumos[0].Lote);
        Assert.Equal("L-A", PlanificadorConsumo.Planificar([mismoAbonoB, mismoAbonoA], 100, ahora).Consumos[0].Lote);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-150)]
    public void Rechaza_puntos_no_positivos(int puntos)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PlanificadorConsumo.Planificar(As10233Inicial, puntos, Co(2026, 11, 19)));
    }

    [Fact]
    public void Aplicar_no_muta_los_lotes_recibidos()
    {
        var lotes = As10233Inicial;
        var plan = PlanificadorConsumo.Planificar(lotes, 1800, Co(2026, 11, 19, 8, 14));

        var despues = PlanificadorConsumo.Aplicar(lotes, plan);

        Assert.Equal(1300, lotes.Single(l => l.Codigo == "L-3").Restante);
        Assert.Equal(0, despues.Single(l => l.Codigo == "L-3").Restante);
        Assert.Equal(300, despues.Single(l => l.Codigo == "L-2").Restante);
    }
}
