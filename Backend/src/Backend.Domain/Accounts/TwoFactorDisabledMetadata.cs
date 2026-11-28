using Backend.Domain.Audit;

namespace Backend.Domain.Accounts;

/// <summary>The details of two-factor authentication disabled by the user: the user is the entity itself.</summary>
public sealed record TwoFactorDisabledMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.User;
}
