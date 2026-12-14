using Lumina.Puntos.Dominio;
using static Lumina.Puntos.Tests.Dominio.Datos41;

namespace Lumina.Puntos.Tests.Dominio;

public sealed class CalendarioTests
{
    [Theory]
    [InlineData("C-10/2026", "2026-11-08T23:59:59-05:00")] // L-1 → C-16
    [InlineData("C-11/2026", "2026-11-29T23:59:59-05:00")] // L-3 → C-17
    [InlineData("C-12/2026", "2026-12-20T23:59:59-05:00")] // L-2 → C-18
    [InlineData("C-13/2026", "2027-01-10T23:59:59-05:00")] // L-5 → C-01/2027 (cruza de año)
    [InlineData("C-14/2026", "2027-01-31T23:59:59-05:00")] // L-9 → C-02/2027
    [InlineData("C-15/2026", "2027-02-21T23:59:59-05:00")] // L-6, L-7 → C-03/2027
    [InlineData("C-16/2026", "2027-03-14T23:59:59-05:00")] // L-4, L-10 → C-04/2027
    [InlineData("C-09/2026", "2026-10-18T23:59:59-05:00")] // L-8 → C-15
    public void El_vencimiento_es_el_cierre_de_la_sexta_campana_siguiente(string origen, string esperado)
    {
        Assert.Equal(DateTimeOffset.Parse(esperado), Cal41.VencimientoDe(origen));
    }

    [Fact]
    public void Sin_sexta_campana_en_el_calendario_no_inventa_un_vencimiento()
    {
        Assert.Throws<CampanaFueraDeCalendarioException>(() => Cal41.VencimientoDe("C-04/2027"));
        Assert.Throws<CampanaFueraDeCalendarioException>(() => Cal41.VencimientoDe("C-99/2026"));
    }

    [Fact]
    public void Rechaza_calendarios_con_huecos_o_saltos_de_orden()
    {
        var c1 = Campana.DeTresSemanas("A", 1, new DateOnly(2026, 5, 25));
        var conHueco = Campana.DeTresSemanas("B", 2, new DateOnly(2026, 6, 22));
        var conSalto = Campana.DeTresSemanas("B", 3, new DateOnly(2026, 6, 15));

        Assert.Throws<ArgumentException>(() => new Calendario([c1, conHueco]));
        Assert.Throws<ArgumentException>(() => new Calendario([c1, conSalto]));
        Assert.Throws<ArgumentException>(() => Campana.DeTresSemanas("X", 1, new DateOnly(2026, 5, 26)));
    }

    [Fact]
    public void La_campana_vigente_cambia_exactamente_el_lunes_a_medianoche()
    {
        Assert.Equal("C-17/2026", Cal41.Vigente(Co(2026, 11, 19, 8, 10))!.Codigo);
        Assert.Equal("C-17/2026", Cal41.Vigente(Co(2026, 11, 29, 23, 59, 59))!.Codigo);
        Assert.Equal("C-18/2026", Cal41.Vigente(Co(2026, 11, 30))!.Codigo);
        Assert.Null(Cal41.Vigente(Co(2026, 5, 24, 23, 59, 59)));
    }

    [Fact]
    public void Las_ultimas_cerradas_el_19_de_noviembre_son_C16_y_C15()
    {
        var cerradas = Cal41.UltimasCerradas(Co(2026, 11, 19, 8, 10), 2);

        Assert.Equal(["C-16/2026", "C-15/2026"], cerradas.Select(c => c.Codigo));
    }
}
