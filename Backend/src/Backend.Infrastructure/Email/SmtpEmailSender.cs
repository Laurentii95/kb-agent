using System.Globalization;
using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Emails;
using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Backend.Infrastructure.Email;

/// <summary>Sends emails through the configured SMTP server, redirecting them when a recipient override is set.</summary>
public sealed class SmtpEmailSender : IEmailSender
{
    /// <summary>The header that keeps the original recipient of a redirected email.</summary>
    public const string OriginalRecipientHeader = "X-Original-To";

    private readonly EmailOptions _options;

    private readonly EmailLayout _layout;

    public SmtpEmailSender(IOptions<EmailOptions> options, EmailLayout layout)
    {
        _options = options.Value;
        _layout = layout;
    }

    public async Task SendAsync(string recipient, CultureInfo culture, EmailContent content, CancellationToken cancellationToken)
    {
        using var message = CreateMessage(recipient, culture, content);
        using var client = new SmtpClient();
        await client.ConnectAsync(_options.Host, _options.Port, _options.Security, cancellationToken);
        if (_options is { Username: { } username, Password: { } password })
        {
            await client.AuthenticateAsync(username, password, cancellationToken);
        }

        await client.SendAsync(new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }

    private MimeMessage CreateMessage(string recipient, CultureInfo culture, EmailContent content)
    {
        var (html, text) = _layout.Render(content, culture);
        var message = new MimeMessage { Subject = content.Subject };
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        message.Body = new BodyBuilder { HtmlBody = html, TextBody = text }.ToMessageBody();

        if (_options.OverrideRecipient is { } overrideRecipient)
        {
            message.To.Add(MailboxAddress.Parse(overrideRecipient));
            message.Headers.Add(OriginalRecipientHeader, recipient);
            message.Subject = $"[{recipient}] {content.Subject}";
            return message;
        }

        message.To.Add(MailboxAddress.Parse(recipient));
        return message;
    }
}
