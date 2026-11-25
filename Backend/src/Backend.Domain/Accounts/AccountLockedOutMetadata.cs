using Backend.Domain.Audit;

namespace Backend.Domain.Accounts;

/// <summary>The details of an account locked out after too many failed sign-in attempts: the user is the entity itself.</summary>
public sealed record AccountLockedOutMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.User;
}
