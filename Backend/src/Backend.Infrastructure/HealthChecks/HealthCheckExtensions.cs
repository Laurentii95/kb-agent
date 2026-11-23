using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.HealthChecks;

/// <summary>The liveness and readiness endpoints every backend process exposes to its orchestrator.</summary>
public static class HealthCheckExtensions
{
    /// <summary>The path prefix of the health endpoints, which are never traced or logged per request.</summary>
    public const string PathPrefix = "/health";

    private const string ReadyTag = "ready";

    /// <summary>Registers the health checks of the process: readiness requires the application database.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddProbes(this IServiceCollection services)
    {
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>(tags: [ReadyTag]);
        return services;
    }

    /// <summary>Maps the liveness endpoint, which checks no dependency, and the readiness endpoint.</summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application, for chaining.</returns>
    public static WebApplication MapProbes(this WebApplication app)
    {
        app.MapHealthChecks($"{PathPrefix}/live", new HealthCheckOptions { Predicate = _ => false }).ShortCircuit();
        app.MapHealthChecks($"{PathPrefix}/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) })
            .ShortCircuit();
        return app;
    }
}
