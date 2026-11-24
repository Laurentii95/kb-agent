namespace Backend.Testing;

/// <summary>An email captured by Mailpit.</summary>
/// <param name="Subject">The subject line.</param>
/// <param name="To">The addresses the email was delivered to.</param>
/// <param name="Html">The HTML body.</param>
/// <param name="Text">The plain-text body.</param>
/// <param name="Headers">Every header, by name.</param>
public sealed record MailpitMessage(
    string Subject, IReadOnlyList<string> To, string Html, string Text, IReadOnlyDictionary<string, IReadOnlyList<string>> Headers);
