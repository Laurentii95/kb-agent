using Backend.Application.Tests.Accounts;
using Backend.Domain.Tenants;
using Backend.Testing;
using MediatR;

namespace Backend.Application.Tests.Collections;

/// <summary>Sends the collection use cases as a test user, signed in to the tenant set on it.</summary>
public sealed class CollectionCaller
{
    private readonly ApplicationHost _host;

    public CollectionCaller(ApplicationHost host)
    {
        _host = host;
    }

    /// <summary>Sends a command or query as the given user.</summary>
    /// <param name="user">The caller, signed in to its active tenant with its role there.</param>
    /// <param name="request">The command or query.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> SendAsAsync<TResponse>(TestUser user, IRequest<TResponse> request)
    {
        var caller = AccountScenarios.SignedIn(user.Id, user.ActiveTenantId, user.TenantRole ?? TenantRole.Member);
        return (await _host.SendInRequestAsync(request, caller)).Response;
    }
}
