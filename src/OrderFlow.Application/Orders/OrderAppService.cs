using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Customers;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Orders.Specifications;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Orders;

/// <summary>The use cases of orders.</summary>
public sealed partial class OrderAppService(
    OrderManager orderManager,
    StockManager stockManager,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IRequestContext requestContext,
    CurrentCustomerReader currentCustomerReader,
    OrderLineReader orderLineReader,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<CreateOrderDto> createValidator,
    IInputValidator<GetMyOrdersDto> myListValidator,
    IInputValidator<GetOrdersDto> listValidator,
    ILogger<OrderAppService> logger) : IOrderAppService
{
    /// <inheritdoc />
    public async Task<OrderDto> CreateAsync(CreateOrderDto input, CancellationToken cancellationToken = default)
    {
        createValidator.Validate(input);

        var customerId = await currentCustomerReader.GetIdAsync(cancellationToken).ConfigureAwait(false);
        LogCreating(logger, customerId, input.Items!.Count);

        var lines = await orderLineReader.ReadAsync(input.Items, input.Currency, cancellationToken).ConfigureAwait(false);
        var address = InputCheck.ToAddress(input.DeliveryAddress, nameof(input.DeliveryAddress));
        var order = await orderManager.PlaceAsync(customerId, input.Currency, address, requestContext.Source, lines, cancellationToken).ConfigureAwait(false);

        // Confirmed means the stock of every product is reserved. The order, its reservations and the counters are
        // saved together: when one product cannot be reserved, nothing is saved (ADR-0001).
        // TODO(Milestone 12): reserve with the conditional UPDATE. Until then two concurrent orders can oversell.
        await stockManager.ReserveForOrderAsync(order.Id, order.Items.ToDictionary(item => item.ProductId, item => item.Quantity), cancellationToken).ConfigureAwait(false);
        order.Confirm();

        await orderRepository.InsertAsync(order, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogCreated(logger, order.Id, order.OrderNumber, customerId, order.TotalAmount, order.Currency, order.Source);

        return mapper.Map<OrderDto>(order);
    }

    /// <inheritdoc />
    public async Task<OrderDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = (await QueryMineAsync(cancellationToken).ConfigureAwait(false)).Where(order => order.Id == id);

        return await ReadAsync<OrderDto>(query, id, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Orders.ByCustomerCreated"/>, for both sortings.</remarks>
    public async Task<PagedResultDto<OrderListItemDto>> GetMyListAsync(GetMyOrdersDto input, CancellationToken cancellationToken = default)
    {
        myListValidator.Validate(input);

        var query = await QueryMineAsync(cancellationToken).ConfigureAwait(false);

        return await pagedQueryReader.ReadAsync<Order, OrderListItemDto>(Sort(query, input), input, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<OrderAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        ReadAsync<OrderAdminDto>(orderRepository.GetQueryable().Where(order => order.Id == id), id, cancellationToken);

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Orders.UniqueOrderNumber"/>.</remarks>
    public Task<OrderAdminDto> GetByNumberAsync(string? orderNumber, CancellationToken cancellationToken = default)
    {
        var number = Check.Text(orderNumber, nameof(orderNumber), OrderConstants.OrderNumberMaxLength, OrdersMessageKeys.FieldRequired, OrdersMessageKeys.FieldTooLong);
        var query = orderRepository.GetQueryable().Where(new OrderByNumberSpecification(number).ToExpression());

        return ReadAsync<OrderAdminDto>(query, number, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Indexes: <see cref="Domain.Shared.Persistence.IndexNames.Orders.ByCustomerCreated"/> with a customer,
    /// <see cref="Domain.Shared.Persistence.IndexNames.Orders.OpenByStatusCreated"/> with an open status,
    /// <see cref="Domain.Shared.Persistence.IndexNames.Orders.ByCreated"/> and
    /// <see cref="Domain.Shared.Persistence.IndexNames.Orders.UniqueOrderNumber"/> for the sorting of the rest.
    /// </remarks>
    public Task<PagedResultDto<OrderListItemAdminDto>> GetListAsync(GetOrdersDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        var query = orderRepository.GetQueryable();

        if (input.CustomerId is { } customerId)
        {
            query = query.Where(new OrdersOfCustomerSpecification(customerId).ToExpression());
        }

        if (input.Status is { } status)
        {
            query = query.Where(new OrdersInStatusSpecification(status).ToExpression());
        }

        return pagedQueryReader.ReadAsync<Order, OrderListItemAdminDto>(Sort(query, input), input, cancellationToken);
    }

    /// <summary>The id makes the order unique. It runs against the time, as the rows of a descending index do.</summary>
    private static IOrderedQueryable<Order> Sort(IQueryable<Order> query, GetMyOrdersDto input) => (input.SortBy, input.SortDescending) switch
    {
        (OrderSortField.OrderNumber, true) => query.OrderByDescending(order => order.OrderNumber),
        (OrderSortField.OrderNumber, false) => query.OrderBy(order => order.OrderNumber),
        (_, true) => query.OrderByDescending(order => order.CreationTime).ThenBy(order => order.Id),
        (_, false) => query.OrderBy(order => order.CreationTime).ThenByDescending(order => order.Id),
    };

    private async Task<IQueryable<Order>> QueryMineAsync(CancellationToken cancellationToken)
    {
        var customerId = await currentCustomerReader.GetIdAsync(cancellationToken).ConfigureAwait(false);

        return orderRepository.GetQueryable().Where(new OrdersOfCustomerSpecification(customerId).ToExpression());
    }

    private async Task<TDto> ReadAsync<TDto>(IQueryable<Order> query, object key, CancellationToken cancellationToken)
        where TDto : class =>
        await queryableExecuter.FirstOrDefaultAsync(query.ProjectToType<TDto>(mapper.Config), cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, OrdersMessageKeys.OrderNotFound, key);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Creating an order of {ItemCount} items for customer {CustomerId}")]
    private static partial void LogCreating(ILogger logger, Guid customerId, int itemCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} ({OrderNumber}) created and confirmed for customer {CustomerId}: {TotalAmount} {Currency}, source {Source}")]
    private static partial void LogCreated(ILogger logger, Guid orderId, string orderNumber, Guid customerId, decimal totalAmount, string currency, RequestSource source);
}
