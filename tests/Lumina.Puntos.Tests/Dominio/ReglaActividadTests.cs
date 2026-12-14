using Lumina.Puntos.Dominio;
using static Lumina.Puntos.Tests.Dominio.Datos41;

namespace Lumina.Puntos.Tests.Dominio;

public sealed class ReglaActividadTests
{
    [Theory]
    [InlineData("C-16/2026", true)]  // AS-10233, AS-20418
    [InlineData("C-15/2026", true)]  // AS-31507
    [InlineData("C-14/2026", false)] // AS-40962
    [InlineData(null, false)]
    public void El_19_de_noviembre_son_activas_las_que_facturaron_en_C16_o_C15(string? ultimaFacturada, bool activa)
    {
        Assert.Equal(activa, ReglaActividad.EsActiva(ultimaFacturada, Cal41, Co(2026, 11, 19, 8, 45)));
    }

    [Fact]
    public void Al_cerrar_C17_quien_facturo_por_ultima_vez_en_C15_deja_de_estar_activa()
    {
        Assert.True(ReglaActividad.EsActiva("C-15/2026", Cal41, Co(2026, 11, 29, 23, 59, 59)));
        Assert.False(ReglaActividad.EsActiva("C-15/2026", Cal41, Co(2026, 11, 30, 0, 0, 0)));
    }

    [Fact]
    public void La_campana_en_curso_no_cuenta_como_cerrada()
    {
        // El 19-nov C-17 está en curso: las dos cerradas son C-16 y C-15, no C-17 y C-16.
        Assert.True(ReglaActividad.EsActiva("C-15/2026", Cal41, Co(2026, 11, 19)));
    }
}
