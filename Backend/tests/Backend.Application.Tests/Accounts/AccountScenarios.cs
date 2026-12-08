using System.Security.Claims;
using Backend.Application.Accounts;
using Backend.Application.Accounts.SignUp;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Identity;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Application.Tests.Accounts;

/// <summary>Accounts in the states the account tests start from.</summary>
public sealed class AccountScenarios
{
    /// <summary>The password of every account created here.</summary>
    public const string Password = "Correct-horse-42";

    private const string AuthenticationType = "Test";

    private readonly ApplicationHost _host;

    public AccountScenarios(ApplicationHost host)
    {
        _host = host;
    }

    /// <summary>Returns an email address no other test uses.</summary>
    /// <returns>The address.</returns>
    public static string UniqueEmail() => $"{Guid.CreateVersion7():N}@kb-agent.test";

    /// <summary>Reads the values of an account link, carried in its fragment.</summary>
    /// <param name="link">The link of an account email.</param>
    /// <returns>The account and the token of the link.</returns>
    public static (Guid UserId, string Token) ReadLink(Uri link)
    {
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        return (Guid.Parse(values["userId"]), values["token"]);
    }

    /// <summary>Builds the authenticated caller of a session, as the authentication cookie carries it.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="tenantId">The active tenant.</param>
    /// <param name="tenantRole">The role of the user in the active tenant.</param>
    /// <returns>The caller.</returns>
    public static ClaimsPrincipal SignedIn(Guid userId, Guid tenantId, TenantRole tenantRole) =>
        new(new ClaimsIdentity(
        [
            new Claim(CurrentUserClaimTypes.UserId, userId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantId, tenantId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantRole, tenantRole.ToString()),
        ], AuthenticationType));

    /// <summary>Builds the authenticated caller of a session without an active tenant, as the authentication cookie carries it.</summary>
    /// <param name="userId">The user, who belongs to no tenant.</param>
    /// <returns>The caller.</returns>
    public static ClaimsPrincipal SignedInWithoutTenant(Guid userId) =>
        new(new ClaimsIdentity([new Claim(CurrentUserClaimTypes.UserId, userId.ToString())], AuthenticationType));

    /// <summary>Builds the authenticated caller of a session of an account, in its oldest tenant.</summary>
    /// <param name="account">The account.</param>
    /// <returns>The caller.</returns>
    public async Task<ClaimsPrincipal> SignedInAsync(UserAccount account)
    {
        var memberships = await _host.RunAsync(services => services.GetRequiredService<IAccountContext>()
            .ListMembershipsAsync(account.Id, TestContext.Current.CancellationToken));
        var membership = memberships[0];
        return SignedIn(account.Id, membership.TenantId, membership.Role);
    }

    /// <summary>Signs up with a new email address, leaving the address unconfirmed.</summary>
    /// <param name="language">The language of the user.</param>
    /// <returns>The new account.</returns>
    public async Task<UserAccount> SignUpAsync(Language language = Language.En)
    {
        var email = UniqueEmail();
        await _host.SendAsync(new SignUpCommand(email, Password, "Workspace", language));
        return await FindAsync(email);
    }

    /// <summary>Signs up with a new email address and confirms it.</summary>
    /// <param name="language">The language of the user.</param>
    /// <returns>The new account, with a confirmed email address.</returns>
    public async Task<UserAccount> SignUpConfirmedAsync(Language language = Language.En)
    {
        var account = await SignUpAsync(language);
        await _host.RunAsync(async services =>
        {
            var accounts = services.GetRequiredService<IUserAccounts>();
            return await accounts.ConfirmEmailAsync(account.Id, await accounts.CreateEmailConfirmationTokenAsync(account.Id));
        });
        return await FindAsync(account.Email);
    }

    /// <summary>Creates an account with a confirmed email address that belongs to no tenant.</summary>
    /// <returns>The new account.</returns>
    public async Task<UserAccount> CreateWithoutTenantAsync()
    {
        var email = UniqueEmail();
        await _host.RunAsync(services => services.GetRequiredService<IUserAccounts>().CreateConfirmedAsync(email, Password, Language.En));
        return await FindAsync(email);
    }

    /// <summary>Signs up with a new, confirmed email address and enables two-factor authentication.</summary>
    /// <returns>The new account and the secrets of its second factor.</returns>
    public async Task<(UserAccount Account, TwoFactorSecrets Secrets)> SignUpWithTwoFactorAsync()
    {
        var account = await SignUpConfirmedAsync();
        var secrets = await _host.RunAsync(services => TwoFactorSecrets.EnableAsync(services, account.Id));
        return (account, secrets);
    }

    /// <summary>Finds an account that must exist.</summary>
    /// <param name="email">The email address of the account.</param>
    /// <returns>The account.</returns>
    public async Task<UserAccount> FindAsync(string email) =>
        await _host.RunAsync(services => services.GetRequiredService<IUserAccounts>().FindByEmailAsync(email))
        ?? throw new InvalidOperationException($"No account for {email}.");
}
