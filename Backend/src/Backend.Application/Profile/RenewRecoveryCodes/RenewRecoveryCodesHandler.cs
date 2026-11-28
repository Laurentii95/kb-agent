using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Profile.RenewRecoveryCodes;

/// <summary>
/// Replaces the recovery codes of the signed-in caller once their current password is confirmed, and records it in the
/// audit trail of every tenant of the user; the codes used before stop working.
/// </summary>
public sealed class RenewRecoveryCodesHandler : IRequestHandler<RenewRecoveryCodesCommand, Result<IReadOnlyList<string>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly ProfilePassword _profilePassword;

    private readonly ITwoFactorAccounts _twoFactorAccounts;

    private readonly AccountAudit _accountAudit;

    private readonly ILogger<RenewRecoveryCodesHandler> _logger;

    public RenewRecoveryCodesHandler(
        ICurrentUser currentUser,
        IUserAccounts accounts,
        ProfilePassword profilePassword,
        ITwoFactorAccounts twoFactorAccounts,
        AccountAudit accountAudit,
        ILogger<RenewRecoveryCodesHandler> logger)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _profilePassword = profilePassword;
        _twoFactorAccounts = twoFactorAccounts;
        _accountAudit = accountAudit;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<string>>> Handle(
        RenewRecoveryCodesCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId || await _accounts.FindByIdAsync(userId) is not { } account)
        {
            return AccountErrors.SessionInvalid;
        }

        if (!account.TwoFactorEnabled)
        {
            return AccountErrors.TwoFactorNotEnabled;
        }

        var confirmation = await _profilePassword.ConfirmAsync(userId, request.Password, cancellationToken);
        if (!confirmation.IsSuccess)
        {
            return confirmation.Error;
        }

        var recoveryCodes = await _twoFactorAccounts.RenewRecoveryCodesAsync(userId);
        await _accountAudit.RecordInEveryTenantAsync(
            userId, AuditAction.RecoveryCodesRenewed, new RecoveryCodesRenewedMetadata(), cancellationToken);
        _logger.LogInformation("User {UserId} renewed the recovery codes", userId);
        return Result<IReadOnlyList<string>>.Success(recoveryCodes);
    }
}
