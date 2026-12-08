namespace Backend.Domain.Tenants;

/// <summary>The estimated cost of the models, in US dollars, a member of a tenant spent in a calendar month in UTC.</summary>
public sealed class MemberMonthlyUsage
{
    private MemberMonthlyUsage()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid MembershipId { get; private set; }

    /// <summary>The first day of the month.</summary>
    public DateOnly Month { get; private set; }

    /// <summary>The estimated cost spent in the month, steps still running included.</summary>
    public decimal CostUsd { get; private set; }
}
