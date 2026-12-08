namespace Backend.Domain.Tenants;

/// <summary>The membership of a user in a tenant, with the user's role there.</summary>
public sealed class Membership
{
    private TenantRole _role;

    private Membership()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid UserId { get; private set; }

    public TenantRole Role { get => _role; private set => _role = value; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Creates a membership with a new identifier.</summary>
    /// <param name="tenantId">The tenant the user joins.</param>
    /// <param name="userId">The user who joins the tenant.</param>
    /// <param name="role">The role of the user in the tenant.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new membership.</returns>
    public static Membership Create(Guid tenantId, Guid userId, TenantRole role, DateTimeOffset createdAt) =>
        new() { Id = Guid.CreateVersion7(), TenantId = tenantId, UserId = userId, Role = role, CreatedAt = createdAt };

    /// <summary>Tells whether a role can be given by changing the role of a member.</summary>
    /// <param name="role">The role.</param>
    /// <returns>Whether the role is the administrator or the member role; the owner role is given only by a transfer.</returns>
    public static bool IsAssignableRole(TenantRole role) => IsAssignable(role);

    /// <summary>Changes the role of the member.</summary>
    /// <param name="role">The new role, the administrator or the member role.</param>
    /// <exception cref="ArgumentOutOfRangeException">The role cannot be given by a change of role.</exception>
    /// <exception cref="InvalidOperationException">The member is the owner, whose role changes only by a transfer.</exception>
    public void ChangeRole(TenantRole role)
    {
        if (!IsAssignable(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "The owner role is given only by a transfer.");
        }

        if (_role == TenantRole.Owner)
        {
            throw new InvalidOperationException("The role of the owner changes only by a transfer.");
        }

        _role = role;
    }

    /// <summary>Transfers the ownership of the tenant from this member, its owner, to another member, who becomes the owner.</summary>
    /// <param name="newOwner">The membership of the new owner, in the same tenant; this member becomes an administrator.</param>
    /// <exception cref="InvalidOperationException">This member is not the owner, or the other member already is.</exception>
    public void TransferOwnershipTo(Membership newOwner)
    {
        if (_role != TenantRole.Owner || newOwner._role == TenantRole.Owner)
        {
            throw new InvalidOperationException("Only the owner transfers the ownership, to a member who is not the owner.");
        }

        _role = TenantRole.Admin;
        newOwner._role = TenantRole.Owner;
    }

    private static bool IsAssignable(TenantRole role) => role is TenantRole.Admin or TenantRole.Member;
}
