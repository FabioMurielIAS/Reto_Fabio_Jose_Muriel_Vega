using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Lumina.Api.Infraestructura;

/// <summary>Declara el esquema Bearer en el documento OpenAPI para usar "Authorize" en Swagger UI.</summary>
internal sealed class OpenApiBearer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument documento, OpenApiDocumentTransformerContext contexto, CancellationToken ct)
    {
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        documento.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token de sesión simulada: dotnet run --project tools/EmitirToken -- AS-10233 ASESORA CS-PEI",
        };
        documento.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", documento)] = [] }];
        return Task.CompletedTask;
    }
}
