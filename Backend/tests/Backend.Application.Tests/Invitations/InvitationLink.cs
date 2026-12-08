namespace Backend.Application.Tests.Invitations;

/// <summary>The values of an invitation link.</summary>
/// <param name="TenantId">The tenant of the invitation.</param>
/// <param name="InvitationId">The invitation.</param>
/// <param name="Token">The secret token of the invitation.</param>
public sealed record InvitationLink(Guid TenantId, Guid InvitationId, string Token);
