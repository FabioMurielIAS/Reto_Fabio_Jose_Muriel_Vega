using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lumina.Compartido.Modulos;

/// <summary>
/// Contrato que cada módulo del monolito implementa para enchufarse al host.
/// El host no conoce los detalles internos del módulo: solo le pide servicios, endpoints y su modelo de datos.
/// </summary>
public interface IModulo
{
    /// <summary>Nombre corto del módulo (para logs y diagnóstico).</summary>
    string Nombre { get; }

    /// <summary>Ensamblado donde viven las <c>IEntityTypeConfiguration</c> del módulo.</summary>
    Assembly EnsambladoDeDatos { get; }

    void AgregarServicios(IServiceCollection servicios, IConfiguration configuracion);

    void MapearEndpoints(IEndpointRouteBuilder rutas);

    /// <summary>Configuración de modelo que no es de una entidad (secuencias, funciones). Opcional.</summary>
    void ConfigurarModelo(ModelBuilder modelo)
    {
    }
}
