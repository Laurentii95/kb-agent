using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Documents.GetDocument;

/// <summary>Reads a document of a collection the current user has a grant on.</summary>
/// <param name="Id">The identifier of the document.</param>
public sealed record GetDocumentQuery(Guid Id) : IRequest<Result<DocumentDto>>;
