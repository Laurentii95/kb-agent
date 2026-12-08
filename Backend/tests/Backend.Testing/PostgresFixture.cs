using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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

    private const string CreateVectorExtensionSql = "CREATE EXTENSION IF NOT EXISTS vector";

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
        await ExecuteAsSuperuserAsync(CreateVectorExtensionSql, TemplateDatabase);
        await MigrateAsync(MigrationsConnectionString);
        await MigrateAsync(ConnectionStringFor(DatabaseRoles.Migrations, TemplateDatabase));
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Creates a context connected as the application role, acting as the given user.</summary>
    /// <param name="user">The caller; its tenant drives the query filters and Row-Level Security.</param>
    /// <param name="loggerFactory">The loggers the context writes its logs to; none when not given.</param>
    /// <returns>A new context, owned by the caller.</returns>
    public AppDbContext CreateDbContext(TestUser user, ILoggerFactory? loggerFactory = null) =>
        CreateContext(ApplicationConnectionString, user, loggerFactory);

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

    /// <summary>Adds a member to the tenant of an owner.</summary>
    /// <param name="owner">The owner of the tenant, acting in it.</param>
    /// <param name="role">The role of the new member.</param>
    /// <returns>The new member, acting in the tenant.</returns>
    public async Task<TestUser> CreateMemberAsync(TestUser owner, TenantRole role = TenantRole.Member)
    {
        var member = new TestUser { TenantId = owner.ActiveTenantId, TenantRole = role };
        await using var context = CreateContext(ApplicationConnectionString, owner);
        context.Memberships.Add(Membership.Create(owner.ActiveTenantId, member.Id, role, DateTimeOffset.UnixEpoch));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return member;
    }

    /// <summary>Adds an existing user to the tenant of an owner.</summary>
    /// <param name="owner">The owner of the tenant, acting in it.</param>
    /// <param name="userId">The user who joins the tenant.</param>
    /// <param name="role">The role of the user in the tenant.</param>
    /// <returns>A task completed once the user is a member of the tenant.</returns>
    public async Task AddMembershipAsync(TestUser owner, Guid userId, TenantRole role = TenantRole.Member)
    {
        await using var context = CreateContext(ApplicationConnectionString, owner);
        context.Memberships.Add(Membership.Create(owner.ActiveTenantId, userId, role, DateTimeOffset.UnixEpoch));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Gives a member of the tenant of an owner their own model access, as if an administrator had saved it.</summary>
    /// <param name="owner">The owner of the tenant, acting in it.</param>
    /// <param name="userId">The member.</param>
    /// <param name="change">Changes the access, created for every model and without a limit.</param>
    /// <returns>A task completed once the access is stored.</returns>
    public async Task SetMemberLlmAccessAsync(TestUser owner, Guid userId, Action<MemberLlmAccess> change)
    {
        await using var context = CreateContext(ApplicationConnectionString, owner);
        var membershipId = await context.Memberships
            .Where(membership => membership.UserId == userId)
            .Select(membership => membership.Id)
            .SingleAsync(TestContext.Current.CancellationToken);
        var access = MemberLlmAccess.Create(owner.ActiveTenantId, membershipId);
        change(access);
        context.MemberLlmAccesses.Add(access);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Changes the role of a user in every tenant they belong to, as if an owner had changed it.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="role">The new role.</param>
    /// <returns>A task completed once the role is changed.</returns>
    public async Task ChangeRoleAsync(Guid userId, TenantRole role)
    {
        await using var connection = new NpgsqlConnection(MigrationsConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("UPDATE memberships SET role = @role WHERE user_id = @userId", connection);
        command.Parameters.AddWithValue("role", (short)role);
        command.Parameters.AddWithValue("userId", userId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Removes a user from every tenant they belong to, as if an owner had removed them.</summary>
    /// <param name="userId">The user.</param>
    /// <returns>A task completed once the memberships are removed.</returns>
    public async Task RemoveMembershipsAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(MigrationsConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("DELETE FROM memberships WHERE user_id = @userId", connection);
        command.Parameters.AddWithValue("userId", userId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Moves the expiry of an invitation to the past, as if its validity had run out.</summary>
    /// <param name="invitationId">The invitation.</param>
    /// <returns>A task completed once the invitation is expired.</returns>
    public async Task ExpireInvitationAsync(Guid invitationId)
    {
        await using var connection = new NpgsqlConnection(MigrationsConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE tenant_invitations SET expires_at = now() - interval '1 second' WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", invitationId);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Creates a collection in the tenant of an owner, with the given grants and no other.</summary>
    /// <param name="owner">The owner of the tenant, acting in it.</param>
    /// <param name="grants">The users who receive a grant on the collection, with its level.</param>
    /// <param name="name">The name of the collection; a unique one when not given.</param>
    /// <param name="createdAt">When the collection was created; the Unix epoch when not given.</param>
    /// <returns>The new collection.</returns>
    public async Task<Collection> CreateCollectionAsync(
        TestUser owner,
        IReadOnlyList<(TestUser User, GrantLevel Level)>? grants = null,
        string? name = null,
        DateTimeOffset? createdAt = null)
    {
        var now = createdAt ?? DateTimeOffset.UnixEpoch;
        var collection = Collection.Create(owner.ActiveTenantId, name ?? $"Collection {Guid.CreateVersion7()}", null, owner.Id, now);
        await using var context = CreateContext(ApplicationConnectionString, owner);
        context.Collections.Add(collection);
        foreach (var (user, level) in grants ?? [])
        {
            context.CollectionGrants.Add(CollectionGrant.ForUser(collection, user.Id, level, now));
        }

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return collection;
    }

    /// <summary>Creates a document of a collection, without storing its file.</summary>
    /// <param name="owner">The owner of the tenant of the collection, acting in it.</param>
    /// <param name="collection">The collection of the document.</param>
    /// <param name="name">The name of the document; a unique PDF name when not given.</param>
    /// <param name="createdAt">When the document was uploaded; the Unix epoch when not given.</param>
    /// <returns>The new document, in <see cref="DocumentStatus.Pending"/> status.</returns>
    public async Task<Document> CreateDocumentAsync(
        TestUser owner, Collection collection, string? name = null, DateTimeOffset? createdAt = null)
    {
        var document = Document.Create(
            owner.ActiveTenantId, collection.Id, name ?? $"Document {Guid.CreateVersion7()}.pdf", DocumentFormat.Pdf, 1, owner.Id,
            createdAt ?? DateTimeOffset.UnixEpoch);
        await using var context = CreateContext(ApplicationConnectionString, owner);
        context.Documents.Add(document);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return document;
    }

    /// <summary>Changes the status of a document, as its ingestion does.</summary>
    /// <param name="document">The document.</param>
    /// <param name="status">The new status.</param>
    /// <param name="failureReason">Why the ingestion failed; none when not given.</param>
    public async Task SetDocumentStatusAsync(
        Document document, DocumentStatus status, DocumentFailureReason? failureReason = null)
    {
        await using var connection = new NpgsqlConnection(MigrationsConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE documents SET status = @status, failure_reason = @failureReason WHERE id = @id", connection);
        command.Parameters.AddWithValue("status", (short)status);
        command.Parameters.Add(new NpgsqlParameter<short?>("failureReason", (short?)failureReason));
        command.Parameters.AddWithValue("id", document.Id);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static AppDbContext CreateContext(string connectionString, TestUser user, ILoggerFactory? loggerFactory = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.ConfigureDataSource(dataSource => dataSource.UseVector()));
        if (loggerFactory is not null)
        {
            options.UseLoggerFactory(loggerFactory);
        }

        return new AppDbContext(options.Options, user);
    }

    private async Task MigrateAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options;
        await using (var context = new AppDbContext(options, new TestUser()))
        {
            await context.Database.MigrateAsync();
        }

        NpgsqlConnection.ClearAllPools();
    }

    private async Task ExecuteAsSuperuserAsync(string sql, string database = Database)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = database }.ConnectionString;
        await using var connection = new NpgsqlConnection(connectionString);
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
