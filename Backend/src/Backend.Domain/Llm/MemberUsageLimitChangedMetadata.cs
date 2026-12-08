using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of a change of the usage limit of a member: the entity id identifies the membership.</summary>
/// <param name="UserId">The user whose limit changed.</param>
/// <param name="PreviousLimitUsd">The monthly limit before the change, in US dollars; <see langword="null"/> for no limit.</param>
/// <param name="LimitUsd">The monthly limit after the change, in US dollars; <see langword="null"/> for no limit.</param>
public sealed record MemberUsageLimitChangedMetadata(Guid UserId, decimal? PreviousLimitUsd, decimal? LimitUsd) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Membership;
}
