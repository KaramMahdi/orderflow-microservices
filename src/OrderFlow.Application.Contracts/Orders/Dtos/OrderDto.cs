using Domain.Shared.Layer.Dtos;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>An order, as its customer sees it.</summary>
public sealed class OrderDto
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

    /// <summary>The delivery address.</summary>
    public required AddressDto DeliveryAddress { get; init; }

    /// <summary>The product lines.</summary>
    public required IReadOnlyList<OrderItemDto> Items { get; init; }
}
