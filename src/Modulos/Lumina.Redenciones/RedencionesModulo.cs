using System.Reflection;
using Lumina.Compartido.Modulos;
using Lumina.Puntos.ConsultarSaldo;
using Lumina.Redenciones.Consultas;
using Lumina.Redenciones.Redimir;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lumina.Redenciones;

/// <summary>
/// Módulo Redenciones. Organización interna por slice vertical:
///   Datos/       entidades y configuraciones EF (premio por centro, redención, consumo, idempotencia)
///   Redimir/     slice POST /api/v1/redenciones (endpoint + validación + transacción + respuesta)
///   Consultas/   implementación del puerto IRedencionesRecientes que define Puntos
/// </summary>
public sealed class RedencionesModulo : IModulo
{
    public const string SecuenciaRedencion = "redencion_numero_seq";

    public string Nombre => "Redenciones";

    public Assembly EnsambladoDeDatos => typeof(RedencionesModulo).Assembly;

    public void AgregarServicios(IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddScoped<IRedencionesRecientes, RedencionesRecientes>();
        servicios.AddScoped<RedimirHandler>();
        servicios.TryAddSingleton<IPuntoDeFalla, SinFalla>();
    }

    public void MapearEndpoints(IEndpointRouteBuilder rutas) => RedimirEndpoint.Mapear(rutas);

    public void ConfigurarModelo(ModelBuilder modelo) =>
        modelo.HasSequence<long>(SecuenciaRedencion).StartsAt(1).IncrementsBy(1);
}
