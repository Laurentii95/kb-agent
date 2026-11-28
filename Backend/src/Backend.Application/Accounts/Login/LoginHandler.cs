using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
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

    private readonly ISessionCookie _sessionCookie;

    private readonly AccountSignIn _accountSignIn;

    private readonly ILogger<LoginHandler> _logger;

    public LoginHandler(
        IUserAccounts accounts, ISessionCookie sessionCookie, AccountSignIn accountSignIn, ILogger<LoginHandler> logger)
    {
        _accounts = accounts;
        _sessionCookie = sessionCookie;
        _accountSignIn = accountSignIn;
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
                await _accountSignIn.RecordLockoutAsync(account, cancellationToken);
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
        var signIn = await _accountSignIn.SignInAsync(account, cancellationToken);
        return signIn.IsSuccess ? new LoginDto(TwoFactorRequired: false) : signIn.Error;
    }
}
