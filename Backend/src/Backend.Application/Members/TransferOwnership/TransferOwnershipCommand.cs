using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Members.TransferOwnership;

/// <summary>
/// Transfers the ownership of the active tenant from the caller, its owner, to another member, confirmed with the
/// current password of the caller.
/// </summary>
/// <param name="MembershipId">The membership of the new owner.</param>
/// <param name="Password">The current password of the caller.</param>
public sealed record TransferOwnershipCommand(Guid MembershipId, string Password) : IRequest<Result>
{
    public override string ToString() => nameof(TransferOwnershipCommand);
}
