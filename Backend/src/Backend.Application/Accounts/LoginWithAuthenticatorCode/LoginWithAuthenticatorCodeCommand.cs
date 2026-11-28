using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.LoginWithAuthenticatorCode;

/// <summary>Completes the two-factor step of a sign-in with the code of the authenticator app.</summary>
/// <param name="Code">The code shown by the authenticator app.</param>
public sealed record LoginWithAuthenticatorCodeCommand(string Code) : IRequest<Result>
{
    public override string ToString() => nameof(LoginWithAuthenticatorCodeCommand);
}
