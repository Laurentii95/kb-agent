using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.GetMemberLlmAccess;

/// <summary>Reads the models a member of the active tenant can use and their monthly usage limit.</summary>
/// <param name="MembershipId">The membership.</param>
public sealed record GetMemberLlmAccessQuery(Guid MembershipId) : IRequest<Result<MemberLlmAccessDto>>;
