using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>The input of the administration list of orders: the filters, the page and the sorting.</summary>
public sealed class GetOrdersDto : GetMyOrdersDto
{
    /// <summary>Only the orders in this status; null for every status.</summary>
    public OrderStatus? Status { get; init; }

    /// <summary>Only the orders of this customer; null for every customer.</summary>
    public Guid? CustomerId { get; init; }
}
