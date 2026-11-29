using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Collections.UpdateCollection;

/// <summary>Replaces the name and the description of a collection the current user manages.</summary>
/// <param name="Id">The identifier of the collection.</param>
/// <param name="Name">The new name, unique in the tenant ignoring case.</param>
/// <param name="Description">The new description, if any.</param>
/// <param name="Version">The row version the caller read; a newer one in the database is a conflict.</param>
public sealed record UpdateCollectionCommand(Guid Id, string Name, string? Description, uint Version)
    : IRequest<Result<CollectionDto>>;
