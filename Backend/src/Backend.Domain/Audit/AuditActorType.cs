namespace Backend.Domain.Audit;

/// <summary>Who performed an audited action.</summary>
public enum AuditActorType : short
{
    User = 1,
    Integration = 2,
    ExternalPrincipal = 3,
    System = 4,
}
