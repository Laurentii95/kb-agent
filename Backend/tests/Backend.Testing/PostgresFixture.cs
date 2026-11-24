using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Backend.Testing;

/// <summary>A migrated Postgres database with the application roles, shared by every test of a run.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private const string Image =
        "pgvector/pgvector:0.8.7-pg18-trixie@sha256:ab49524d18df7200b74ac9a475e1db6297fc1eb57da4c214c63d10ecc4b754fa";

    private const string Database = "kbagent";

    private const string TemplateDatabase = "kbagent_template";

    private const string RolesScript = "Postgres/roles.sql";

    private const string InitScriptsDirectory = "/docker-entrypoint-initdb.d/";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image)
        .WithDatabase(Database)
        .WithResourceMapping(new FileInfo(Path.Combine(AppContext.BaseDirectory, RolesScript)), InitScriptsDirectory)
        .Build();

    /// <summary>The connection string of the application role, which Row-Level Security applies to.</summary>
    public string ApplicationConnectionString => ConnectionStringFor(DatabaseRoles.Application);

    /// <summary>The connection string of the migrations role, which owns the schema.</summary>
    public string MigrationsConnectionString => ConnectionStringFor(DatabaseRoles.Migrations);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await ExecuteAsSuperuserAsync($"CREATE DATABASE {TemplateDatabase} OWNER {DatabaseRoles.Migrations}");
        await MigrateAsync(MigrationsConnectionString);
        await MigrateAsync(ConnectionStringFor(DatabaseRoles.Migrations, TemplateDatabase));
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Creates a context connected as the application role, acting as the given user.</summary>
    /// <param name="user">The caller; its tenant drives the query filters and Row-Level Security.</param>
    /// <returns>A new context, owned by the caller.</returns>
    public AppDbContext CreateDbContext(TestUser user) => CreateContext(ApplicationConnectionString, user);

    /// <summary>Creates a context connected as the schema owner, which Row-Level Security does not apply to.</summary>
    /// <param name="user">The caller; its tenant drives the query filters only.</param>
    /// <returns>A new context, owned by the caller.</returns>
    public AppDbContext CreateSchemaOwnerDbContext(TestUser user) => CreateContext(MigrationsConnectionString, user);

    /// <summary>Creates a context connected to the given database, acting as the given user.</summary>
    /// <param name="connectionString">The connection string returned by <see cref="CreateDatabaseAsync"/>.</param>
    /// <param name="user">The caller; its tenant drives the query filters and Row-Level Security.</param>
    /// <returns>A new context, owned by the caller.</returns>
    public AppDbContext CreateDbContext(string connectionString, TestUser user) => CreateContext(connectionString, user);

    /// <summary>Creates an empty migrated database, for tests that cannot share data with other tests.</summary>
    /// <returns>The connection string of the application role to the new database.</returns>
    public async Task<string> CreateDatabaseAsync()
    {
        var database = $"test_{Guid.CreateVersion7():N}";
        await ExecuteAsSuperuserAsync($"CREATE DATABASE {database} TEMPLATE {TemplateDatabase} OWNER {DatabaseRoles.Migrations}");
        return ConnectionStringFor(DatabaseRoles.Application, database);
    }

    /// <summary>Creates a new tenant with its owner.</summary>
    /// <returns>The owner of the new tenant, acting in it.</returns>
    public async Task<TestUser> CreateTenantAsync()
    {
        var tenant = Tenant.Create($"Tenant {Guid.CreateVersion7()}", DateTimeOffset.UnixEpoch);
        var owner = new TestUser { TenantId = tenant.Id, TenantRole = TenantRole.Owner };
        await using var context = CreateContext(ApplicationConnectionString, owner);
        context.Tenants.Add(tenant);
        context.Memberships.Add(Membership.Create(tenant.Id, owner.Id, TenantRole.Owner, DateTimeOffset.UnixEpoch));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return owner;
    }

    private static AppDbContext CreateContext(string connectionString, TestUser user) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options, user);

    private async Task MigrateAsync(string connectionString)
    {
        await using (var context = CreateContext(connectionString, new TestUser()))
        {
            await context.Database.MigrateAsync();
        }

        NpgsqlConnection.ClearAllPools();
    }

    private async Task ExecuteAsSuperuserAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private string ConnectionStringFor(string role, string database = Database) =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Username = role,
            Password = role,
            Database = database,
        }.ConnectionString;
}
