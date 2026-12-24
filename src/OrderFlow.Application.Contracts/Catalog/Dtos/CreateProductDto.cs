using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of a new product.</summary>
public sealed class CreateProductDto
{
    /// <summary>The SKU, unique among products: letters, digits, '-' and '_'.</summary>
    public string? Sku { get; init; }

    /// <summary>The name.</summary>
    public string? Name { get; init; }

    /// <summary>The category.</summary>
    public Guid CategoryId { get; init; }

    /// <summary>The prices, at most one per currency. They can also be set later.</summary>
    public IReadOnlyList<MoneyDto>? Prices { get; init; }
}
