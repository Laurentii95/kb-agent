using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Accounts.LoginWithRecoveryCode;

/// <summary>
/// Uses up a recovery code of the user of the pending two-factor step and signs them in, in their oldest tenant if any;
/// the attempt that locks the account out is recorded in the audit trail of every tenant of the user.
/// </summary>
public sealed class LoginWithRecoveryCodeHandler : IRequestHandler<LoginWithRecoveryCodeCommand, Result>
{
    private readonly ISessionCookie _sessionCookie;

    private readonly IUserAccounts _accounts;

    private readonly AccountSignIn _accountSignIn;

    private readonly ILogger<LoginWithRecoveryCodeHandler> _logger;

    public LoginWithRecoveryCodeHandler(
        ISessionCookie sessionCookie,
        IUserAccounts accounts,
        AccountSignIn accountSignIn,
        ILogger<LoginWithRecoveryCodeHandler> logger)
    {
        _sessionCookie = sessionCookie;
        _accounts = accounts;
        _accountSignIn = accountSignIn;
        _logger = logger;
    }

    public async Task<Result> Handle(LoginWithRecoveryCodeCommand request, CancellationToken cancellationToken)
    {
        if (await _sessionCookie.FindTwoFactorUserAsync() is not { } userId)
        {
            return AccountErrors.TwoFactorStepExpired;
        }

        var check = await _accounts.CheckRecoveryCodeAsync(userId, request.RecoveryCode);
        switch (check)
        {
            case { Outcome: SecondFactorCheckOutcome.Succeeded, Account: { } account }:
                _logger.LogInformation("User {UserId} used a recovery code to sign in", account.Id);
                await _accountSignIn.SignInAsync(account, cancellationToken);
                return Result.Success();
            case { Outcome: SecondFactorCheckOutcome.LockedOut, Account: { } account }:
                await _accountSignIn.RecordLockoutAsync(account, cancellationToken);
                return AccountErrors.RecoveryCodeInvalid;
            default:
                return AccountErrors.RecoveryCodeInvalid;
        }
    }
}
