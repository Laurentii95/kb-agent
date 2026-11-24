using System.Globalization;
using Backend.Application.Common.Abstractions;
using MediatR;

namespace Backend.Application.Emails.SendEmail;

/// <summary>Sends a queued email in the recipient's language.</summary>
public sealed class SendEmailHandler : IRequestHandler<SendEmailCommand>
{
    private readonly IEmailSender _emailSender;

    public SendEmailHandler(IEmailSender emailSender)
    {
        _emailSender = emailSender;
    }

    public async Task Handle(SendEmailCommand request, CancellationToken cancellationToken)
    {
        await _emailSender.SendAsync(
            request.Recipient, CultureInfo.GetCultureInfo(request.Culture), request.Content, cancellationToken);
    }
}
