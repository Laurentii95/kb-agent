using System.Globalization;
using AwesomeAssertions;
using Backend.Application.Common.Emails;
using Backend.Application.Resources;
using Backend.Infrastructure.Email;
using Backend.Testing;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Email;

public sealed class SmtpEmailSenderTests(MailpitFixture mailpit)
{
    private const string FromAddress = "noreply@kb-agent.test";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly EmailContent Content = new(
        "Conferma il tuo account", "Benvenuto", ["Conferma il tuo indirizzo email."],
        new EmailAction("Conferma", new Uri("https://kb-agent.localhost/confirm")));

    [Fact]
    public async Task Delivers_the_email_in_the_layout_to_the_recipient()
    {
        var recipient = UniqueAddress();

        await CreateSender(overrideRecipient: null)
            .SendAsync(recipient, CultureInfo.GetCultureInfo("it"), Content, TestContext.Current.CancellationToken);

        var message = await mailpit.WaitForMessageAsync(recipient, Timeout);
        message.Should().BeEquivalentTo(new { Subject = "Conferma il tuo account", To = new[] { recipient } });
        message.Html.Should().Contain("Benvenuto").And.Contain("Hai ricevuto questa email");
        message.Text.Should().Contain("Conferma: https://kb-agent.localhost/confirm");
        message.Headers.Should().NotContainKey(SmtpEmailSender.OriginalRecipientHeader);
    }

    [Fact]
    public async Task Redirects_the_email_to_the_override_recipient_keeping_the_original_one()
    {
        var recipient = UniqueAddress();
        var overrideRecipient = UniqueAddress();

        await CreateSender(overrideRecipient)
            .SendAsync(recipient, CultureInfo.GetCultureInfo("en"), Content, TestContext.Current.CancellationToken);

        var message = await mailpit.WaitForMessageAsync(overrideRecipient, Timeout);
        message.Should().BeEquivalentTo(new { Subject = $"[{recipient}] Conferma il tuo account", To = new[] { overrideRecipient } });
        message.Headers[SmtpEmailSender.OriginalRecipientHeader].Should().Equal(recipient);
    }

    private SmtpEmailSender CreateSender(string? overrideRecipient)
    {
        var options = new EmailOptions
        {
            Host = mailpit.SmtpHost,
            Port = mailpit.SmtpPort,
            Security = SecureSocketOptions.None,
            FromAddress = FromAddress,
            FromName = "kb-agent tests",
            OverrideRecipient = overrideRecipient,
        };
        var texts = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider().GetRequiredService<IStringLocalizer<EmailTexts>>();
        return new SmtpEmailSender(Options.Create(options), new EmailLayout(texts));
    }

    private static string UniqueAddress() => $"{Guid.CreateVersion7():N}@kb-agent.test";
}
