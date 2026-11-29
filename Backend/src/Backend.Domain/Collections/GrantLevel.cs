namespace Backend.Domain.Collections;

/// <summary>The level of access a grant gives on a collection; every level includes the ones before it.</summary>
public enum GrantLevel : short
{
    /// <summary>Reads and queries the documents.</summary>
    Viewer = 1,

    /// <summary>Also uploads and edits the documents.</summary>
    Contributor = 2,

    /// <summary>Also edits and deletes the collection and manages its grants.</summary>
    Manager = 3,
}
