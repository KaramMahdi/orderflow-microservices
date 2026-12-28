using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Orders.Dtos;

/// <summary>The input of an order list: the page and the sorting. Newest first unless the caller asks otherwise.</summary>
public class GetMyOrdersDto : PagedRequestDto
{
    /// <summary>The column to sort by.</summary>
    public OrderSortField SortBy { get; init; } = OrderSortField.CreationTime;

    /// <summary>True for the highest value first.</summary>
    public bool SortDescending { get; init; } = true;
}
