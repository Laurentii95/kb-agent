using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Accounts.Login;

/// <summary>
/// Checks the credentials and signs the user in, in their oldest tenant, or starts the two-factor step when the user
/// enabled it; the attempt that locks an account out is recorded in the audit trail of every tenant of the user.
/// </summary>
public sealed class LoginHandler : IRequestHandler<LoginCommand, Result<LoginDto>>
{
    private readonly IUserAccounts _accounts;

    private readonly IAccountContext _accountContext;

    private readonly ISessionCookie _sessionCookie;

    private readonly AccountAudit _accountAudit;

    private readonly ILogger<LoginHandler> _logger;

    public LoginHandler(
        IUserAccounts accounts,
        IAccountContext accountContext,
        ISessionCookie sessionCookie,
        AccountAudit accountAudit,
        ILogger<LoginHandler> logger)
    {
        _accounts = accounts;
        _accountContext = accountContext;
        _sessionCookie = sessionCookie;
        _accountAudit = accountAudit;
        _logger = logger;
    }

    public async Task<Result<LoginDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var check = await _accounts.CheckPasswordAsync(request.Email, request.Password);
        switch (check)
        {
            case { Outcome: PasswordCheckOutcome.Succeeded, Account: { TwoFactorEnabled: true } account }:
                return await BeginTwoFactorAsync(account);
            case { Outcome: PasswordCheckOutcome.Succeeded, Account: { } account }:
                return await SignInAsync(account, cancellationToken);
            case { Outcome: PasswordCheckOutcome.LockedOut, Account: { } account }:
                await RecordLockoutAsync(account, cancellationToken);
                return AccountErrors.InvalidCredentials;
            case { Outcome: PasswordCheckOutcome.EmailNotConfirmed }:
                return AccountErrors.EmailNotConfirmed;
            default:
                return AccountErrors.InvalidCredentials;
        }
    }

    private async Task<Result<LoginDto>> BeginTwoFactorAsync(UserAccount account)
    {
        await _sessionCookie.BeginTwoFactorAsync(account.Id);
        _logger.LogInformation("User {UserId} passed the password check and must verify the second factor", account.Id);
        return new LoginDto(TwoFactorRequired: true);
    }

    private async Task<Result<LoginDto>> SignInAsync(UserAccount account, CancellationToken cancellationToken)
    {
        var memberships = await _accountContext.ListMembershipsAsync(account.Id, cancellationToken);
        if (memberships.FirstOrDefault() is not { } active)
        {
            return AccountErrors.SessionInvalid;
        }

        await _sessionCookie.SignInAsync(account.Id, active.TenantId, active.Role);
        _logger.LogInformation("User {UserId} signed in to tenant {TenantId}", account.Id, active.TenantId);
        return new LoginDto(TwoFactorRequired: false);
    }

    private async Task RecordLockoutAsync(UserAccount account, CancellationToken cancellationToken)
    {
        _logger.LogWarning("User {UserId} locked out after too many failed sign-in attempts", account.Id);
        await _accountAudit.RecordInEveryTenantAsync(
            account.Id, AuditAction.AccountLockedOut, new AccountLockedOutMetadata(), cancellationToken);
    }
}
