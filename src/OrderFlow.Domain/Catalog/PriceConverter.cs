using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// Finds the price of a product in any currency: the price that the product has, or else one converted with today's rates (ADR-0044).
/// The product list and a new order both ask it, so a customer pays by the rule by which the price was shown.
/// </summary>
/// <param name="sourceOrder">Which price is converted when a product has several: the first of these currencies.</param>
/// <param name="ratesByCurrency">How much of each currency one unit of the same base is worth. The base itself is 1.</param>
public sealed class PriceConverter(IReadOnlyList<string> sourceOrder, IReadOnlyDictionary<string, decimal> ratesByCurrency)
{
    /// <summary>The converted price of a product that is worth less than half a cent in the other currency (Karam, ADR-0044).</summary>
    public const decimal PriceInsteadOfZero = 1m;

    /// <summary>Returns the price in the currency, or null when there is no price and no rate to convert one.</summary>
    /// <param name="prices">The prices of the product, one for each currency.</param>
    /// <param name="currency">The currency code, in upper case.</param>
    public PriceQuote? Find(IReadOnlyCollection<Money> prices, string currency)
    {
        ArgumentNullException.ThrowIfNull(prices);

        return FindIn(prices, currency) is { } price
            ? new PriceQuote(price)
            : sourceOrder.Select(source => Convert(FindIn(prices, source), currency)).FirstOrDefault(quote => quote is not null);
    }

    private PriceQuote? Convert(Money? price, string currency)
    {
        if (price is null || !ratesByCurrency.TryGetValue(price.Currency, out var from) || !ratesByCurrency.TryGetValue(currency, out var to))
        {
            return null;
        }

        var rate = ExchangeRate.Round(to / from);

        if (!ExchangeRate.IsValid(rate) || !price.TryConvert(currency, rate, out var converted))
        {
            return null;
        }

        // Only a price that somebody has set to zero is free, never one that the rounding made zero.
        var isRoundedToZero = converted.Amount == 0 && price.Amount > 0;

        return new PriceQuote(isRoundedToZero ? Money.Create(PriceInsteadOfZero, currency) : converted, price, rate);
    }

    private static Money? FindIn(IReadOnlyCollection<Money> prices, string currency) =>
        prices.FirstOrDefault(price => string.Equals(price.Currency, currency, StringComparison.Ordinal));
}
