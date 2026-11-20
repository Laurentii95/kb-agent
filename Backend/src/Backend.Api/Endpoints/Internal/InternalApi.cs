using Microsoft.AspNetCore.OpenApi;

namespace Backend.Api.Endpoints.Internal;

/// <summary>The internal API, consumed only by our own client apps (never by integrators): route prefix and OpenAPI document.</summary>
public static class InternalApi
{
    /// <summary>Name of the internal OpenAPI document, served at <c>/openapi/internal.json</c>.</summary>
    public const string DocumentName = "internal";

    private const string RoutePrefix = "/api/internal";

    /// <summary>Registers the internal OpenAPI document.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddInternalApiOpenApi(this IServiceCollection services)
        => services.AddOpenApi(DocumentName, options => options.CreateSchemaReferenceId = CreateSchemaReferenceId);

    /// <summary>Maps the route groups of the internal API.</summary>
    /// <param name="app">The application route builder.</param>
    /// <returns>The internal API route group.</returns>
    public static RouteGroupBuilder MapInternalApi(this IEndpointRouteBuilder app)
        => app.MapGroup(RoutePrefix).WithGroupName(DocumentName);

    // Endpoint contracts are nested records named Request and Response: prefixing the endpoint class
    // gives unique schema names (CreateCollectionResponse) for the generated frontend client.
    private static string? CreateSchemaReferenceId(System.Text.Json.Serialization.Metadata.JsonTypeInfo typeInfo)
        => typeInfo.Type.DeclaringType is { } endpoint
            ? endpoint.Name + typeInfo.Type.Name
            : OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
}
