using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Documents.UpdateDocument;

/// <summary>Replaces the name of a document of a collection the current user contributes to.</summary>
/// <param name="Id">The identifier of the document.</param>
/// <param name="Name">The new name.</param>
/// <param name="Version">The row version the caller read; a newer one in the database is a conflict.</param>
public sealed record UpdateDocumentCommand(Guid Id, string Name, uint Version) : IRequest<Result<DocumentDto>>;
