using System.Text.Json;
using Lumina.Api.Infraestructura;
using Lumina.Compartido.Datos;
using Lumina.Compartido.Seguridad;

var builder = WebApplication.CreateBuilder(args);

var modulos = ModulosRegistrados.Todos();
foreach (var modulo in modulos)
{
    builder.Services.AddSingleton(modulo);
    modulo.AgregarServicios(builder.Services, builder.Configuration);
}

// Reloj inyectable: toda regla de negocio pregunta "qué hora es" a TimeProvider (las pruebas lo fijan).
// En Development, Reloj:Inicio permite demostrar con los datos de 4.1 (ver README); si no, reloj del sistema.
builder.Services.AddSingleton(RelojDeDemostracion.Elegir(builder.Configuration, builder.Environment));

builder.Services.AgregarPersistencia();
builder.Services.AgregarSesionSimulada(builder.Configuration);

// Contrato 4.2 en snake_case: disponible_desde, saldo_disponible, calculado_en...
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

// Errores no controlados → 500 genérico (ProblemDetails) sin trazas ni datos de la asesora.
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi(o => o.AddDocumentTransformer<OpenApiBearer>());
builder.Services.AddHealthChecks().AddDbContextCheck<LuminaDbContext>("postgres");

var app = builder.Build();

await app.PrepararBaseDeDatosAsync();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Lumina Puntos v1");
        o.DocumentTitle = "Lumina Puntos API";
    });
}

// Tableta compartida (Ley 1581): ninguna respuesta de la API con datos de la asesora queda en la caché del navegador.
app.Use((contexto, siguiente) =>
{
    if (contexto.Request.Path.StartsWithSegments("/api"))
    {
        contexto.Response.Headers.CacheControl = "no-store";
        contexto.Response.Headers.Pragma = "no-cache";
    }

    return siguiente();
});

app.UseAuthentication();
app.UseAuthorization();

SesionDesarrollo.MapearSiEsDesarrollo(app);

// Salud operativa (no es un endpoint de negocio): la usan docker compose y el monitoreo.
app.MapHealthChecks("/health");

foreach (var modulo in modulos)
{
    modulo.MapearEndpoints(app);
}

app.Run();

// Expone Program a WebApplicationFactory en las pruebas de integración.
public partial class Program;
