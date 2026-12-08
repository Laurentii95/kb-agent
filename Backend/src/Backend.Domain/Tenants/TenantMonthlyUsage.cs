namespace Backend.Domain.Tenants;

/// <summary>The estimated cost of the models, in US dollars, a tenant spent in a calendar month in UTC.</summary>
public sealed class TenantMonthlyUsage
{
    private TenantMonthlyUsage()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    /// <summary>The first day of the month.</summary>
    public DateOnly Month { get; private set; }

    /// <summary>The estimated cost spent in the month, steps still running included.</summary>
    public decimal CostUsd { get; private set; }

    /// <summary>Returns the calendar month, in UTC, an instant belongs to.</summary>
    /// <param name="instant">The instant.</param>
    /// <returns>The first day of the month.</returns>
    public static DateOnly MonthOf(DateTimeOffset instant)
    {
        var utc = instant.ToUniversalTime();
        return new DateOnly(utc.Year, utc.Month, 1);
    }
}
