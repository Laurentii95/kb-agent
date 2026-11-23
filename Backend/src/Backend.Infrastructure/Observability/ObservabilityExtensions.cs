using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.HealthChecks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Templates;

namespace Backend.Infrastructure.Observability;

/// <summary>Logs, traces and metrics of every backend process, configured the same way in each host.</summary>
public static class ObservabilityExtensions
{
    private const string JsonLogTemplate =
        "{ {timestamp: @t, level: @l, message: @m, exception: @x, trace_id: @tr, span_id: @sp, ..@p} }\n";

    private const string OwnInstrumentation = "Backend.*";

    private const string NpgsqlInstrumentation = "Npgsql";

    private const string EnvironmentAttribute = "deployment.environment.name";

    /// <summary>
    /// Writes structured JSON logs to stdout and exports traces and metrics over OTLP, all identified by the service,
    /// its version and the environment.
    /// </summary>
    /// <param name="builder">The host builder of the process.</param>
    /// <param name="serviceName">The name of the process, the same as its container image.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder, string serviceName)
    {
        var appVersion = new AppVersion();
        builder.Services.AddSingleton<IAppVersion>(appVersion);
        var environmentName = builder.Environment.EnvironmentName;

        builder.Services.AddOptions<ObservabilityOptions>()
            .BindConfiguration(ObservabilityOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var options = builder.Configuration.GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>()
            ?? new ObservabilityOptions();

        builder.Services.AddSerilog(
            logger => logger
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("service", serviceName)
                .Enrich.WithProperty("service.version", appVersion.Version)
                .Enrich.WithProperty("environment", environmentName)
                .WriteTo.Console(new ExpressionTemplate(JsonLogTemplate)),
            writeToProviders: options.ExportLogsOverOtlp);

        var openTelemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName, serviceVersion: appVersion.Version)
                .AddAttributes([new(EnvironmentAttribute, environmentName)]))
            .WithTracing(tracing => tracing
                .AddSource(OwnInstrumentation, NpgsqlInstrumentation)
                .AddAspNetCoreInstrumentation(aspNetCore => aspNetCore.Filter =
                    context => !context.Request.Path.StartsWithSegments(HealthCheckExtensions.PathPrefix))
                .AddHttpClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddMeter(OwnInstrumentation, NpgsqlInstrumentation)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation());

        if (options.ExportLogsOverOtlp)
        {
            openTelemetry.WithLogging();
        }

        openTelemetry.UseOtlpExporter();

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
