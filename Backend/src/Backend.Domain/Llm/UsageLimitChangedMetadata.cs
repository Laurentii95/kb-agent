using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of a usage limit changed event: the entity id identifies the tenant.</summary>
/// <param name="PreviousLimitUsd">The monthly limit before the change, in US dollars; <see langword="null"/> for no limit.</param>
/// <param name="LimitUsd">The monthly limit after the change, in US dollars; <see langword="null"/> for no limit.</param>
public sealed record UsageLimitChangedMetadata(decimal? PreviousLimitUsd, decimal? LimitUsd) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Tenant;
}
