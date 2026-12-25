using Domain.Shared.Layer.Constants;
using Hangfire;
using OrderFlow.Application.Contracts.Catalog;

namespace OrderFlow.Application.Jobs;

/// <summary>The background jobs of the stock. Thin, as a controller is: one call, no logic (golden rule 12).</summary>
/// <param name="stock">The use cases.</param>
public sealed class StockJobs(IStockAppService stock)
{
    /// <summary>Releases the stock of the orders that were not paid in time (ADR-0001).</summary>
    /// <param name="cancellationToken">Cancelled by Hangfire when the host stops.</param>
    [Queue(HangfireQueues.Default)]
    public Task ReleaseExpiredReservationsAsync(CancellationToken cancellationToken) => stock.ReleaseExpiredReservationsAsync(cancellationToken);
}
