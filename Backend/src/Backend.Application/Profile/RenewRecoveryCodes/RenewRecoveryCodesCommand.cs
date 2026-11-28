using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Profile.RenewRecoveryCodes;

/// <summary>Replaces the recovery codes of the signed-in caller with a new set, confirmed with their current password.</summary>
/// <param name="Password">The current password of the user.</param>
public sealed record RenewRecoveryCodesCommand(string Password) : IRequest<Result<IReadOnlyList<string>>>
{
    public override string ToString() => nameof(RenewRecoveryCodesCommand);
}
