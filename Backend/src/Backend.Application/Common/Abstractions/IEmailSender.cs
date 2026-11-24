using System.Globalization;
using Backend.Application.Common.Emails;

namespace Backend.Application.Common.Abstractions;

/// <summary>Sends emails; called only by the worker, never inline by a request.</summary>
public interface IEmailSender
{
    /// <summary>Sends an email in the common layout.</summary>
    /// <param name="recipient">The address of the recipient.</param>
    /// <param name="culture">The recipient's language, used for the texts of the layout.</param>
    /// <param name="content">The text of the email, already in the recipient's language.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public Task SendAsync(string recipient, CultureInfo culture, EmailContent content, CancellationToken cancellationToken);
}
