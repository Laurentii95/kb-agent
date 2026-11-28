using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Profile.EnableTwoFactor;

/// <summary>
/// Enables two-factor authentication of the signed-in caller, records it in the audit trail of every tenant of the user
/// and issues the session again, since the change ends the other sessions of the user.
/// </summary>
public sealed class EnableTwoFactorHandler : IRequestHandler<EnableTwoFactorCommand, Result<IReadOnlyList<string>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly ITwoFactorAccounts _twoFactorAccounts;

    private readonly AccountAudit _accountAudit;

    private readonly ISessionCookie _sessionCookie;

    private readonly ILogger<EnableTwoFactorHandler> _logger;

    public EnableTwoFactorHandler(
        ICurrentUser currentUser,
        IUserAccounts accounts,
        ITwoFactorAccounts twoFactorAccounts,
        AccountAudit accountAudit,
        ISessionCookie sessionCookie,
        ILogger<EnableTwoFactorHandler> logger)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _twoFactorAccounts = twoFactorAccounts;
        _accountAudit = accountAudit;
        _sessionCookie = sessionCookie;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<string>>> Handle(
        EnableTwoFactorCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId || await _accounts.FindByIdAsync(userId) is not { } account)
        {
            return AccountErrors.SessionInvalid;
        }

        if (account.TwoFactorEnabled)
        {
            return AccountErrors.TwoFactorAlreadyEnabled;
        }

        if (await _twoFactorAccounts.EnableAsync(userId, request.Code) is not { } recoveryCodes)
        {
            return AccountErrors.TwoFactorCodeInvalid;
        }

        await _sessionCookie.RefreshAsync();
        await _accountAudit.RecordInEveryTenantAsync(
            userId, AuditAction.TwoFactorEnabled, new TwoFactorEnabledMetadata(), cancellationToken);
        _logger.LogInformation("User {UserId} enabled two-factor authentication", userId);
        return Result<IReadOnlyList<string>>.Success(recoveryCodes);
    }
}
