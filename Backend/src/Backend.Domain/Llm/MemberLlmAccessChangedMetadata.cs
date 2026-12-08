using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of a change of the models a member can use: the entity id identifies the membership.</summary>
/// <param name="UserId">The user whose access changed.</param>
public sealed record MemberLlmAccessChangedMetadata(Guid UserId) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Membership;
}
