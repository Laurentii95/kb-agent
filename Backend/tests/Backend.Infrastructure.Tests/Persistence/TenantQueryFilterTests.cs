using AwesomeAssertions;
using Backend.Domain.Collections;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Infrastructure.Tests.Persistence;

public sealed class TenantQueryFilterTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Returns_only_the_active_tenant_when_row_level_security_does_not_apply()
    {
        var owner = await fixture.CreateTenantAsync();
        await fixture.CreateTenantAsync();
        await using var context = fixture.CreateSchemaOwnerDbContext(owner);

        var tenantIds = await context.Tenants.Select(tenant => tenant.Id).ToListAsync(TestContext.Current.CancellationToken);

        tenantIds.Should().Equal(owner.ActiveTenantId);
    }

    [Fact]
    public async Task Returns_only_the_memberships_of_the_active_tenant_when_row_level_security_does_not_apply()
    {
        var owner = await fixture.CreateTenantAsync();
        await fixture.CreateTenantAsync();
        await using var context = fixture.CreateSchemaOwnerDbContext(owner);

        var userIds = await context.Memberships.Select(membership => membership.UserId)
            .ToListAsync(TestContext.Current.CancellationToken);

        userIds.Should().Equal(owner.Id);
    }

    [Fact]
    public async Task Returns_only_the_collections_and_grants_of_the_active_tenant_when_row_level_security_does_not_apply()
    {
        var owner = await fixture.CreateTenantAsync();
        var other = await fixture.CreateTenantAsync();
        var collection = await fixture.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await fixture.CreateCollectionAsync(other, [(owner, GrantLevel.Manager)]);
        await using var context = fixture.CreateSchemaOwnerDbContext(owner);

        var collectionIds = await context.Collections.Select(candidate => candidate.Id).ToListAsync(TestContext.Current.CancellationToken);
        var grantedIds = await context.CollectionGrants.Select(grant => grant.CollectionId).ToListAsync(TestContext.Current.CancellationToken);

        (collectionIds, grantedIds).Should().BeEquivalentTo((new[] { collection.Id }, new[] { collection.Id }));
    }

    [Fact]
    public async Task Returns_no_tenant_when_no_tenant_is_active()
    {
        await fixture.CreateTenantAsync();
        await using var context = fixture.CreateSchemaOwnerDbContext(new TestUser());

        var count = await context.Tenants.CountAsync(TestContext.Current.CancellationToken);

        count.Should().Be(0);
    }
}
