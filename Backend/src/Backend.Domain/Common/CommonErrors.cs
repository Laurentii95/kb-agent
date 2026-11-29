namespace Backend.Domain.Common;

/// <summary>The errors shared by the use cases of every area.</summary>
public static class CommonErrors
{
    public const string OffsetInvalidCode = "common.offset_invalid";

    public const string LimitInvalidCode = "common.limit_invalid";

    public const string SortInvalidCode = "common.sort_invalid";

    /// <summary>The record changed after the caller read it: the caller reloads it and tries again.</summary>
    public static readonly Error ConcurrencyConflict = Error.Conflict("common.concurrency_conflict");
}
