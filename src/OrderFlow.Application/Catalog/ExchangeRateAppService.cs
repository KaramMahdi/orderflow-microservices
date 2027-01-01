using Domain.Shared.Layer.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Logging;
using OrderFlow.Domain.Catalog;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of the exchange rates.</summary>
public sealed class ExchangeRateAppService(
    IExchangeRateProvider provider,
    IExchangeRateRepository exchangeRateRepository,
    IUnitOfWork unitOfWork,
    IOptions<CurrencyOptions> currencyOptions,
    TimeProvider timeProvider,
    ILogger<ExchangeRateAppService> logger) : IExchangeRateAppService
{
    /// <inheritdoc />
    public async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        var baseCurrency = currencyOptions.Value.Default;
        var currencies = currencyOptions.Value.Supported.Where(currency => currency != baseCurrency).ToList();

        if (currencies.Count == 0)
        {
            return;
        }

        logger.UpdatingExchangeRates(baseCurrency, currencies.Count);

        var rates = await provider.GetRatesAsync(baseCurrency, currencies, cancellationToken).ConfigureAwait(false);
        var stored = (await exchangeRateRepository.ListByBaseAsync(baseCurrency, cancellationToken).ConfigureAwait(false)).ToDictionary(rate => rate.Currency);
        var now = timeProvider.GetLocalNow().DateTime;
        var updated = 0;

        foreach (var currency in currencies)
        {
            // The others are still right. This one keeps its last rate until that is too old.
            if (!rates.TryGetValue(currency, out var rate) || !ExchangeRate.IsValid(rate))
            {
                logger.ExchangeRateNotUsable(baseCurrency, currency);
                continue;
            }

            if (stored.TryGetValue(currency, out var existing))
            {
                existing.Update(rate, now);
            }
            else
            {
                await exchangeRateRepository.InsertAsync(ExchangeRate.Create(baseCurrency, currency, rate, now), cancellationToken).ConfigureAwait(false);
            }

            updated++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.ExchangeRatesUpdated(baseCurrency, updated);
    }
}
