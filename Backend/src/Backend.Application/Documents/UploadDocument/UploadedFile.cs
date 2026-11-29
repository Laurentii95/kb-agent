namespace Backend.Application.Documents.UploadDocument;

/// <summary>A file sent by the caller to be stored as a document.</summary>
/// <param name="Name">The name of the file, with its extension.</param>
/// <param name="SizeBytes">The size of the file.</param>
/// <param name="Content">The content of the file, seekable, owned and disposed by the caller.</param>
public sealed record UploadedFile(string Name, long SizeBytes, Stream Content);
