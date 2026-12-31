namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>One product line of an order, in the currency of the order.</summary>
public sealed class OrderItemDto
{
    /// <summary>The product.</summary>
    public Guid ProductId { get; init; }

    /// <summary>The name of the product as it is now, not as it was when the order was placed (ADR-0040). Null when Catalog does not know it.</summary>
    public string? ProductName { get; set; }

    /// <summary>The quantity.</summary>
    public int Quantity { get; init; }

    /// <summary>The price of one unit at order time.</summary>
    public decimal UnitPriceAmount { get; init; }

    /// <summary>The unit price times the quantity.</summary>
    public decimal LineTotalAmount { get; init; }
}
