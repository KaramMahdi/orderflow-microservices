using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Domain.Catalog;

/// <summary>The price of a product in the currency that somebody asked for (ADR-0044).</summary>
/// <param name="Price">The price.</param>
/// <param name="ConvertedFrom">The price it was converted from, null for a price that the product has itself.</param>
/// <param name="ExchangeRate">The rate of the conversion, null without one.</param>
public sealed record PriceQuote(Money Price, Money? ConvertedFrom = null, decimal? ExchangeRate = null);
