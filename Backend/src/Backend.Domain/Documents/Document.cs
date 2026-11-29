namespace Backend.Domain.Documents;

/// <summary>A file uploaded to a collection; it inherits the permissions of its collection.</summary>
public sealed class Document
{
    public const int NameMaxLength = 255;

    public const int StorageKeyMaxLength = 100;

    private const string StorageKeyPrefix = "documents";

    private Document()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid CollectionId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DocumentFormat Format { get; private set; }

    public long SizeBytes { get; private set; }

    public DocumentStatus Status { get; private set; }

    /// <summary>The language detected in the text, or <see langword="null"/> until the document is ingested.</summary>
    public DocumentLanguage? Language { get; private set; }

    /// <summary>Why the ingestion failed, or <see langword="null"/> unless the document is <see cref="DocumentStatus.Failed"/>.</summary>
    public DocumentFailureReason? FailureReason { get; private set; }

    /// <summary>The key the file is stored under in object storage.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>The row version, changed by every save; an update based on an older version is a conflict.</summary>
    public uint Version { get; private set; }

    /// <summary>Creates a document waiting for its ingestion, with a new identifier and the key of its file.</summary>
    /// <param name="tenantId">The tenant that owns the collection.</param>
    /// <param name="collectionId">The collection the document is uploaded to.</param>
    /// <param name="name">The name of the document.</param>
    /// <param name="format">The format of the file.</param>
    /// <param name="sizeBytes">The size of the file.</param>
    /// <param name="createdBy">The user who uploads the document.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new document, in <see cref="DocumentStatus.Pending"/> status.</returns>
    public static Document Create(
        Guid tenantId,
        Guid collectionId,
        string name,
        DocumentFormat format,
        long sizeBytes,
        Guid createdBy,
        DateTimeOffset createdAt)
    {
        var id = Guid.CreateVersion7();
        return new Document
        {
            Id = id,
            TenantId = tenantId,
            CollectionId = collectionId,
            Name = name,
            Format = format,
            SizeBytes = sizeBytes,
            Status = DocumentStatus.Pending,
            StorageKey = $"{StorageKeyPrefix}/{tenantId}/{id}",
            CreatedBy = createdBy,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };
    }

    /// <summary>Replaces the name of the document.</summary>
    /// <param name="name">The new name.</param>
    /// <param name="updatedAt">The current time.</param>
    public void Rename(string name, DateTimeOffset updatedAt)
    {
        Name = name;
        UpdatedAt = updatedAt;
    }

    /// <summary>Marks the document as being ingested, also when a previous attempt was interrupted.</summary>
    /// <param name="updatedAt">The current time.</param>
    public void StartIngestion(DateTimeOffset updatedAt)
    {
        Status = DocumentStatus.Processing;
        FailureReason = null;
        UpdatedAt = updatedAt;
    }

    /// <summary>Marks the document as ingested and searchable.</summary>
    /// <param name="language">The language detected in its text.</param>
    /// <param name="updatedAt">The current time.</param>
    public void CompleteIngestion(DocumentLanguage language, DateTimeOffset updatedAt)
    {
        Status = DocumentStatus.Ready;
        Language = language;
        UpdatedAt = updatedAt;
    }

    /// <summary>Marks the ingestion of the document as failed.</summary>
    /// <param name="reason">Why the ingestion failed.</param>
    /// <param name="updatedAt">The current time.</param>
    public void FailIngestion(DocumentFailureReason reason, DateTimeOffset updatedAt)
    {
        Status = DocumentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = updatedAt;
    }
}
