using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>One row of "my orders".</summary>
public sealed class OrderListItemDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The business number.</summary>
    public required string OrderNumber { get; init; }

    /// <summary>When the order was placed, in server local time (ADR-0004).</summary>
    public DateTime? PlacedAt { get; init; }

    /// <summary>The status.</summary>
    public OrderStatus Status { get; init; }

    /// <summary>The currency of the order.</summary>
    public required string Currency { get; init; }

    /// <summary>The sum of the items.</summary>
    public decimal TotalAmount { get; init; }
}
