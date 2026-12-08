using System.Globalization;
using System.Resources;
using Backend.Application.Common.Emails;
using Backend.Application.Emails.SendEmail;
using Backend.Application.Resources;
using Backend.Domain.Accounts;

namespace Backend.Application.Accounts;

/// <summary>The emails of the account use cases, written in the recipient's language and ready to be enqueued.</summary>
public static class AccountEmails
{
    private const string Subject = "Subject";

    private const string Heading = "Heading";

    private const string FirstParagraph = "Paragraph1";

    private const string SecondParagraph = "Paragraph2";

    private const string Action = "Action";

    private static readonly ResourceManager Texts = new(typeof(AccountEmailTexts));

    /// <summary>Creates the email asking a new user to confirm their email address.</summary>
    /// <param name="recipient">The address to confirm.</param>
    /// <param name="language">The language of the user.</param>
    /// <param name="link">The confirmation link.</param>
    /// <returns>The job sending the email.</returns>
    public static SendEmailCommand EmailConfirmation(string recipient, Language language, Uri link) =>
        Compose("EmailConfirmation", recipient, language, link);

    /// <summary>Creates the email telling the owner of an address that someone tried to sign up with it.</summary>
    /// <param name="recipient">The address of the existing account.</param>
    /// <param name="language">The language of the existing user.</param>
    /// <param name="passwordResetLink">The link to reset the password of the existing account.</param>
    /// <returns>The job sending the email.</returns>
    public static SendEmailCommand AccountAlreadyExists(string recipient, Language language, Uri passwordResetLink) =>
        Compose("AccountAlreadyExists", recipient, language, passwordResetLink);

    /// <summary>Creates the email with the link to choose a new password.</summary>
    /// <param name="recipient">The address of the account.</param>
    /// <param name="language">The language of the user.</param>
    /// <param name="link">The password reset link.</param>
    /// <returns>The job sending the email.</returns>
    public static SendEmailCommand PasswordReset(string recipient, Language language, Uri link) =>
        Compose("PasswordReset", recipient, language, link);

    /// <summary>Creates the email inviting an address to join a tenant.</summary>
    /// <param name="recipient">The invited address.</param>
    /// <param name="language">The language of the email.</param>
    /// <param name="tenantName">The name of the tenant the recipient is invited to.</param>
    /// <param name="expiryDays">The number of days the invitation stays valid.</param>
    /// <param name="link">The invitation link.</param>
    /// <returns>The job sending the email.</returns>
    public static SendEmailCommand Invitation(string recipient, Language language, string tenantName, int expiryDays, Uri link) =>
        Compose("Invitation", recipient, language, link, tenantName, expiryDays.ToString(CultureInfo.InvariantCulture));

    private static SendEmailCommand Compose(
        string email, string recipient, Language language, Uri link, params string[] arguments)
    {
        var culture = CultureInfo.GetCultureInfo(language.CultureName());
        var content = new EmailContent(
            Text(email, Subject, culture, arguments),
            Text(email, Heading, culture, arguments),
            [Text(email, FirstParagraph, culture, arguments), Text(email, SecondParagraph, culture, arguments)],
            new EmailAction(Text(email, Action, culture, arguments), link));
        return new SendEmailCommand(recipient, culture.Name, content);
    }

    private static string Text(string email, string part, CultureInfo culture, string[] arguments) =>
        string.Format(
            culture,
            Texts.GetString($"{email}.{part}", culture)
            ?? throw new InvalidOperationException($"The email text {email}.{part} is missing."),
            arguments);
}
