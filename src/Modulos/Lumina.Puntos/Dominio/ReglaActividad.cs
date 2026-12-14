namespace Lumina.Puntos.Dominio;

/// <summary>
/// Asesora activa: tiene pedido facturado en al menos una de las dos últimas campañas cerradas en el momento
/// de la redención (glosario 4.3). La campaña en curso no cuenta como cerrada.
/// </summary>
public static class ReglaActividad
{
    public const int CampanasCerradasConsideradas = 2;

    /// <param name="ultimaCampanaFacturada">Código de la última campaña con pedido facturado, o null si nunca facturó.</param>
    public static bool EsActiva(string? ultimaCampanaFacturada, Calendario calendario, DateTimeOffset ahora)
    {
        if (ultimaCampanaFacturada is null)
        {
            return false;
        }

        var cerradas = calendario.UltimasCerradas(ahora, CampanasCerradasConsideradas);
        if (cerradas.Count == 0)
        {
            return false;
        }

        // Si la última facturada es igual o posterior a la más antigua de las dos cerradas, facturó en esa ventana.
        // Supuesto S-14: si la última facturada es la campaña en curso, se considera activa (ver DECISIONES.md).
        var ultima = calendario.Obtener(ultimaCampanaFacturada);
        return ultima.Orden >= cerradas.Min(c => c.Orden);
    }
}
