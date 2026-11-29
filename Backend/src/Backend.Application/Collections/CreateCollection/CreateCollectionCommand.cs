using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Collections.CreateCollection;

/// <summary>Creates a collection in the active tenant, managed by the current user.</summary>
/// <param name="Name">The name, unique in the tenant ignoring case.</param>
/// <param name="Description">What the collection holds, if given.</param>
public sealed record CreateCollectionCommand(string Name, string? Description) : IRequest<Result<CollectionDto>>;
