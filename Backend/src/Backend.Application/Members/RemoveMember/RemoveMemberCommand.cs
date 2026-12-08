using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Members.RemoveMember;

/// <summary>Removes a member from the active tenant, with their grants on its collections.</summary>
/// <param name="MembershipId">The membership.</param>
public sealed record RemoveMemberCommand(Guid MembershipId) : IRequest<Result>;
