using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Templates;

namespace Backend.Infrastructure.Observability;

/// <summary>Logs, traces and metrics of every backend process, configured the same way in each host.</summary>
public static class ObservabilityExtensions
{
    private const string JsonLogTemplate =
        "{ {timestamp: @t, level: @l, message: @m, exception: @x, trace_id: @tr, span_id: @sp, ..@p} }\n";

    /// <summary>Writes structured JSON logs to stdout, enriched with the service, its version and the environment.</summary>
    /// <param name="builder">The host builder of the process.</param>
    /// <param name="serviceName">The name of the process, the same as its container image.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder, string serviceName)
    {
        var appVersion = new AppVersion();

        builder.Services.AddSerilog(logger => logger
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("service", serviceName)
            .Enrich.WithProperty("service.version", appVersion.Version)
            .Enrich.WithProperty("environment", builder.Environment.EnvironmentName)
            .WriteTo.Console(new ExpressionTemplate(JsonLogTemplate)));

        return builder;
    }

    /// <summary>Logs one entry per HTTP request, with its status code and duration.</summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application, for chaining.</returns>
    public static WebApplication UseRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        return app;
    }
}
