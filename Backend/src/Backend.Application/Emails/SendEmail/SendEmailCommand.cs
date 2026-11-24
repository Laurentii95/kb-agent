using Backend.Application.Common.Emails;
using Backend.Application.Common.Jobs;

namespace Backend.Application.Emails.SendEmail;

/// <summary>Sends an email from the worker; enqueued by the use case that needs it, in the same transaction as its change.</summary>
/// <param name="Recipient">The address of the recipient.</param>
/// <param name="Culture">The recipient's language, as a culture name.</param>
/// <param name="Content">The text of the email, already in the recipient's language.</param>
public sealed record SendEmailCommand(string Recipient, string Culture, EmailContent Content) : IJob
{
    public static string JobType => "SendEmail";
}
