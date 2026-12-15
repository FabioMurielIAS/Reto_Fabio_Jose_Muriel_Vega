using System.Reflection;
using Lumina.Compartido.Modulos;
using Lumina.Puntos.ConsultarSaldo;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lumina.Puntos;

/// <summary>
/// Módulo Puntos. Organización interna por slice vertical:
///   Dominio/          reglas puras (vencimiento, tránsito, saldo, plan de consumo, actividad)
///   Datos/            entidades y configuraciones EF (campaña, asesora, lote)
///   ConsultarSaldo/   slice GET /api/v1/asesoras/{codigo}/puntos (endpoint + consulta + respuesta)
/// </summary>
public sealed class PuntosModulo : IModulo
{
    public string Nombre => "Puntos";

    public Assembly EnsambladoDeDatos => typeof(PuntosModulo).Assembly;

    public void AgregarServicios(IServiceCollection servicios, IConfiguration configuracion)
    {
        // El slice ConsultarSaldo solo usa servicios del host y el puerto IRedencionesRecientes (lo registra Redenciones).
    }

    public void MapearEndpoints(IEndpointRouteBuilder rutas)
    {
        ConsultarSaldoEndpoint.Mapear(rutas);
    }
}
