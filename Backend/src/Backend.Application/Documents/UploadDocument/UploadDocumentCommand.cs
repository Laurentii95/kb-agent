using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Documents.UploadDocument;

/// <summary>Stores a file as a new document of a collection the current user contributes to.</summary>
/// <param name="CollectionId">The collection the document is uploaded to.</param>
/// <param name="File">The file to store; missing when the caller sent none.</param>
public sealed record UploadDocumentCommand(Guid CollectionId, UploadedFile? File) : IRequest<Result<DocumentDto>>;
