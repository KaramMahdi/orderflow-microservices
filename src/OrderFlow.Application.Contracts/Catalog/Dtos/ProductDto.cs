namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>A product.</summary>
public sealed record ProductDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The SKU.</summary>
    public required string Sku { get; init; }

    /// <summary>The name as written.</summary>
    public required string Name { get; init; }

    /// <summary>The category.</summary>
    public Guid CategoryId { get; init; }

    /// <summary>True while the product is listed and can be ordered.</summary>
    public bool IsActive { get; init; }

    /// <summary>The file record of the image, null when there is none.</summary>
    public Guid? ImageFileId { get; init; }

    /// <summary>
    /// The prices, one per currency, sorted by currency. A supported currency without a price of its own has a converted one, unless there
    /// is no exchange rate.
    /// </summary>
    public required IReadOnlyList<ProductPriceDto> Prices { get; init; }
}
