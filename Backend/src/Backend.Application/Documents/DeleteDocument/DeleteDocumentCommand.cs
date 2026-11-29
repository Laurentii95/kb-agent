using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Documents.DeleteDocument;

/// <summary>Deletes a document of a collection the current user contributes to, with its file.</summary>
/// <param name="Id">The identifier of the document.</param>
public sealed record DeleteDocumentCommand(Guid Id) : IRequest<Result>;
