namespace Backend.Domain.Documents;

/// <summary>The stage of the ingestion of a document; only ready documents are searched by the agent.</summary>
public enum DocumentStatus : short
{
    /// <summary>Uploaded, waiting for its ingestion.</summary>
    Pending = 1,

    /// <summary>Being extracted, chunked and embedded.</summary>
    Processing = 2,

    /// <summary>Ingested and searchable.</summary>
    Ready = 3,

    /// <summary>The ingestion failed.</summary>
    Failed = 4,
}
