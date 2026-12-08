using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.LoginWithAuthenticatorCode;

/// <summary>
/// Checks the authenticator code of the user of the pending two-factor step and signs them in, in their oldest tenant if
/// any; the attempt that locks the account out is recorded in the audit trail of every tenant of the user.
/// </summary>
public sealed class LoginWithAuthenticatorCodeHandler : IRequestHandler<LoginWithAuthenticatorCodeCommand, Result>
{
    private readonly ISessionCookie _sessionCookie;

    private readonly IUserAccounts _accounts;

    private readonly AccountSignIn _accountSignIn;

    public LoginWithAuthenticatorCodeHandler(
        ISessionCookie sessionCookie, IUserAccounts accounts, AccountSignIn accountSignIn)
    {
        _sessionCookie = sessionCookie;
        _accounts = accounts;
        _accountSignIn = accountSignIn;
    }

    public async Task<Result> Handle(LoginWithAuthenticatorCodeCommand request, CancellationToken cancellationToken)
    {
        if (await _sessionCookie.FindTwoFactorUserAsync() is not { } userId)
        {
            return AccountErrors.TwoFactorStepExpired;
        }

        var check = await _accounts.CheckAuthenticatorCodeAsync(userId, request.Code);
        switch (check)
        {
            case { Outcome: SecondFactorCheckOutcome.Succeeded, Account: { } account }:
                await _accountSignIn.SignInAsync(account, cancellationToken);
                return Result.Success();
            case { Outcome: SecondFactorCheckOutcome.LockedOut, Account: { } account }:
                await _accountSignIn.RecordLockoutAsync(account, cancellationToken);
                return AccountErrors.TwoFactorCodeInvalid;
            default:
                return AccountErrors.TwoFactorCodeInvalid;
        }
    }
}
