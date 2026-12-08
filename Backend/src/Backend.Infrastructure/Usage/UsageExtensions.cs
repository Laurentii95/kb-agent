using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Usage;

/// <summary>Registration of the usage meter of the tenants.</summary>
public static class UsageExtensions
{
    /// <summary>Registers the usage meter of the tenants; it needs the application database.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddTenantUsageMeter(this IServiceCollection services) =>
        services.AddScoped<ITenantUsageMeter, TenantUsageMeter>();
}
