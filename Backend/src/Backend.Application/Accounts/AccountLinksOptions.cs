using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Accounts;

/// <summary>Where the links sent in the account emails lead.</summary>
public sealed class AccountLinksOptions
{
    public const string SectionName = "AccountLinks";

    /// <summary>The absolute address of the web app, ending with a slash; its account pages are relative to it.</summary>
    [Required, Url]
    public string WebBaseUrl { get; init; } = default!;

    /// <summary>The absolute address of the admin app, ending with a slash; its account pages are relative to it.</summary>
    [Required, Url]
    public string AdminBaseUrl { get; init; } = default!;
}
