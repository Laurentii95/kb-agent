using Backend.Application.Tests.Accounts;
using Backend.Domain.Collections;
using Backend.Domain.Tenants;
using Backend.Testing;
using MediatR;
using Xunit;

namespace Backend.Application.Tests.Members;

/// <summary>Tenants whose members have accounts, and the member use cases sent as one of them.</summary>
public sealed class MemberScenarios
{
    private readonly ApplicationHost _host;

    private readonly PostgresFixture _postgres;

    private readonly DatabaseRecords _records;

    public MemberScenarios(ApplicationHost host, PostgresFixture postgres, DatabaseRecords records)
    {
        _host = host;
        _postgres = postgres;
        _records = records;
    }

    private AccountScenarios Accounts => new(_host);

    /// <summary>Signs up a user, the owner of their own new tenant.</summary>
    /// <returns>The owner, in the new tenant.</returns>
    public async Task<TenantUser> CreateTenantAsync()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var (membershipId, tenantId) = (await _records.MembershipIdsOfAsync(account.Id)).Single();
        return new TenantUser(account.Id, account.Email, tenantId, TenantRole.Owner, membershipId);
    }

    /// <summary>Signs up a user and adds them to the tenant of another user.</summary>
    /// <param name="inTenantOf">A user of the tenant the new member joins.</param>
    /// <param name="role">The role of the new member.</param>
    /// <returns>The new member, in that tenant.</returns>
    public async Task<TenantUser> AddMemberAsync(TenantUser inTenantOf, TenantRole role = TenantRole.Member)
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var membership = Membership.Create(inTenantOf.TenantId, account.Id, role, TimeProvider.System.GetUtcNow());
        await using var context = _postgres.CreateDbContext(
            new TestUser { TenantId = inTenantOf.TenantId, TenantRole = TenantRole.Owner });
        context.Memberships.Add(membership);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return new TenantUser(account.Id, account.Email, inTenantOf.TenantId, role, membership.Id);
    }

    /// <summary>Creates a collection in the tenant of a user, with a viewer grant for another user of the tenant.</summary>
    /// <param name="inTenantOf">A user of the tenant.</param>
    /// <param name="grantee">The user who receives the grant.</param>
    /// <returns>The new collection.</returns>
    public async Task<Collection> CreateCollectionGrantedToAsync(TenantUser inTenantOf, TenantUser grantee)
    {
        var now = TimeProvider.System.GetUtcNow();
        var collection = Collection.Create(inTenantOf.TenantId, $"Collection {Guid.CreateVersion7()}", null, inTenantOf.UserId, now);
        await using var context = _postgres.CreateDbContext(
            new TestUser { TenantId = inTenantOf.TenantId, TenantRole = TenantRole.Owner });
        context.Collections.Add(collection);
        context.CollectionGrants.Add(CollectionGrant.ForUser(collection, grantee.UserId, GrantLevel.Viewer, now));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return collection;
    }

    /// <summary>Sends a command or query as a user, signed in to their tenant with their role there.</summary>
    /// <param name="user">The caller.</param>
    /// <param name="request">The command or query.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> SendAsAsync<TResponse>(TenantUser user, IRequest<TResponse> request) =>
        (await _host.SendInRequestAsync(request, AccountScenarios.SignedIn(user.UserId, user.TenantId, user.Role))).Response;
}
