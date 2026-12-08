using Backend.Domain.Agent;
using Backend.Domain.Collections;
using Backend.Domain.Conversations;
using Backend.Domain.Documents;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Common.Abstractions;

/// <summary>The regular data of the application, filtered by the active tenant of the current user.</summary>
public interface IAppDbContext
{
    /// <summary>The active tenant; empty when no tenant is active.</summary>
    public DbSet<Tenant> Tenants { get; }

    /// <summary>The memberships of the active tenant.</summary>
    public DbSet<Membership> Memberships { get; }

    /// <summary>The invitations to join the active tenant, whatever their state.</summary>
    public DbSet<TenantInvitation> TenantInvitations { get; }

    /// <summary>The collections of the active tenant, whatever the grants of the current user.</summary>
    public DbSet<Collection> Collections { get; }

    /// <summary>The grants on the collections of the active tenant.</summary>
    public DbSet<CollectionGrant> CollectionGrants { get; }

    /// <summary>The documents of the active tenant, whatever the grants of the current user; never their content.</summary>
    public DbSet<Document> Documents { get; }

    /// <summary>The provider keys of the active tenant, encrypted.</summary>
    public DbSet<TenantLlmKey> TenantLlmKeys { get; }

    /// <summary>The estimated cost of the models the active tenant spent in each calendar month.</summary>
    public DbSet<TenantMonthlyUsage> TenantMonthlyUsages { get; }

    /// <summary>The models the members of the active tenant can use, and their usage limits; none for a member without restrictions.</summary>
    public DbSet<MemberLlmAccess> MemberLlmAccesses { get; }

    /// <summary>The estimated cost of the models each member of the active tenant spent in each calendar month.</summary>
    public DbSet<MemberMonthlyUsage> MemberMonthlyUsages { get; }

    /// <summary>The requests to the agent in the active tenant, with their steps and the documents they used.</summary>
    public DbSet<AgentRequest> AgentRequests { get; }

    /// <summary>The conversations of the active tenant, whatever their owner.</summary>
    public DbSet<Conversation> Conversations { get; }

    /// <summary>The messages of the conversations of the active tenant, whatever their owner.</summary>
    public DbSet<ConversationMessage> ConversationMessages { get; }

    /// <summary>Saves the pending changes in a single transaction.</summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>The number of rows written.</returns>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs an operation in one transaction, retried as a whole on transient database failures; every save of the
    /// operation is committed together, and only when the operation reports success.
    /// </summary>
    /// <param name="operation">The operation, run once per attempt.</param>
    /// <param name="commit">Tells from the outcome of the operation whether its changes are committed or rolled back.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <typeparam name="TResult">The outcome of the operation.</typeparam>
    /// <returns>The outcome of the last attempt.</returns>
    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, Func<TResult, bool> commit, CancellationToken cancellationToken);
}
