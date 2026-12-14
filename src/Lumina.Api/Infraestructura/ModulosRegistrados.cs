using Lumina.Compartido.Modulos;
using Lumina.Puntos;
using Lumina.Redenciones;

namespace Lumina.Api.Infraestructura;

/// <summary>Módulos del monolito. Agregar un módulo nuevo = una línea aquí.</summary>
public static class ModulosRegistrados
{
    public static IModulo[] Todos() => [new PuntosModulo(), new RedencionesModulo()];
}
