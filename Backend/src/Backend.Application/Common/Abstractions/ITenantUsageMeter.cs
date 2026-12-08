using Backend.Application.Llm;

namespace Backend.Application.Common.Abstractions;

/// <summary>Counts the estimated cost of the models the active tenant spends in each calendar month, within its usage limit.</summary>
public interface ITenantUsageMeter
{
    /// <summary>Tells whether the active tenant has not reached its usage limit in the current month.</summary>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>Whether the tenant has no limit, or spent less than it in the current month.</returns>
    public Task<bool> HasRemainingAsync(CancellationToken cancellationToken);

    /// <summary>Adds a cost to the current month of the active tenant, only when the month stays within the usage limit.</summary>
    /// <param name="costUsd">The largest cost the operation can have, in US dollars.</param>
    /// <param name="cancellationToken">Cancels the reservation.</param>
    /// <returns>The reservation, or <see langword="null"/> when the cost would exceed the usage limit.</returns>
    public Task<TenantUsageReservation?> TryReserveAsync(decimal costUsd, CancellationToken cancellationToken);

    /// <summary>Replaces the reserved cost with the cost the operation really had, whatever the usage limit.</summary>
    /// <param name="reservation">The reservation.</param>
    /// <param name="costUsd">The real cost, in US dollars; zero when the operation consumed nothing.</param>
    /// <param name="cancellationToken">Cancels the settlement.</param>
    /// <returns>A task completed once the cost is counted.</returns>
    public Task SettleAsync(TenantUsageReservation reservation, decimal costUsd, CancellationToken cancellationToken);
}
