namespace Backend.Application.Common.Emails;

/// <summary>A link shown as a button in an email.</summary>
/// <param name="Label">The text of the button, in the recipient's language.</param>
/// <param name="Url">The address the button opens.</param>
public sealed record EmailAction(string Label, Uri Url);
