using Backend.Domain.Audit;

namespace Backend.Domain.Accounts;

/// <summary>The details of recovery codes replaced by the user with a new set: the user is the entity itself.</summary>
public sealed record RecoveryCodesRenewedMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.User;
}
