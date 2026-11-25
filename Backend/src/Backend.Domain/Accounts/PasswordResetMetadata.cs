using Backend.Domain.Audit;

namespace Backend.Domain.Accounts;

/// <summary>The details of a password reset with an emailed link: the user is the entity itself.</summary>
public sealed record PasswordResetMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.User;
}
