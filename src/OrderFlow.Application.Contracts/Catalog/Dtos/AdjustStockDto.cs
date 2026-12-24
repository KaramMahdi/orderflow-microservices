namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of a stock count or a delivery.</summary>
public sealed class AdjustStockDto
{
    /// <summary>The new quantity on hand, not below the reserved quantity.</summary>
    public int OnHand { get; init; }
}
