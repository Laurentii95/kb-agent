using AwesomeAssertions;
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
    public async Task Returns_no_tenant_when_no_tenant_is_active()
    {
        await fixture.CreateTenantAsync();
        await using var context = fixture.CreateSchemaOwnerDbContext(new TestUser());

        var count = await context.Tenants.CountAsync(TestContext.Current.CancellationToken);

        count.Should().Be(0);
    }
}
