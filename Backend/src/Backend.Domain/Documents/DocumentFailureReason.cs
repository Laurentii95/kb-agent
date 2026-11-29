namespace Backend.Domain.Documents;

/// <summary>Why the ingestion of a document failed.</summary>
public enum DocumentFailureReason : short
{
    /// <summary>The file of the document is no longer in object storage.</summary>
    FileMissing = 1,

    /// <summary>The file is damaged, encrypted or not readable in its format.</summary>
    Unreadable = 2,

    /// <summary>The file contains no text to search, such as a scanned document without a text layer.</summary>
    NoText = 3,

    /// <summary>The ingestion kept failing for a reason outside the document, such as an unavailable service.</summary>
    ProcessingFailed = 4,
}
