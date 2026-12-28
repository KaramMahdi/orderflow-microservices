using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Orders.Dtos;

namespace OrderFlow.Application.Contracts.Orders;

/// <summary>
/// The use cases of orders. A customer reads only their own orders; another order answers as if it did not exist.
/// </summary>
public interface IOrderAppService
{
    /// <summary>Places an order for the signed-in customer and reserves its stock, in one transaction (ADR-0001).</summary>
    /// <param name="input">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<OrderDto> CreateAsync(CreateOrderDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns an order of the signed-in customer.</summary>
    /// <param name="id">The order id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<OrderDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the orders of the signed-in customer.</summary>
    /// <param name="input">The page and the sorting.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<OrderListItemDto>> GetMyListAsync(GetMyOrdersDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns any order. Administration only.</summary>
    /// <param name="id">The order id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<OrderAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns any order by its business number. Administration only.</summary>
    /// <param name="orderNumber">The order number.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<OrderAdminDto> GetByNumberAsync(string? orderNumber, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of all orders. Administration only.</summary>
    /// <param name="input">The filters, the page and the sorting.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<OrderListItemAdminDto>> GetListAsync(GetOrdersDto input, CancellationToken cancellationToken = default);
}
