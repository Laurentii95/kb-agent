using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Backend.Infrastructure.Tests.Persistence;

public sealed class RowLevelSecurityTests(PostgresFixture fixture)
{
    private const string InsufficientPrivilege = "42501";

    [Fact]
    public async Task Shows_only_the_active_tenant_when_queried_without_the_query_filter()
    {
        var owner = await fixture.CreateTenantAsync();
        await fixture.CreateTenantAsync();

        var tenantIds = await ReadGuidsAsync(owner, "SELECT id FROM tenants");

        tenantIds.Should().Equal(owner.ActiveTenantId);
    }

    [Fact]
    public async Task Shows_also_the_other_tenants_of_the_user_when_queried_without_the_query_filter()
    {
        var owner = await fixture.CreateTenantAsync();
        var other = await fixture.CreateTenantAsync();
        await fixture.AddMembershipAsync(other, owner.Id);
        await fixture.CreateTenantAsync();

        var tenantIds = await ReadGuidsAsync(owner, "SELECT id FROM tenants");

        tenantIds.Should().BeEquivalentTo([owner.ActiveTenantId, other.ActiveTenantId]);
    }

    [Fact]
    public async Task Shows_only_the_memberships_of_the_active_tenant_when_queried_without_the_query_filter()
    {
        var owner = await fixture.CreateTenantAsync();
        await fixture.CreateTenantAsync();

        var tenantIds = await ReadGuidsAsync(owner, "SELECT DISTINCT tenant_id FROM memberships");

        tenantIds.Should().Equal(owner.ActiveTenantId);
    }

    [Fact]
    public async Task Shows_no_rows_when_no_tenant_is_active()
    {
        await fixture.CreateTenantAsync();

        var tenantIds = await ReadGuidsAsync(new TestUser(), "SELECT id FROM tenants");

        tenantIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Shows_only_the_own_memberships_of_the_user_when_no_tenant_is_active()
    {
        var owner = await fixture.CreateTenantAsync();
        await fixture.CreateTenantAsync();
        owner.TenantId = null;

        var userIds = await ReadGuidsAsync(owner, "SELECT user_id FROM memberships");

        userIds.Should().Equal(owner.Id);
    }

    [Fact]
    public async Task Rejects_memberships_of_the_user_written_when_no_tenant_is_active()
    {
        var owner = await fixture.CreateTenantAsync();
        var other = await fixture.CreateTenantAsync();
        owner.TenantId = null;
        await using var context = fixture.CreateDbContext(owner);
        context.Memberships.Add(Membership.Create(other.ActiveTenantId, owner.Id, TenantRole.Member, DateTimeOffset.UnixEpoch));

        var save = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        (await save.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>().Which.SqlState.Should().Be(InsufficientPrivilege);
    }

    [Fact]
    public async Task Rejects_rows_written_for_another_tenant()
    {
        var owner = await fixture.CreateTenantAsync();
        var other = await fixture.CreateTenantAsync();
        await using var context = fixture.CreateDbContext(owner);
        context.Memberships.Add(Membership.Create(other.ActiveTenantId, owner.Id, TenantRole.Member, DateTimeOffset.UnixEpoch));

        var save = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        (await save.Should().ThrowAsync<DbUpdateException>())
            .WithInnerException<PostgresException>().Which.SqlState.Should().Be(InsufficientPrivilege);
    }

    [Fact]
    public async Task Enables_row_level_security_on_every_table_with_a_tenant_column()
    {
        var unprotected = await ReadAsync(
            """
            SELECT c.relname FROM pg_class c
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'public' AND c.relkind = 'r'
              AND (c.relname = 'tenants' OR EXISTS (
                SELECT 1 FROM pg_attribute a WHERE a.attrelid = c.oid AND a.attname = 'tenant_id' AND NOT a.attisdropped))
              AND (NOT c.relrowsecurity OR NOT EXISTS (SELECT 1 FROM pg_policy p WHERE p.polrelid = c.oid))
            """,
            reader => reader.GetString(0));

        unprotected.Should().BeEmpty();
    }

    [Fact]
    public async Task Connects_the_application_with_a_role_that_owns_nothing_and_cannot_bypass_row_level_security()
    {
        var privileged = await ReadAsync(
            $"""
            SELECT rolname FROM pg_roles WHERE rolname = '{DatabaseRoles.Application}' AND (rolsuper OR rolbypassrls)
            UNION ALL
            SELECT tablename FROM pg_tables WHERE tableowner = '{DatabaseRoles.Application}'
            """,
            reader => reader.GetString(0));

        privileged.Should().BeEmpty();
    }

    [Fact]
    public async Task Rejects_schema_changes_by_the_application_role()
    {
        var createTable = () => ReadAsync("CREATE TABLE forbidden (id uuid)", reader => reader.GetGuid(0));

        (await createTable.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(InsufficientPrivilege);
    }

    private async Task<List<Guid>> ReadGuidsAsync(TestUser user, string sql)
    {
        await using var context = fixture.CreateDbContext(user);
        await context.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var values = new List<Guid>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(reader.GetGuid(0));
        }

        return values;
    }

    private async Task<List<T>> ReadAsync<T>(string sql, Func<NpgsqlDataReader, T> read)
    {
        await using var connection = new NpgsqlConnection(fixture.ApplicationConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var values = new List<T>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(read(reader));
        }

        return values;
    }
}
