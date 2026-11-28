using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Profile.DisableTwoFactor;

/// <summary>
/// Disables two-factor authentication of the signed-in caller once their current password is confirmed, records it in
/// the audit trail of every tenant of the user and issues the session again, since the change ends the other sessions
/// of the user.
/// </summary>
public sealed class DisableTwoFactorHandler : IRequestHandler<DisableTwoFactorCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly ProfilePassword _profilePassword;

    private readonly ITwoFactorAccounts _twoFactorAccounts;

    private readonly AccountAudit _accountAudit;

    private readonly ISessionCookie _sessionCookie;

    private readonly ILogger<DisableTwoFactorHandler> _logger;

    public DisableTwoFactorHandler(
        ICurrentUser currentUser,
        IUserAccounts accounts,
        ProfilePassword profilePassword,
        ITwoFactorAccounts twoFactorAccounts,
        AccountAudit accountAudit,
        ISessionCookie sessionCookie,
        ILogger<DisableTwoFactorHandler> logger)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _profilePassword = profilePassword;
        _twoFactorAccounts = twoFactorAccounts;
        _accountAudit = accountAudit;
        _sessionCookie = sessionCookie;
        _logger = logger;
    }

    public async Task<Result> Handle(DisableTwoFactorCommand request, CancellationToken cancellationToken)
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
            return confirmation;
        }

        await _twoFactorAccounts.DisableAsync(userId);
        await _sessionCookie.RefreshAsync();
        await _accountAudit.RecordInEveryTenantAsync(
            userId, AuditAction.TwoFactorDisabled, new TwoFactorDisabledMetadata(), cancellationToken);
        _logger.LogInformation("User {UserId} disabled two-factor authentication", userId);
        return Result.Success();
    }
}
