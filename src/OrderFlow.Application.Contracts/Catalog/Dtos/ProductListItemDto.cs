using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>One row of the product list or of the product search.</summary>
public sealed class ProductListItemDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The SKU.</summary>
    public required string Sku { get; init; }

    /// <summary>The name as written.</summary>
    public required string Name { get; init; }

    /// <summary>The file record of the image, null when there is none.</summary>
    public Guid? ImageFileId { get; init; }

    /// <summary>The prices, one per currency, sorted by currency.</summary>
    public required IReadOnlyList<MoneyDto> Prices { get; init; }
}
