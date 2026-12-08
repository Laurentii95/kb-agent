using Backend.Application.Members;

namespace Backend.Application.Common.Abstractions;

/// <summary>The members of the active tenant, with the email address of their account.</summary>
public interface ITenantMembers
{
    /// <summary>The members of the active tenant, read-only; users without a membership in it are never included.</summary>
    public IQueryable<TenantMember> Members { get; }
}
