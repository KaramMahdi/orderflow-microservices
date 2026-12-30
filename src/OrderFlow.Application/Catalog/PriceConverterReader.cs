using Domain.Shared.Layer.Repositories;
using Microsoft.Extensions.Options;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;

namespace OrderFlow.Application.Catalog;

/// <summary>Makes a <see cref="PriceConverter"/> with the stored rates that are not too old (ADR-0044).</summary>
/// <param name="exchangeRateRepository">The rates.</param>
/// <param name="queryableExecuter">Executes the query.</param>
/// <param name="currencyOptions">The currencies: the default one is the base, and the first that a price is converted from.</param>
/// <param name="exchangeRateOptions">How old a rate may be.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class PriceConverterReader(
    IExchangeRateRepository exchangeRateRepository,
    IAsyncQueryableExecuter queryableExecuter,
    IOptions<CurrencyOptions> currencyOptions,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    TimeProvider timeProvider)
{
    /// <summary>Reads the rates. Without any, the converter finds only the prices that a product has.</summary>
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.ExchangeRates.UniqueBaseCurrency"/>.</remarks>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<PriceConverter> ReadAsync(CancellationToken cancellationToken = default)
    {
        var currencies = currencyOptions.Value;
        var retrievedAfter = timeProvider.GetLocalNow().DateTime - exchangeRateOptions.Value.MaxAge;
        var query = exchangeRateRepository.GetQueryable()
            .Where(new UsableExchangeRatesSpecification(currencies.Default, retrievedAfter).ToExpression())
            .Select(rate => new { rate.Currency, rate.Rate });

        var rates = (await queryableExecuter.ToListAsync(query, cancellationToken).ConfigureAwait(false))
            .ToDictionary(rate => rate.Currency, rate => rate.Rate, StringComparer.Ordinal);
        rates[currencies.Default] = 1;

        return new PriceConverter([currencies.Default, .. currencies.Supported], rates);
    }
}
