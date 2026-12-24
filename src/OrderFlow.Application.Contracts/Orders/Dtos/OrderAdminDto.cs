using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>An order with its customer, source and audit columns, for the administration.</summary>
public sealed class OrderAdminDto : FullAuditedDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The business number.</summary>
    public required string OrderNumber { get; init; }

    /// <summary>The customer.</summary>
    public Guid CustomerId { get; init; }

    /// <summary>The status.</summary>
    public OrderStatus Status { get; init; }

    /// <summary>The currency of the order.</summary>
    public required string Currency { get; init; }

    /// <summary>The sum of the items.</summary>
    public decimal TotalAmount { get; init; }

    /// <summary>Where the request came from (ADR-0013).</summary>
    public RequestSource Source { get; init; }

    /// <summary>The delivery address.</summary>
    public required AddressDto DeliveryAddress { get; init; }

    /// <summary>The product lines.</summary>
    public required IReadOnlyList<OrderItemDto> Items { get; init; }
}
