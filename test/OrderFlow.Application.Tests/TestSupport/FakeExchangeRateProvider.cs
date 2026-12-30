using OrderFlow.Application.Catalog;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>A provider of exchange rates in memory. It knows the rates that the test gives it.</summary>
internal sealed class FakeExchangeRateProvider : IExchangeRateProvider
{
    public Dictionary<string, decimal> Rates { get; } = [];

    /// <summary>What the provider was asked for.</summary>
    public List<(string BaseCurrency, string Currencies)> Requests { get; } = [];

    public Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(string baseCurrency, IReadOnlyCollection<string> currencies, CancellationToken cancellationToken = default)
    {
        Requests.Add((baseCurrency, string.Join(',', currencies)));

        return Task.FromResult<IReadOnlyDictionary<string, decimal>>(new Dictionary<string, decimal>(Rates));
    }
}
