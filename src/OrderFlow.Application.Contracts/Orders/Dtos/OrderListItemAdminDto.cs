using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>One row of the administration list of orders, with its audit columns.</summary>
public sealed class OrderListItemAdminDto : FullAuditedDto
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
}
