using Microsoft.AspNetCore.HttpOverrides;

namespace Backend.Api.Hosting;

/// <summary>Registration of the scheme forwarded by the gateway, which terminates TLS in front of the API.</summary>
public static class ForwardedSchemeExtensions
{
    /// <summary>
    /// Takes the scheme of each request from its <c>X-Forwarded-Proto</c> header, sent by the gateway, the only
    /// caller that can reach the API; the client address is not forwarded.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddForwardedScheme(this IServiceCollection services) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
}
