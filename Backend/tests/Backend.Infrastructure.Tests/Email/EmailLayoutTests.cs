using System.Globalization;
using AwesomeAssertions;
using Backend.Application.Common.Emails;
using Backend.Application.Resources;
using Backend.Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Xunit;

namespace Backend.Infrastructure.Tests.Email;

public sealed class EmailLayoutTests
{
    private const string ScriptCanary = "<script>alert('canary')</script>";

    private static readonly EmailContent Content = new(
        "Confirm your account", "Welcome", ["First paragraph.", "Second paragraph."],
        new EmailAction("Confirm", new Uri("https://kb-agent.localhost/confirm?token=a&user=b")));

    private readonly EmailLayout _layout = new(
        new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider().GetRequiredService<IStringLocalizer<EmailTexts>>());

    [Theory]
    [InlineData("it", "Hai ricevuto questa email")]
    [InlineData("de", "Sie erhalten diese E-Mail")]
    [InlineData("es", "Has recibido este correo")]
    [InlineData("en", "You received this email")]
    public void Uses_the_texts_of_the_recipient_language(string culture, string footer)
    {
        var (html, text) = _layout.Render(Content, CultureInfo.GetCultureInfo(culture));

        html.Should().Contain($"<html lang=\"{culture}\">").And.Contain(footer);
        text.Should().Contain(footer);
    }

    [Fact]
    public void Falls_back_to_english_when_the_language_is_not_supported()
    {
        var (html, _) = _layout.Render(Content, CultureInfo.GetCultureInfo("fr"));

        html.Should().Contain("You received this email");
    }

    [Fact]
    public void Renders_the_content_and_the_action_link_in_both_bodies()
    {
        var (html, text) = _layout.Render(Content, CultureInfo.GetCultureInfo("en"));

        html.Should().Contain("Welcome").And.Contain("First paragraph.").And.Contain("Second paragraph.")
            .And.Contain("href=\"https://kb-agent.localhost/confirm?token=a&amp;user=b\"");
        text.Should().Be(
            "Welcome\n\nFirst paragraph.\n\nSecond paragraph.\n\nConfirm: https://kb-agent.localhost/confirm?token=a&user=b\n\n"
            + "You received this email because of your kb-agent account. If you did not expect it, you can ignore it.");
    }

    [Fact]
    public void Wraps_the_fallback_link_inside_the_card()
    {
        var (html, _) = _layout.Render(Content, CultureInfo.GetCultureInfo("en"));

        html.Should().Contain("overflow-wrap:anywhere;word-break:break-all;");
    }

    [Fact]
    public void Encodes_every_value_in_the_html_body()
    {
        var content = new EmailContent(ScriptCanary, ScriptCanary, [ScriptCanary], new EmailAction(ScriptCanary, new Uri("https://kb-agent.localhost")));

        var (html, _) = _layout.Render(content, CultureInfo.GetCultureInfo("en"));

        html.Should().NotContain("<script>");
    }

    [Fact]
    public void Omits_the_button_when_there_is_no_action()
    {
        var (html, text) = _layout.Render(Content with { Action = null }, CultureInfo.GetCultureInfo("en"));

        html.Should().NotContain("<a ").And.NotContain("If the button does not work");
        text.Should().NotContain("Confirm:");
    }
}
