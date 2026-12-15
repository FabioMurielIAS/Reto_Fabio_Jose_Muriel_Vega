namespace Lumina.Api.Infraestructura;

/// <summary>
/// Reloj que arranca en un instante elegido y avanza en tiempo real. Solo en Development, para que la demostración
/// reproduzca los datos de 4.1 (19 de noviembre, campaña C-17) en cualquier fecha. Producción usa el reloj del sistema.
/// </summary>
public sealed class RelojDeDemostracion(DateTimeOffset inicio) : TimeProvider
{
    private readonly TimeSpan desfase = inicio - TimeProvider.System.GetUtcNow();

    public override DateTimeOffset GetUtcNow() => TimeProvider.System.GetUtcNow() + desfase;

    /// <summary>Usa <c>Reloj:Inicio</c> (por ejemplo 2026-11-19T08:00:00-05:00) solo si el entorno es Development.</summary>
    public static TimeProvider Elegir(IConfiguration configuracion, IHostEnvironment entorno) =>
        entorno.IsDevelopment() && DateTimeOffset.TryParse(configuracion["Reloj:Inicio"], out var inicio)
            ? new RelojDeDemostracion(inicio)
            : TimeProvider.System;
}
