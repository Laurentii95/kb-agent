using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.DisableTwoFactor;

/// <summary>Disables two-factor authentication of the signed-in caller, confirmed with their current password.</summary>
/// <param name="Password">The current password of the user.</param>
public sealed record DisableTwoFactorCommand(string Password) : IRequest<Result>
{
    public override string ToString() => nameof(DisableTwoFactorCommand);
}
