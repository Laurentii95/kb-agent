using Backend.Domain.Common;

namespace Backend.Domain.Collections;

/// <summary>The errors of the collection use cases.</summary>
public static class CollectionErrors
{
    public const string NameInvalidCode = "collections.name_invalid";

    public const string DescriptionInvalidCode = "collections.description_invalid";

    /// <summary>The collection does not exist, or the caller has no grant on it: the caller is never told which.</summary>
    public static readonly Error NotFound = Error.NotFound("collections.not_found");

    /// <summary>Another collection of the tenant already has the name, ignoring case.</summary>
    public static readonly Error NameAlreadyExists = Error.Conflict("collections.name_already_exists");

    /// <summary>Only the owners and the administrators of the tenant create collections.</summary>
    public static readonly Error CreateForbidden = Error.Forbidden("collections.create_forbidden");

    /// <summary>Only the managers of a collection edit or delete it.</summary>
    public static readonly Error ManageForbidden = Error.Forbidden("collections.manage_forbidden");

    /// <summary>A collection that still holds documents is not deleted: its documents are deleted first.</summary>
    public static readonly Error NotEmpty = Error.Conflict("collections.not_empty");
}
