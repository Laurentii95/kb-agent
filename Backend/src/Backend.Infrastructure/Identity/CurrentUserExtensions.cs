using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Identity;

/// <summary>Registration of the current user of a request.</summary>
public static class CurrentUserExtensions
{
    /// <summary>
    /// Registers the current user, read from the authenticated principal of each request, and the account context
    /// that lets the account use cases act as a user before sign-in.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddCurrentUser(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ClaimsCurrentUser>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<ClaimsCurrentUser>());
        services.AddScoped<IAccountContext, AccountContext>();
        return services;
    }
}
