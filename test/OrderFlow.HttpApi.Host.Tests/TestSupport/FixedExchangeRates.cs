using OrderFlow.Application.Catalog;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>A provider of exchange rates that always answers the same.</summary>
internal sealed class FixedExchangeRates : IExchangeRateProvider
{
    public Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(string baseCurrency, IReadOnlyCollection<string> currencies, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<string, decimal>>(currencies.ToDictionary(currency => currency, _ => 2m));
}
