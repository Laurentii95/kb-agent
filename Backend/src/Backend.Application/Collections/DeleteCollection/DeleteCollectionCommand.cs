using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Collections.DeleteCollection;

/// <summary>Deletes a collection the current user manages, with its grants, once it holds no documents.</summary>
/// <param name="Id">The identifier of the collection.</param>
public sealed record DeleteCollectionCommand(Guid Id) : IRequest<Result>;
