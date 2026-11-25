using System.Diagnostics;

namespace Backend.Api.Errors;

/// <summary>Registration of the problem responses and of the handler of unexpected exceptions.</summary>
public static class ErrorHandlingExtensions
{
    private const string TraceIdExtension = "traceId";

    /// <summary>
    /// Registers problem responses carrying the trace id of the request, and the global exception handler, which also
    /// answers the requests whose parameters cannot be read, in every environment.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = AddTraceId);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    private static void AddTraceId(ProblemDetailsContext context) =>
        context.ProblemDetails.Extensions[TraceIdExtension] =
            Activity.Current?.TraceId.ToHexString() ?? context.HttpContext.TraceIdentifier;
}
