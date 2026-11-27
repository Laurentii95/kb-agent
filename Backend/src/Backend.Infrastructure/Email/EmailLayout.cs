using System.Globalization;
using System.Text.Encodings.Web;
using Backend.Application.Common.Emails;
using Backend.Application.Resources;
using Microsoft.Extensions.Localization;

namespace Backend.Infrastructure.Email;

/// <summary>The layout shared by every email, with its texts in the recipient's language.</summary>
public sealed class EmailLayout
{
    private const string LinkFallbackKey = "LinkFallback";

    private const string FooterKey = "Footer";

    private const string TextParagraphSeparator = "\n\n";

    private readonly IStringLocalizer<EmailTexts> _texts;

    private readonly HtmlEncoder _encoder = HtmlEncoder.Default;

    public EmailLayout(IStringLocalizer<EmailTexts> texts)
    {
        _texts = texts;
    }

    /// <summary>Wraps the content of an email in the layout, as HTML and as plain text.</summary>
    /// <param name="content">The text of the email, already in the recipient's language.</param>
    /// <param name="culture">The recipient's language, used for the texts of the layout.</param>
    /// <returns>The HTML body, with every value encoded, and the plain-text alternative.</returns>
    public (string Html, string Text) Render(EmailContent content, CultureInfo culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = culture;
        try
        {
            return (RenderHtml(content, culture), RenderText(content));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    private string RenderHtml(EmailContent content, CultureInfo culture)
    {
        var paragraphs = string.Concat(content.Paragraphs.Select(paragraph =>
            $"""<p style="font-size:15px;line-height:1.5;margin:0 0 16px;">{_encoder.Encode(paragraph)}</p>"""));

        return $"""
            <!DOCTYPE html>
            <html lang="{_encoder.Encode(culture.TwoLetterISOLanguageName)}">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{_encoder.Encode(content.Subject)}</title></head>
            <body style="margin:0;padding:24px;background:#f5f5f5;font-family:Arial,Helvetica,sans-serif;color:#1f1f1f;">
            <div style="max-width:560px;margin:0 auto;background:#ffffff;padding:32px;border-radius:8px;">
            <h1 style="font-size:20px;margin:0 0 16px;">{_encoder.Encode(content.Heading)}</h1>
            {paragraphs}
            {RenderHtmlAction(content.Action)}
            <p style="font-size:12px;color:#5f5f5f;margin:32px 0 0;">{_encoder.Encode(_texts[FooterKey])}</p>
            </div>
            </body>
            </html>
            """;
    }

    private string RenderHtmlAction(EmailAction? action)
    {
        if (action is null)
        {
            return string.Empty;
        }

        var url = _encoder.Encode(action.Url.AbsoluteUri);
        return $"""
            <p style="margin:24px 0;"><a href="{url}" style="display:inline-block;padding:12px 20px;background:#1a73e8;color:#ffffff;text-decoration:none;border-radius:4px;">{_encoder.Encode(action.Label)}</a></p>
            <p style="font-size:13px;color:#5f5f5f;margin:0 0 16px;overflow-wrap:anywhere;word-break:break-all;">{_encoder.Encode(_texts[LinkFallbackKey])}<br><a href="{url}">{url}</a></p>
            """;
    }

    private string RenderText(EmailContent content)
    {
        IEnumerable<string> blocks =
        [
            content.Heading,
            .. content.Paragraphs,
            .. content.Action is { } action ? [$"{action.Label}: {action.Url.AbsoluteUri}"] : Array.Empty<string>(),
            _texts[FooterKey],
        ];
        return string.Join(TextParagraphSeparator, blocks);
    }
}
