namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The price of a product in one currency.</summary>
public sealed class ProductPriceDto
{
    /// <summary>The amount.</summary>
    public required decimal Amount { get; init; }

    /// <summary>The currency code (ISO 4217).</summary>
    public required string Currency { get; init; }

    /// <summary>True for a price that the product does not have itself: it is converted with the exchange rate of now, and changes with it.</summary>
    public required bool IsConverted { get; init; }
}
