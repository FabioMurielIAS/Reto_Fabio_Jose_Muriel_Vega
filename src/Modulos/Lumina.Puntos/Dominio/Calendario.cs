namespace Lumina.Puntos.Dominio;

/// <summary>
/// Calendario de campañas ordenado y validado. Es la única fuente para vencimientos, campaña vigente y actividad.
/// </summary>
public sealed class Calendario
{
    /// <summary>Los puntos de un lote vencen al cierre de la sexta campaña después de su campaña de origen (glosario 4.3).</summary>
    public const int CampanasHastaVencimiento = 6;

    private readonly IReadOnlyList<Campana> _porOrden;
    private readonly Dictionary<string, Campana> _porCodigo;

    public Calendario(IEnumerable<Campana> campanas)
    {
        _porOrden = campanas.OrderBy(c => c.Orden).ToList();
        if (_porOrden.Count == 0)
        {
            throw new ArgumentException("El calendario no puede estar vacío.", nameof(campanas));
        }

        _porCodigo = new Dictionary<string, Campana>(StringComparer.Ordinal);
        for (var i = 0; i < _porOrden.Count; i++)
        {
            var actual = _porOrden[i];
            if (!_porCodigo.TryAdd(actual.Codigo, actual))
            {
                throw new ArgumentException($"La campaña {actual.Codigo} está repetida.", nameof(campanas));
            }

            if (i == 0)
            {
                continue;
            }

            // Orden consecutivo y sin huecos de tiempo: de esto dependen "seis campañas después" y "las dos últimas cerradas".
            var anterior = _porOrden[i - 1];
            if (actual.Orden != anterior.Orden + 1)
            {
                throw new ArgumentException($"El orden salta de {anterior.Codigo} ({anterior.Orden}) a {actual.Codigo} ({actual.Orden}).", nameof(campanas));
            }

            if (actual.Inicio != anterior.FinExclusivo)
            {
                throw new ArgumentException($"{actual.Codigo} no empieza justo después del cierre de {anterior.Codigo}.", nameof(campanas));
            }
        }
    }

    public IReadOnlyList<Campana> Campanas => _porOrden;

    public Campana Obtener(string codigo) =>
        _porCodigo.TryGetValue(codigo, out var campana)
            ? campana
            : throw new CampanaFueraDeCalendarioException($"La campaña {codigo} no está en el calendario.");

    /// <summary>Instante de vencimiento de un lote: el cierre de la campaña de origen + 6.</summary>
    public DateTimeOffset VencimientoDe(string campanaOrigen)
    {
        var origen = Obtener(campanaOrigen);
        var ordenDestino = origen.Orden + CampanasHastaVencimiento;
        var destino = _porOrden.FirstOrDefault(c => c.Orden == ordenDestino)
            ?? throw new CampanaFueraDeCalendarioException(
                $"El calendario no llega a la sexta campaña después de {campanaOrigen}; no se puede calcular el vencimiento.");
        return destino.Cierre;
    }

    /// <summary>Campaña en curso en el instante dado, o null si el instante cae fuera del calendario.</summary>
    public Campana? Vigente(DateTimeOffset instante) => _porOrden.FirstOrDefault(c => c.Contiene(instante));

    /// <summary>Las <paramref name="cantidad"/> campañas cerradas más recientes, de la más nueva a la más antigua.</summary>
    public IReadOnlyList<Campana> UltimasCerradas(DateTimeOffset instante, int cantidad) =>
        _porOrden.Where(c => c.EstaCerrada(instante))
            .OrderByDescending(c => c.Orden)
            .Take(cantidad)
            .ToList();
}

public sealed class CampanaFueraDeCalendarioException(string mensaje) : InvalidOperationException(mensaje);
