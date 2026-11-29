using Backend.Domain.Collections;
using Backend.Domain.Documents;

namespace Backend.Application.Documents;

/// <summary>A document of a collection the current user has a grant on, with the level of that grant.</summary>
public sealed class ReadableDocument
{
    public required Document Document { get; init; }

    public required GrantLevel Access { get; init; }
}
