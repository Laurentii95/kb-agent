using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Infrastructure.Tests.Persistence;

public sealed class TransactionTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Commits_every_save_when_the_operation_succeeds()
    {
        var (owner, tenant) = NewTenant();
        await using var context = fixture.CreateDbContext(owner);

        await context.ExecuteInTransactionAsync(
            token => SaveTenantAndMembershipAsync(context, owner, tenant, succeeded: true, token),
            succeeded => succeeded,
            TestContext.Current.CancellationToken);

        (await CountMembershipsAsync(owner)).Should().Be(1);
    }

    [Fact]
    public async Task Rolls_back_every_save_when_the_operation_fails()
    {
        var (owner, tenant) = NewTenant();
        await using var context = fixture.CreateDbContext(owner);

        await context.ExecuteInTransactionAsync(
            token => SaveTenantAndMembershipAsync(context, owner, tenant, succeeded: false, token),
            succeeded => succeeded,
            TestContext.Current.CancellationToken);

        (await CountMembershipsAsync(owner)).Should().Be(0);
    }

    private static (TestUser Owner, Tenant Tenant) NewTenant()
    {
        var tenant = Tenant.Create($"Tenant {Guid.CreateVersion7()}", DateTimeOffset.UnixEpoch);
        return (new TestUser { TenantId = tenant.Id, TenantRole = TenantRole.Owner }, tenant);
    }

    private static async Task<bool> SaveTenantAndMembershipAsync(
        AppDbContext context, TestUser owner, Tenant tenant, bool succeeded, CancellationToken cancellationToken)
    {
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync(cancellationToken);
        context.Memberships.Add(Membership.Create(tenant.Id, owner.Id, TenantRole.Owner, DateTimeOffset.UnixEpoch));
        await context.SaveChangesAsync(cancellationToken);
        return succeeded;
    }

    private async Task<int> CountMembershipsAsync(TestUser owner)
    {
        await using var context = fixture.CreateDbContext(owner);
        return await context.Memberships.CountAsync(TestContext.Current.CancellationToken);
    }
}
