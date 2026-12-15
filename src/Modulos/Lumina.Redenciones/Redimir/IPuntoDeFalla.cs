namespace Lumina.Redenciones.Redimir;

/// <summary>
/// Costura de pruebas: en producción no hace nada; una prueba lo reemplaza para lanzar una excepción a mitad de la
/// transacción y comprobar que no queda ningún cambio parcial.
/// </summary>
public interface IPuntoDeFalla
{
    void DespuesDeDescontarExistencias();
}

internal sealed class SinFalla : IPuntoDeFalla
{
    public void DespuesDeDescontarExistencias()
    {
    }
}
