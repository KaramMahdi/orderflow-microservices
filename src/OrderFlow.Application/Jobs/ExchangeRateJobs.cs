using Domain.Shared.Layer.Constants;
using Hangfire;
using OrderFlow.Application.Contracts.Catalog;

namespace OrderFlow.Application.Jobs;

/// <summary>The background jobs of the exchange rates. Thin, as a controller is: one call, no logic (golden rule 12).</summary>
/// <param name="exchangeRates">The use cases.</param>
public sealed class ExchangeRateJobs(IExchangeRateAppService exchangeRates)
{
    /// <summary>Stores the rates of today (ADR-0044).</summary>
    /// <param name="cancellationToken">Cancelled by Hangfire when the host stops.</param>
    [Queue(HangfireQueues.Default)]
    public Task UpdateAsync(CancellationToken cancellationToken) => exchangeRates.UpdateAsync(cancellationToken);
}
