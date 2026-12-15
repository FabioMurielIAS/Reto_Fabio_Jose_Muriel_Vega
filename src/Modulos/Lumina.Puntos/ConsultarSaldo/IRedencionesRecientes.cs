using Lumina.Compartido.Contratos;

namespace Lumina.Puntos.ConsultarSaldo;

/// <summary>
/// Puerto que define Puntos (el consumidor) y que implementa el módulo Redenciones.
/// Redenciones ya depende de Puntos; con esta inversión Puntos no depende de Redenciones y no hay ciclo.
/// </summary>
public interface IRedencionesRecientes
{
    Task<IReadOnlyList<RedencionContrato>> ObtenerAsync(string asesora, int maximo, CancellationToken ct);
}
