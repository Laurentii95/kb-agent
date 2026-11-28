using Backend.Domain.Audit;

namespace Backend.Domain.Accounts;

/// <summary>The details of two-factor authentication enabled by the user: the user is the entity itself.</summary>
public sealed record TwoFactorEnabledMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.User;
}
