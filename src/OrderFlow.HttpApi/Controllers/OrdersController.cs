using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.HttpApi.Constants;

namespace OrderFlow.HttpApi.Controllers;

/// <summary>Orders. A customer sees only the own ones.</summary>
/// <param name="orderAppService">The orders.</param>
[ApiController]
[Route(ApiRoutes.Orders.Root)]
public sealed class OrdersController(IOrderAppService orderAppService) : ControllerBase
{
    /// <summary>Places an order for the signed-in customer. Rate limited per user (ADR-0002).</summary>
    /// <param name="input">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost]
    [EndpointName(OperationIds.CreateOrder)]
    [Authorize(PolicyNames.OrdersOwn)]
    [EnableRateLimiting(RateLimitPolicies.CreateOrder)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderDto>> CreateAsync(CreateOrderDto input, CancellationToken cancellationToken)
    {
        var result = await orderAppService.CreateAsync(input, cancellationToken);

        return CreatedAtAction(nameof(GetMineAsync), new { id = result.Id }, result);
    }

    /// <summary>Returns a page of the orders of the signed-in customer.</summary>
    /// <param name="input">The page and the sorting.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Orders.Mine)]
    [EndpointName(OperationIds.GetMyOrders)]
    [Authorize(PolicyNames.OrdersOwn)]
    public async Task<ActionResult<PagedResultDto<OrderListItemDto>>> GetMyListAsync([FromQuery] GetMyOrdersDto input, CancellationToken cancellationToken) =>
        await orderAppService.GetMyListAsync(input, cancellationToken);

    /// <summary>Returns an order of the signed-in customer.</summary>
    /// <param name="id">The order id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Orders.MineItem)]
    [EndpointName(OperationIds.GetMyOrder)]
    [Authorize(PolicyNames.OrdersOwn)]
    public async Task<ActionResult<OrderDto>> GetMineAsync(Guid id, CancellationToken cancellationToken) =>
        await orderAppService.GetMineAsync(id, cancellationToken);

    /// <summary>Returns a page of all orders.</summary>
    /// <param name="input">The filters, the page and the sorting.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet]
    [EndpointName(OperationIds.GetOrders)]
    [Authorize(PolicyNames.OrdersManage)]
    public async Task<ActionResult<PagedResultDto<OrderListItemAdminDto>>> GetListAsync([FromQuery] GetOrdersDto input, CancellationToken cancellationToken) =>
        await orderAppService.GetListAsync(input, cancellationToken);

    /// <summary>Returns any order.</summary>
    /// <param name="id">The order id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Orders.Item)]
    [EndpointName(OperationIds.GetOrder)]
    [Authorize(PolicyNames.OrdersManage)]
    public async Task<ActionResult<OrderAdminDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await orderAppService.GetAsync(id, cancellationToken);

    /// <summary>Returns any order by its business number.</summary>
    /// <param name="orderNumber">The order number.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Orders.ByNumber)]
    [EndpointName(OperationIds.GetOrderByNumber)]
    [Authorize(PolicyNames.OrdersManage)]
    public async Task<ActionResult<OrderAdminDto>> GetByNumberAsync(string orderNumber, CancellationToken cancellationToken) =>
        await orderAppService.GetByNumberAsync(orderNumber, cancellationToken);
}
