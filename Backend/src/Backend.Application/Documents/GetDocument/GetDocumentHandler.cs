using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Documents.GetDocument;

/// <summary>Returns a document of a collection the current user has a grant on; any other document is reported as not found.</summary>
public sealed class GetDocumentHandler : IRequestHandler<GetDocumentQuery, Result<DocumentDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    public GetDocumentHandler(ICurrentUser currentUser, IAppDbContext dbContext)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task<Result<DocumentDto>> Handle(GetDocumentQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var readable = await _dbContext.ReadableDocumentsBy(userId)
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Document.Id == request.Id, cancellationToken);
        return readable is null ? DocumentErrors.NotFound : DocumentDto.From(readable.Document, readable.Access);
    }
}
