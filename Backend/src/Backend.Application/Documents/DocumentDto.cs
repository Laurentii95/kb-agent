using Backend.Domain.Collections;
using Backend.Domain.Documents;

namespace Backend.Application.Documents;

/// <summary>A document, as the current user sees it.</summary>
/// <param name="Id">The identifier of the document.</param>
/// <param name="CollectionId">The collection of the document.</param>
/// <param name="Name">The name of the document.</param>
/// <param name="Format">The format of the file.</param>
/// <param name="SizeBytes">The size of the file.</param>
/// <param name="Status">The stage of its ingestion.</param>
/// <param name="FailureReason">Why the ingestion failed; null unless the document is failed.</param>
/// <param name="Access">The level of access of the current user, through the collection.</param>
/// <param name="CreatedAt">When the document was uploaded.</param>
/// <param name="UpdatedAt">When the document was last changed.</param>
/// <param name="Version">The row version, sent back with an update.</param>
public sealed record DocumentDto(
    Guid Id,
    Guid CollectionId,
    string Name,
    DocumentFormat Format,
    long SizeBytes,
    DocumentStatus Status,
    DocumentFailureReason? FailureReason,
    GrantLevel Access,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    uint Version)
{
    /// <summary>Describes a document with the access of the current user.</summary>
    /// <param name="document">The document.</param>
    /// <param name="access">The level of access of the current user.</param>
    /// <returns>The description of the document.</returns>
    public static DocumentDto From(Document document, GrantLevel access) =>
        new(document.Id, document.CollectionId, document.Name, document.Format, document.SizeBytes, document.Status,
            document.FailureReason, access, document.CreatedAt, document.UpdatedAt, document.Version);
}
