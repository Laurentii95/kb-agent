using Backend.Domain.Accounts;
using Microsoft.AspNetCore.Identity;

namespace Backend.Infrastructure.Identity;

/// <summary>A person with an account, global to the platform; tenants are reached through memberships.</summary>
public sealed class User : IdentityUser<Guid>
{
    private User()
    {
    }

    /// <summary>The language of the UI and of the emails sent to the user.</summary>
    public Language Language { get; private set; }

    /// <summary>The color theme of the UI.</summary>
    public Theme Theme { get; private set; }

    /// <summary>Creates a user with a new identifier, an unconfirmed email and the theme of the operating system.</summary>
    /// <param name="email">The email address, also used as user name.</param>
    /// <param name="language">The language chosen by the user.</param>
    /// <returns>The new user, not yet stored.</returns>
    public static User Create(string email, Language language) =>
        new() { Id = Guid.CreateVersion7(), UserName = email, Email = email, Language = language, Theme = Theme.System };

    /// <summary>Creates a user with a new identifier, a confirmed email and the theme of the operating system.</summary>
    /// <param name="email">The email address, already proved to reach the user; also used as user name.</param>
    /// <param name="language">The language chosen by the user.</param>
    /// <returns>The new user, not yet stored.</returns>
    public static User CreateConfirmed(string email, Language language) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Language = language,
            Theme = Theme.System,
        };

    /// <summary>Changes the preferences of the user.</summary>
    /// <param name="language">The new language.</param>
    /// <param name="theme">The new color theme.</param>
    public void ChangePreferences(Language language, Theme theme)
    {
        Language = language;
        Theme = theme;
    }
}
