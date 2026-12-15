namespace Lumina.Compartido.Contratos;

/// <summary>
/// Forma "Redencion" del contrato 4.2. La usan el POST (respuesta 201) y el GET (redenciones_recientes),
/// que viven en módulos distintos; por eso está en el núcleo compartido.
/// </summary>
public sealed record RedencionContrato(
    string Id,
    string Asesora,
    string? Centro,
    string Premio,
    int Cantidad,
    int Puntos,
    IReadOnlyList<ConsumoContrato> Consumos,
    int SaldoDisponible,
    DateTimeOffset FechaHora);

public sealed record ConsumoContrato(string Lote, int Puntos, DateTimeOffset Vence);
