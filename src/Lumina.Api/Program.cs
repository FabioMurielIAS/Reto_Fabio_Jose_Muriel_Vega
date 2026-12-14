using System.Text.Json;
using Lumina.Api.Infraestructura;
using Lumina.Compartido.Datos;
using Lumina.Compartido.Modulos;
using Lumina.Puntos;
using Lumina.Redenciones;

var builder = WebApplication.CreateBuilder(args);

// Módulos del monolito. Agregar un módulo nuevo = una línea aquí.
IModulo[] modulos = [new PuntosModulo(), new RedencionesModulo()];
foreach (var modulo in modulos)
{
    builder.Services.AddSingleton(modulo);
    modulo.AgregarServicios(builder.Services, builder.Configuration);
}

// Reloj inyectable: toda regla de negocio pregunta "qué hora es" a TimeProvider (las pruebas lo fijan).
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AgregarPersistencia();

// Contrato 4.2 en snake_case: disponible_desde, saldo_disponible, calculado_en...
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<LuminaDbContext>("postgres");

var app = builder.Build();

await app.MigrarBaseDeDatosAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Lumina Puntos v1");
        o.DocumentTitle = "Lumina Puntos API";
    });
}

// Salud operativa (no es un endpoint de negocio): la usan docker compose y el monitoreo.
app.MapHealthChecks("/health");

foreach (var modulo in modulos)
{
    modulo.MapearEndpoints(app);
}

app.Run();

// Expone Program a WebApplicationFactory en las pruebas de integración.
public partial class Program;
