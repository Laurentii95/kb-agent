using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.Audit;
using Backend.Infrastructure.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Backend.Infrastructure.Persistence;

/// <summary>Registration of the application database.</summary>
public static class PersistenceExtensions
{
    /// <summary>Registers the application database context, connected as the application role, with vectors, and retried on transient failures, and the audit log and job queue stored in it.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(
                provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default,
                npgsql => npgsql.EnableRetryOnFailure().ConfigureDataSource(dataSource => dataSource.UseVector())));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddScoped<ITenantAuditTrail, TenantAuditTrail>();
        services.AddScoped<IJobQueue, JobQueue>();
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
