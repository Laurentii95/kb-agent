using Backend.Application.Common.Abstractions;
using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Conversations;
using Backend.Domain.Documents;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Identity;
using Backend.Infrastructure.Queue;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Persistence;

/// <summary>
/// The EF Core context of the application database: the global user accounts, and every tenant-owned entity filtered
/// by the active tenant.
/// </summary>
public sealed class AppDbContext : IdentityUserContext<User, Guid>, IAppDbContext, IDataProtectionKeyContext
{
    private readonly ICurrentUser _currentUser;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<TenantInvitation> TenantInvitations => Set<TenantInvitation>();

    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<CollectionGrant> CollectionGrants => Set<CollectionGrant>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<TenantLlmKey> TenantLlmKeys => Set<TenantLlmKey>();

    public DbSet<TenantMonthlyUsage> TenantMonthlyUsages => Set<TenantMonthlyUsage>();

    public DbSet<MemberLlmAccess> MemberLlmAccesses => Set<MemberLlmAccess>();

    public DbSet<MemberMonthlyUsage> MemberMonthlyUsages => Set<MemberMonthlyUsage>();

    public DbSet<AgentRequest> AgentRequests => Set<AgentRequest>();

    /// <summary>The encrypted state of the paused requests to the agent; reached only through the checkpoint store.</summary>
    public DbSet<AgentRequestCheckpoint> AgentRequestCheckpoints => Set<AgentRequestCheckpoint>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<QueuedJob> Jobs => Set<QueuedJob>();

    private Guid? ActiveTenantId => _currentUser.TenantId;

    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, Func<TResult, bool> commit, CancellationToken cancellationToken) =>
        Database.CreateExecutionStrategy().ExecuteAsync(
            (Operation: operation, Commit: commit), RunInTransactionAsync, verifySucceeded: null, cancellationToken);

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSnakeCaseNamingConvention().AddInterceptors(new TenantSessionInterceptor(_currentUser));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Tenant>().HasQueryFilter(tenant => tenant.Id == ActiveTenantId);
        modelBuilder.Entity<Membership>().HasQueryFilter(membership => membership.TenantId == ActiveTenantId);
        modelBuilder.Entity<TenantInvitation>().HasQueryFilter(invitation => invitation.TenantId == ActiveTenantId);
        modelBuilder.Entity<Collection>().HasQueryFilter(collection => collection.TenantId == ActiveTenantId);
        modelBuilder.Entity<CollectionGrant>().HasQueryFilter(grant => grant.TenantId == ActiveTenantId);
        modelBuilder.Entity<Document>().HasQueryFilter(document => document.TenantId == ActiveTenantId);
        modelBuilder.Entity<TenantLlmKey>().HasQueryFilter(key => key.TenantId == ActiveTenantId);
        modelBuilder.Entity<TenantMonthlyUsage>().HasQueryFilter(usage => usage.TenantId == ActiveTenantId);
        modelBuilder.Entity<MemberLlmAccess>().HasQueryFilter(access => access.TenantId == ActiveTenantId);
        modelBuilder.Entity<MemberMonthlyUsage>().HasQueryFilter(usage => usage.TenantId == ActiveTenantId);
        modelBuilder.Entity<AuditEvent>().HasQueryFilter(auditEvent => auditEvent.TenantId == ActiveTenantId);
        modelBuilder.Entity<AgentRequest>().HasQueryFilter(request => request.TenantId == ActiveTenantId);
        modelBuilder.Entity<AgentRequestStep>().HasQueryFilter(step => step.TenantId == ActiveTenantId);
        modelBuilder.Entity<AgentRequestDocument>().HasQueryFilter(document => document.TenantId == ActiveTenantId);
        modelBuilder.Entity<AgentRequestCheckpoint>().HasQueryFilter(checkpoint => checkpoint.TenantId == ActiveTenantId);
        modelBuilder.Entity<Conversation>().HasQueryFilter(conversation => conversation.TenantId == ActiveTenantId);
        modelBuilder.Entity<ConversationMessage>().HasQueryFilter(message => message.TenantId == ActiveTenantId);
    }

    private async Task<TResult> RunInTransactionAsync<TResult>(
        DbContext context,
        (Func<CancellationToken, Task<TResult>> Operation, Func<TResult, bool> Commit) attempt,
        CancellationToken cancellationToken)
    {
        ChangeTracker.Clear();
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        var result = await attempt.Operation(cancellationToken);
        if (attempt.Commit(result))
        {
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await transaction.RollbackAsync(cancellationToken);
        }

        return result;
    }
}
