using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Profile;

/// <summary>The current password that confirms the security changes of a profile.</summary>
public sealed class ProfilePassword
{
    private readonly IUserAccounts _accounts;

    private readonly AccountAudit _accountAudit;

    private readonly ILogger<ProfilePassword> _logger;

    public ProfilePassword(IUserAccounts accounts, AccountAudit accountAudit, ILogger<ProfilePassword> logger)
    {
        _accounts = accounts;
        _accountAudit = accountAudit;
        _logger = logger;
    }

    /// <summary>
    /// Confirms a change of the account with the current password of the user; the wrong password that locks the account
    /// out is recorded in the audit trail of every tenant of the user.
    /// </summary>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="password">The password entered by the user.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Success when the password is right; the error of a wrong password otherwise.</returns>
    public async Task<Result> ConfirmAsync(Guid userId, string password, CancellationToken cancellationToken)
    {
        var check = await _accounts.ConfirmPasswordAsync(userId, password);
        switch (check.Outcome)
        {
            case PasswordCheckOutcome.Succeeded:
                return Result.Success();
            case PasswordCheckOutcome.LockedOut:
                _logger.LogWarning("User {UserId} locked out after too many wrong passwords in the profile", userId);
                await _accountAudit.RecordInEveryTenantAsync(
                    userId, AuditAction.AccountLockedOut, new AccountLockedOutMetadata(), cancellationToken);
                return AccountErrors.PasswordIncorrect;
            default:
                return AccountErrors.PasswordIncorrect;
        }
    }
}
