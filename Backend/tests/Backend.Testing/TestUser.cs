using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;

namespace Backend.Testing;

/// <summary>A caller of the application in tests, acting in the tenant set on it.</summary>
public sealed class TestUser : ICurrentUser
{
    private readonly Guid _id = Guid.CreateVersion7();

    /// <summary>The identifier of the user, always present in tests.</summary>
    public Guid Id => _id;

    public Guid? UserId => _id;

    public Guid? TenantId { get; set; }

    public TenantRole? TenantRole { get; set; }

    /// <summary>The active tenant, for tests that require one.</summary>
    public Guid ActiveTenantId => TenantId ?? throw new InvalidOperationException("The test user has no active tenant.");
}
