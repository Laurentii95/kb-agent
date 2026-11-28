using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Accounts;

/// <summary>The last steps of every sign-in: the session in the oldest tenant of the user, and the audit of a lockout.</summary>
public sealed class AccountSignIn
{
    private readonly IAccountContext _accountContext;

    private readonly ISessionCookie _sessionCookie;

    private readonly AccountAudit _accountAudit;

    private readonly ILogger<AccountSignIn> _logger;

    public AccountSignIn(
        IAccountContext accountContext,
        ISessionCookie sessionCookie,
        AccountAudit accountAudit,
        ILogger<AccountSignIn> logger)
    {
        _accountContext = accountContext;
        _sessionCookie = sessionCookie;
        _accountAudit = accountAudit;
        _logger = logger;
    }

    /// <summary>Signs a user in, in their oldest tenant, once every factor is verified.</summary>
    /// <param name="account">The account, with verified credentials.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success with the authentication cookie; a failure when the user belongs to no tenant.</returns>
    public async Task<Result> SignInAsync(UserAccount account, CancellationToken cancellationToken)
    {
        var memberships = await _accountContext.ListMembershipsAsync(account.Id, cancellationToken);
        if (memberships.FirstOrDefault() is not { } active)
        {
            return AccountErrors.SessionInvalid;
        }

        await _sessionCookie.SignInAsync(account.Id, active.TenantId, active.Role);
        _logger.LogInformation("User {UserId} signed in to tenant {TenantId}", account.Id, active.TenantId);
        return Result.Success();
    }

    /// <summary>Records in the audit trail of every tenant of the user that a failed attempt locked the account out.</summary>
    /// <param name="account">The account locked out.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task completed once every tenant has the event.</returns>
    public async Task RecordLockoutAsync(UserAccount account, CancellationToken cancellationToken)
    {
        _logger.LogWarning("User {UserId} locked out after too many failed sign-in attempts", account.Id);
        await _accountAudit.RecordInEveryTenantAsync(
            account.Id, AuditAction.AccountLockedOut, new AccountLockedOutMetadata(), cancellationToken);
    }
}
