using Backend.Domain.Collections;

namespace Backend.Application.Collections;

/// <summary>A collection the current user has a grant on, with the level of that grant.</summary>
public sealed class ReadableCollection
{
    public required Collection Collection { get; init; }

    public required GrantLevel Access { get; init; }
}
