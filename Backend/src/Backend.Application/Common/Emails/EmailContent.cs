namespace Backend.Application.Common.Emails;

/// <summary>The text of an email, already in the recipient's language; the sender wraps it in the common layout.</summary>
/// <param name="Subject">The subject line.</param>
/// <param name="Heading">The title shown at the top of the email.</param>
/// <param name="Paragraphs">The body, one entry per paragraph, as plain text.</param>
/// <param name="Action">The link the recipient is asked to open, if any.</param>
public sealed record EmailContent(string Subject, string Heading, IReadOnlyList<string> Paragraphs, EmailAction? Action);
