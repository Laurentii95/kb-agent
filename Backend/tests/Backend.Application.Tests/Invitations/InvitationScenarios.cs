using Backend.Application.Invitations;
using Backend.Application.Invitations.CreateInvitation;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Tenants;
using Backend.Testing;
using MediatR;

namespace Backend.Application.Tests.Invitations;

/// <summary>Sends the invitation use cases as a test user, and reads the invitation links of the queued emails.</summary>
public sealed class InvitationScenarios
{
    private readonly ApplicationHost _host;

    private readonly DatabaseRecords _records;

    public InvitationScenarios(ApplicationHost host, DatabaseRecords records)
    {
        _host = host;
        _records = records;
    }

    /// <summary>Sends a command or query as the given user.</summary>
    /// <param name="user">The caller, signed in to its active tenant with its role there.</param>
    /// <param name="request">The command or query.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> SendAsAsync<TResponse>(TestUser user, IRequest<TResponse> request)
    {
        var caller = AccountScenarios.SignedIn(user.Id, user.ActiveTenantId, user.TenantRole ?? TenantRole.Member);
        return (await _host.SendInRequestAsync(request, caller)).Response;
    }

    /// <summary>Invites an address to the tenant of a user, who must be allowed to.</summary>
    /// <param name="inviter">The owner or administrator who invites.</param>
    /// <param name="email">The invited address; a new unique one when not given.</param>
    /// <param name="role">The role of the invited user.</param>
    /// <returns>The invitation and the link of its email.</returns>
    public async Task<(InvitationDto Invitation, InvitationLink Link)> InviteAsync(
        TestUser inviter, string? email = null, TenantRole role = TenantRole.Member)
    {
        var address = email ?? AccountScenarios.UniqueEmail();
        var result = await SendAsAsync(inviter, new CreateInvitationCommand(address, role));
        var invitation = result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error.Code);
        var emails = await _records.QueuedEmailsToAsync(invitation.Email);
        return (invitation, ReadLink(emails[^1].Link));
    }

    /// <summary>Reads the values of an invitation link, carried in its fragment.</summary>
    /// <param name="link">The link of an invitation email.</param>
    /// <returns>The tenant, the invitation and the token of the link.</returns>
    public static InvitationLink ReadLink(Uri link)
    {
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        return new InvitationLink(Guid.Parse(values["tenantId"]), Guid.Parse(values["invitationId"]), values["token"]);
    }
}
