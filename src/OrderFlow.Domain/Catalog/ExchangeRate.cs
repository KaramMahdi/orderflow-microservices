using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// How much of a currency one unit of the base currency is worth, as the provider said it last (glossary, ADR-0044). One row for
/// each pair, which every update replaces. An order keeps the rate that it used.
/// </summary>
public sealed class ExchangeRate : AggregateRoot
{
    /// <summary>The total number of digits of a stored rate.</summary>
    public const int Precision = 18;

    /// <summary>The decimal places of a rate. More are rounded.</summary>
    public const int DecimalPlaces = 8;

    /// <summary>A rate above it is a mistake of the provider.</summary>
    public const decimal MaxRate = 1_000_000_000m;

    private ExchangeRate(Guid id, string baseCurrency, string currency, decimal rate, DateTime retrievedAt)
        : base(id)
    {
        BaseCurrency = baseCurrency;
        Currency = currency;
        Rate = rate;
        RetrievedAt = retrievedAt;
    }

    /// <summary>The currency that is worth <see cref="Rate"/>.</summary>
    public string BaseCurrency { get; private set; }

    /// <summary>The currency of the rate.</summary>
    public string Currency { get; private set; }

    /// <summary>The amount in <see cref="Currency"/> for one unit of <see cref="BaseCurrency"/>.</summary>
    public decimal Rate { get; private set; }

    /// <summary>When the provider gave the rate (server local time, ADR-0004).</summary>
    public DateTime RetrievedAt { get; private set; }

    /// <summary>Creates the rate of a pair that has none.</summary>
    /// <param name="baseCurrency">The base currency.</param>
    /// <param name="currency">The other currency.</param>
    /// <param name="rate">The rate, see <see cref="IsValid"/>.</param>
    /// <param name="retrievedAt">When the provider gave it.</param>
    public static ExchangeRate Create(string baseCurrency, string currency, decimal rate, DateTime retrievedAt) =>
        new(Guid.CreateVersion7(), Money.NormalizeCurrency(baseCurrency), Money.NormalizeCurrency(currency), Validate(rate), retrievedAt);

    /// <summary>Replaces the rate.</summary>
    /// <param name="rate">The new rate, see <see cref="IsValid"/>.</param>
    /// <param name="retrievedAt">When the provider gave it.</param>
    public void Update(decimal rate, DateTime retrievedAt)
    {
        Rate = Validate(rate);
        RetrievedAt = retrievedAt;
    }

    /// <summary>Returns true for a rate that can be stored: above zero after the rounding, and not above <see cref="MaxRate"/>.</summary>
    /// <param name="rate">The rate.</param>
    public static bool IsValid(decimal rate) => rate <= MaxRate && Round(rate) > 0;

    /// <summary>Rounds a rate to <see cref="DecimalPlaces"/>.</summary>
    /// <param name="rate">The rate.</param>
    public static decimal Round(decimal rate) => Math.Round(rate, DecimalPlaces, MidpointRounding.AwayFromZero);

    private static decimal Validate(decimal rate) =>
        IsValid(rate) ? Round(rate) : throw new ErrorException(ErrorCode.ValidationFailed, CatalogMessageKeys.ExchangeRateNotValid, rate);
}
