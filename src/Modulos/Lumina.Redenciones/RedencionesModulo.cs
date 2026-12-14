using System.Reflection;
using Lumina.Compartido.Modulos;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lumina.Redenciones;

/// <summary>
/// Módulo Redenciones. Organización interna por slice vertical:
///   Datos/     entidades y configuraciones EF (premio por centro, redención, consumo, idempotencia)
///   Redimir/   slice POST /api/v1/redenciones (endpoint + validación + transacción + respuesta)
/// Usa las reglas del módulo Puntos solo a través de su API pública.
/// </summary>
public sealed class RedencionesModulo : IModulo
{
    public const string SecuenciaRedencion = "redencion_numero_seq";

    public string Nombre => "Redenciones";

    public Assembly EnsambladoDeDatos => typeof(RedencionesModulo).Assembly;

    public void AgregarServicios(IServiceCollection servicios, IConfiguration configuracion)
    {
        // Se registran los servicios del slice Redimir cuando se implemente (tareas 5.x).
    }

    public void MapearEndpoints(IEndpointRouteBuilder rutas)
    {
        // POST /api/v1/redenciones se mapea aquí (tarea 5.x).
    }

    public void ConfigurarModelo(ModelBuilder modelo) =>
        modelo.HasSequence<long>(SecuenciaRedencion).StartsAt(1).IncrementsBy(1);
}
