using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Invitations.AcceptInvitation;

/// <summary>
/// Accepts the invitation of a link: the invited address joins the tenant, with a new account when it has none.
/// </summary>
/// <param name="TenantId">The tenant, from the invitation link.</param>
/// <param name="InvitationId">The invitation, from the invitation link.</param>
/// <param name="Token">The token, from the invitation link.</param>
/// <param name="Password">The password of the new account; required only when the address has no account, ignored otherwise.</param>
/// <param name="Language">The language of the new account; ignored when the address has an account.</param>
public sealed record AcceptInvitationCommand(Guid TenantId, Guid InvitationId, string Token, string? Password, Language Language)
    : IRequest<Result>, ITransactionalCommand
{
    public override string ToString() => nameof(AcceptInvitationCommand);
}
