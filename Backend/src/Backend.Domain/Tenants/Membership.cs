namespace Backend.Domain.Tenants;

/// <summary>The membership of a user in a tenant, with the user's role there.</summary>
public sealed class Membership
{
    private Membership()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid UserId { get; private set; }

    public TenantRole Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Creates a membership with a new identifier.</summary>
    /// <param name="tenantId">The tenant the user joins.</param>
    /// <param name="userId">The user who joins the tenant.</param>
    /// <param name="role">The role of the user in the tenant.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new membership.</returns>
    public static Membership Create(Guid tenantId, Guid userId, TenantRole role, DateTimeOffset createdAt) =>
        new() { Id = Guid.CreateVersion7(), TenantId = tenantId, UserId = userId, Role = role, CreatedAt = createdAt };
}
