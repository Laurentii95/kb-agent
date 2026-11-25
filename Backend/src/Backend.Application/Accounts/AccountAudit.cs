using Backend.Application.Common.Abstractions;
using Backend.Domain.Audit;

namespace Backend.Application.Accounts;

/// <summary>Records the security events of an account, which belongs to no tenant, in every tenant of the user.</summary>
public sealed class AccountAudit
{
    private readonly IAccountContext _accountContext;

    private readonly IAuditLog _auditLog;

    private readonly IAppDbContext _dbContext;

    public AccountAudit(IAccountContext accountContext, IAuditLog auditLog, IAppDbContext dbContext)
    {
        _accountContext = accountContext;
        _auditLog = auditLog;
        _dbContext = dbContext;
    }

    /// <summary>
    /// Records an action of a user, as that user, in every tenant they belong to; each tenant is saved on its own,
    /// together with the changes pending before.
    /// </summary>
    /// <param name="userId">The user, both actor and entity of the action.</param>
    /// <param name="action">What happened to the account.</param>
    /// <param name="metadata">The details of the action.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <typeparam name="TMetadata">The metadata record of the action.</typeparam>
    /// <returns>A task completed once every tenant has the event.</returns>
    public async Task RecordInEveryTenantAsync<TMetadata>(
        Guid userId, AuditAction action, TMetadata metadata, CancellationToken cancellationToken)
        where TMetadata : IAuditMetadata
    {
        var memberships = await _accountContext.ListMembershipsAsync(userId, cancellationToken);
        foreach (var membership in memberships)
        {
            await _accountContext.ActAsAsync(userId, membership.TenantId, membership.Role, cancellationToken);
            _auditLog.Record(action, userId, metadata);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
