using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.SetUpTwoFactor;

/// <summary>
/// Replaces the authenticator key of the signed-in caller, while two-factor authentication is still disabled, and
/// issues the session again, since the change of key ends the other sessions of the user.
/// </summary>
public sealed class SetUpTwoFactorHandler : IRequestHandler<SetUpTwoFactorCommand, Result<AuthenticatorSetup>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly ITwoFactorAccounts _twoFactorAccounts;

    private readonly ISessionCookie _sessionCookie;

    public SetUpTwoFactorHandler(
        ICurrentUser currentUser,
        IUserAccounts accounts,
        ITwoFactorAccounts twoFactorAccounts,
        ISessionCookie sessionCookie)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _twoFactorAccounts = twoFactorAccounts;
        _sessionCookie = sessionCookie;
    }

    public async Task<Result<AuthenticatorSetup>> Handle(
        SetUpTwoFactorCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId || await _accounts.FindByIdAsync(userId) is not { } account)
        {
            return AccountErrors.SessionInvalid;
        }

        if (account.TwoFactorEnabled)
        {
            return AccountErrors.TwoFactorAlreadyEnabled;
        }

        var setup = await _twoFactorAccounts.ResetAuthenticatorKeyAsync(userId);
        await _sessionCookie.RefreshAsync();
        return setup;
    }
}
