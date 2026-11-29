using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Collections.GetCollection;

/// <summary>Reads a collection the current user has a grant on.</summary>
/// <param name="Id">The identifier of the collection.</param>
public sealed record GetCollectionQuery(Guid Id) : IRequest<Result<CollectionDto>>;
