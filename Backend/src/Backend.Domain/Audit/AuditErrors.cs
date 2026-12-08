using Backend.Domain.Common;

namespace Backend.Domain.Audit;

/// <summary>The errors of the audit trail use cases.</summary>
public static class AuditErrors
{
    public const string ActionFilterInvalidCode = "audit.action_filter_invalid";

    public const string OccurredRangeInvalidCode = "audit.occurred_range_invalid";

    /// <summary>Only the owners and the administrators of the tenant read its audit trail.</summary>
    public static readonly Error ReadForbidden = Error.Forbidden("audit.read_forbidden");
}
