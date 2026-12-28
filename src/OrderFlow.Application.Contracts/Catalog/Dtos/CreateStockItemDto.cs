namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of the first stock record of a product.</summary>
public sealed class CreateStockItemDto
{
    /// <summary>The product.</summary>
    public Guid ProductId { get; init; }

    /// <summary>The quantity on hand, not negative.</summary>
    public int OnHand { get; init; }
}
