using Lumina.Puntos.Dominio;
using static Lumina.Puntos.Tests.Dominio.Datos41;

namespace Lumina.Puntos.Tests.Dominio;

public sealed class CalculoSaldoTests
{
    [Fact]
    public void AS10233_tiene_2100_disponibles_el_19_de_noviembre_a_las_0810()
    {
        var saldo = CalculoSaldo.Calcular(As10233Inicial, Co(2026, 11, 19, 8, 10));

        // No cuentan L-1 (200 vencidos el 8-nov) ni L-4 (700 en tránsito).
        Assert.Equal(2100, saldo.Disponible);
        Assert.Equal([new LoteEnTransito("L-4", 700, Co(2026, 11, 20, 15, 0))], saldo.EnTransito);
        Assert.Equal(
            [new LotePorVencer("L-3", 1300, Co(2026, 11, 29, 23, 59, 59)), new LotePorVencer("L-2", 800, Co(2026, 12, 20, 23, 59, 59))],
            saldo.PorVencer);
    }

    [Fact]
    public void Los_puntos_vencidos_no_aparecen_en_ninguna_lista()
    {
        var saldo = CalculoSaldo.Calcular([L7, L8], Co(2026, 11, 19, 8, 31)); // AS-31507

        Assert.Equal(820, saldo.Disponible);
        Assert.DoesNotContain(saldo.PorVencer, l => l.Lote == "L-8");
        Assert.Empty(saldo.EnTransito);
    }

    [Fact]
    public void Una_asesora_inactiva_igual_tiene_saldo()
    {
        Assert.Equal(900, CalculoSaldo.Calcular([L9], Co(2026, 11, 19, 8, 45)).Disponible); // AS-40962
    }

    [Fact]
    public void Lotes_agotados_no_se_listan()
    {
        var saldo = CalculoSaldo.Calcular([L3 with { Restante = 0 }, L2 with { Restante = 300 }], Co(2026, 11, 19, 8, 15));

        Assert.Equal(300, saldo.Disponible);
        Assert.Equal([new LotePorVencer("L-2", 300, Co(2026, 12, 20, 23, 59, 59))], saldo.PorVencer);
    }
}
