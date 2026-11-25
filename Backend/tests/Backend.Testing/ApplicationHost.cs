using Backend.Application;
using Backend.Infrastructure.Identity;
using Backend.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Xunit;

namespace Backend.Testing;

/// <summary>The use cases of the API, with their real dependencies, run against the shared test database.</summary>
public sealed class ApplicationHost : IAsyncDisposable
{
    /// <summary>The address of the admin app the account links lead to.</summary>
    public const string AdminBaseUrl = "https://kb-agent.test/admin/";

    private readonly ServiceProvider _provider;

    public ApplicationHost(PostgresFixture postgres)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = postgres.ApplicationConnectionString,
                ["AccountLinks:AdminBaseUrl"] = AdminBaseUrl,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development });
        services.AddLogging();
        services.AddApplication();
        services.AddAccountLinks();
        services.AddCurrentUser();
        services.AddPersistence();
        services.AddIdentityAccounts();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    /// <summary>Sends a command or query in a new scope, as a request of an anonymous caller.</summary>
    /// <param name="request">The command or query.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, TestContext.Current.CancellationToken);
    }

    /// <summary>Runs an operation with the services of a new scope, as a request of an anonymous caller.</summary>
    /// <param name="operation">The operation.</param>
    /// <typeparam name="TResult">The result of the operation.</typeparam>
    /// <returns>The result of the operation.</returns>
    public async Task<TResult> RunAsync<TResult>(Func<IServiceProvider, Task<TResult>> operation)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await operation(scope.ServiceProvider);
    }

    public ValueTask DisposeAsync() => _provider.DisposeAsync();
}
