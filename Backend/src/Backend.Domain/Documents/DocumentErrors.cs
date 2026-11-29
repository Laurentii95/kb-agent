using Backend.Domain.Common;

namespace Backend.Domain.Documents;

/// <summary>The errors of the document use cases.</summary>
public static class DocumentErrors
{
    public const string NameInvalidCode = "documents.name_invalid";

    public const string FileRequiredCode = "documents.file_required";

    public const string FileSizeInvalidCode = "documents.file_size_invalid";

    public const string FormatUnsupportedCode = "documents.format_unsupported";

    public const string ContentInvalidCode = "documents.content_invalid";

    public const string StatusInvalidCode = "documents.status_invalid";

    /// <summary>The document does not exist, or the caller has no grant on its collection: the caller is never told which.</summary>
    public static readonly Error NotFound = Error.NotFound("documents.not_found");

    /// <summary>Only the contributors and the managers of a collection upload, rename and delete its documents.</summary>
    public static readonly Error EditForbidden = Error.Forbidden("documents.edit_forbidden");
}
