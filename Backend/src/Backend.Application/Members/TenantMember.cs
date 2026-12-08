using Backend.Domain.Tenants;

namespace Backend.Application.Members;

/// <summary>A member of the active tenant, with the email address of their account.</summary>
public sealed record TenantMember
{
    /// <summary>The identifier of the membership.</summary>
    public required Guid Id { get; init; }

    /// <summary>The identifier of the user.</summary>
    public required Guid UserId { get; init; }

    /// <summary>The email address of the account of the user.</summary>
    public required string Email { get; init; }

    /// <summary>The role of the user in the tenant.</summary>
    public required TenantRole Role { get; init; }

    /// <summary>When the user joined the tenant.</summary>
    public required DateTimeOffset JoinedAt { get; init; }
}
