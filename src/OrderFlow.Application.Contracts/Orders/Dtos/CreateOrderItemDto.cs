namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>One product of a new order. The price is read from the catalog, never sent.</summary>
public sealed class CreateOrderItemDto
{
    /// <summary>The product.</summary>
    public Guid ProductId { get; init; }

    /// <summary>The quantity, above zero.</summary>
    public int Quantity { get; init; }
}
