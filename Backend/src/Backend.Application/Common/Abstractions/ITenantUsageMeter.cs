using Backend.Application.Llm;
using Backend.Domain.Common;

namespace Backend.Application.Common.Abstractions;

/// <summary>
/// Counts the estimated cost of the models the active tenant, and the current user in it, spend in each calendar month,
/// within the usage limits of both.
/// </summary>
public interface ITenantUsageMeter
{
    /// <summary>Tells whether the active tenant and the current user have not reached their usage limits in the current month.</summary>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>Success when neither spent their limit; otherwise the error of the limit reached, the tenant's first.</returns>
    public Task<Result> CheckRemainingAsync(CancellationToken cancellationToken);

    /// <summary>Adds a cost to the current month of the active tenant and of the current user, only when both stay within their limits.</summary>
    /// <param name="costUsd">The largest cost the operation can have, in US dollars.</param>
    /// <param name="cancellationToken">Cancels the reservation.</param>
    /// <returns>The reservation; otherwise the error of the limit the cost would exceed, the tenant's first.</returns>
    public Task<Result<TenantUsageReservation>> TryReserveAsync(decimal costUsd, CancellationToken cancellationToken);

    /// <summary>Replaces the reserved cost with the cost the operation really had, whatever the usage limits.</summary>
    /// <param name="reservation">The reservation.</param>
    /// <param name="costUsd">The real cost, in US dollars; zero when the operation consumed nothing.</param>
    /// <param name="cancellationToken">Cancels the settlement.</param>
    /// <returns>A task completed once the cost is counted.</returns>
    public Task SettleAsync(TenantUsageReservation reservation, decimal costUsd, CancellationToken cancellationToken);
}
