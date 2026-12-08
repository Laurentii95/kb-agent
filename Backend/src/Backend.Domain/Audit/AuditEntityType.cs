namespace Backend.Domain.Audit;

/// <summary>The kinds of entity an audited action applies to.</summary>
public enum AuditEntityType : short
{
    Tenant = 1,
    Membership = 2,
    User = 3,
    Collection = 4,
    CollectionGrant = 5,
    Document = 6,
    LlmProviderKey = 7,
    Invitation = 8,
}
