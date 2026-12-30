namespace OrderFlow.Application.Catalog;

/// <summary>The source of the exchange rates, in our own terms. Catalog.Infrastructure implements it (ADR-0044).</summary>
public interface IExchangeRateProvider
{
    /// <summary>
    /// Returns how much of each currency one unit of the base is worth, by currency code. A currency that the provider does not know
    /// is missing. Without an answer the call throws.
    /// </summary>
    /// <param name="baseCurrency">The base currency.</param>
    /// <param name="currencies">The other currencies.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(
        string baseCurrency,
        IReadOnlyCollection<string> currencies,
        CancellationToken cancellationToken = default);
}
