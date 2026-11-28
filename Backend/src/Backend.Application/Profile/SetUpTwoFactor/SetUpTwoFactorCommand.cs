using Backend.Application.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.SetUpTwoFactor;

/// <summary>
/// Gives the signed-in caller a new authenticator key, to add to an authenticator app before enabling two-factor
/// authentication.
/// </summary>
public sealed record SetUpTwoFactorCommand : IRequest<Result<AuthenticatorSetup>>;
