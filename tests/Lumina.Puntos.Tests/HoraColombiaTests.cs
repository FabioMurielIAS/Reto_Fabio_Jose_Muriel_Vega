using Lumina.Compartido.Tiempo;
using Microsoft.Extensions.Time.Testing;

namespace Lumina.Puntos.Tests;

public sealed class HoraColombiaTests
{
    [Fact]
    public void Ahora_usa_el_reloj_inyectado_y_expone_desfase_menos_cinco()
    {
        var reloj = new FakeTimeProvider(HoraColombia.Crear(2026, 11, 19, 8, 10));

        var ahora = HoraColombia.Ahora(reloj);

        Assert.Equal(TimeSpan.FromHours(-5), ahora.Offset);
        Assert.Equal("2026-11-19T08:10:00-05:00", ahora.ToString("yyyy-MM-ddTHH:mm:sszzz"));
    }
}
