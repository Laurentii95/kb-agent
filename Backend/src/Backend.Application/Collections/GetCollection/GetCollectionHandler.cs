using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Collections.GetCollection;

/// <summary>Returns a collection the current user has a grant on; any other collection is reported as not found.</summary>
public sealed class GetCollectionHandler : IRequestHandler<GetCollectionQuery, Result<CollectionDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    public GetCollectionHandler(ICurrentUser currentUser, IAppDbContext dbContext)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task<Result<CollectionDto>> Handle(GetCollectionQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var readable = await _dbContext.ReadableBy(userId)
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Collection.Id == request.Id, cancellationToken);
        return readable is null ? CollectionErrors.NotFound : CollectionDto.From(readable.Collection, readable.Access);
    }
}
