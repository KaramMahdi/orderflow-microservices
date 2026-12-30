namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>One row of the product list or of the product search.</summary>
public sealed record ProductListItemDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The SKU.</summary>
    public required string Sku { get; init; }

    /// <summary>The name as written.</summary>
    public required string Name { get; init; }

    /// <summary>The file record of the image, null when there is none.</summary>
    public Guid? ImageFileId { get; init; }

    /// <summary>
    /// The prices, one per currency, sorted by currency. A supported currency without a price of its own has a converted one, unless there
    /// is no exchange rate.
    /// </summary>
    public required IReadOnlyList<ProductPriceDto> Prices { get; init; }

    /// <summary>How many can be ordered now: on hand minus reserved. 0 for a product without a stock record.</summary>
    public required int Available { get; init; }
}
