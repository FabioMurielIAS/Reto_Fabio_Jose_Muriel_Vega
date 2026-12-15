using Lumina.Puntos.Datos;
using Lumina.Redenciones.Datos;
using Microsoft.EntityFrameworkCore;

namespace Lumina.Api.Tests.Infraestructura;

/// <summary>Foto de lotes, existencias y redenciones para comprobar que un 4xx o un 500 no dejó cambios.</summary>
public sealed record Instantanea(string Lotes, string Existencias, int Redenciones, int Consumos, int Claves)
{
    public static async Task<Instantanea> TomarAsync(string cadena)
    {
        await using var db = PostgresFixture.CrearContexto(cadena);
        var lotes = await db.Set<LoteEntidad>().OrderBy(l => l.Codigo).Select(l => l.Codigo + "=" + l.Restante).ToListAsync();
        var existencias = await db.Set<PremioCentroEntidad>().OrderBy(p => p.Premio).Select(p => p.Premio + "=" + p.Existencias).ToListAsync();
        return new Instantanea(
            string.Join(",", lotes),
            string.Join(",", existencias),
            await db.Set<RedencionEntidad>().CountAsync(),
            await db.Set<ConsumoEntidad>().CountAsync(),
            await db.Set<IdempotenciaEntidad>().CountAsync());
    }

    public static async Task<int> RestanteAsync(string cadena, string lote)
    {
        await using var db = PostgresFixture.CrearContexto(cadena);
        return await db.Set<LoteEntidad>().Where(l => l.Codigo == lote).Select(l => l.Restante).SingleAsync();
    }

    public static async Task<int> ExistenciasAsync(string cadena, string premio)
    {
        await using var db = PostgresFixture.CrearContexto(cadena);
        return await db.Set<PremioCentroEntidad>().Where(p => p.Premio == premio && p.Centro == "CS-PEI").Select(p => p.Existencias).SingleAsync();
    }
}

public static class ClienteRedencion
{
    public const string Ruta = "/api/v1/redenciones";

    public static Task<HttpResponseMessage> RedimirAsync(this HttpClient cliente, string premio, int cantidad, Guid clave) =>
        cliente.EnviarCrudoAsync($$"""{"premio":"{{premio}}","cantidad":{{cantidad}}}""", clave.ToString());

    public static Task<HttpResponseMessage> EnviarCrudoAsync(this HttpClient cliente, string cuerpo, string? clave)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Post, Ruta)
        {
            Content = new StringContent(cuerpo, System.Text.Encoding.UTF8, "application/json"),
        };
        if (clave is not null)
        {
            peticion.Headers.Add("Idempotency-Key", clave);
        }

        return cliente.SendAsync(peticion);
    }
}
