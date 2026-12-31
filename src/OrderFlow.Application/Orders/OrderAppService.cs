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
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Orders.Specifications;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Orders;

/// <summary>The use cases of orders.</summary>
public sealed class OrderAppService(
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
        logger.CreatingOrder(customerId, input.Items!.Count);

        var lines = await orderLineReader.ReadAsync(input.Items, input.Currency, cancellationToken).ConfigureAwait(false);
        var address = InputCheck.ToAddress(input.DeliveryAddress, OrdersFieldKeys.DeliveryAddress);
        var order = await orderManager.PlaceAsync(customerId, input.Currency, address, requestContext.Source, lines, cancellationToken).ConfigureAwait(false);

        // Before the order is saved: an error of this query must not hide an order that exists.
        var productNames = await orderLineReader.ReadNamesAsync([.. order.Items.Select(item => item.ProductId)], cancellationToken).ConfigureAwait(false);

        // Confirmed means the stock of every product is reserved. The order, its reservations and the counters are
        // saved together: when one product cannot be reserved, nothing is saved (ADR-0001). The order has its number
        // already: inside the transaction, the counter of the numbers would make every other order wait.
        await unitOfWork.ExecuteInTransactionAsync(
            async () =>
            {
                await stockManager.ReserveForOrderAsync(order.Id, order.Items.ToDictionary(item => item.ProductId, item => item.Quantity), cancellationToken).ConfigureAwait(false);
                order.Confirm();
                await orderRepository.InsertAsync(order, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
        logger.OrderCreated(order.Id, order.OrderNumber, customerId, order.TotalAmount, order.Currency);

        var result = mapper.Map<OrderDto>(order);
        NameProducts(result.Items, productNames);

        return result;
    }

    /// <inheritdoc />
    public async Task<OrderDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = (await QueryMineAsync(cancellationToken).ConfigureAwait(false)).Where(order => order.Id == id);

        return await ReadAsync<OrderDto>(query, result => result.Items, id.ToString(), nameof(GetMineAsync), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Index: <see cref="Domain.Shared.Persistence.IndexNames.Orders.ByCustomerCreated"/>. It holds the sorting by time. By
    /// order number, SQL Server sorts the orders of the one customer.
    /// </remarks>
    public async Task<PagedResultDto<OrderListItemDto>> GetMyListAsync(GetMyOrdersDto input, CancellationToken cancellationToken = default)
    {
        myListValidator.Validate(input);

        var query = await QueryMineAsync(cancellationToken).ConfigureAwait(false);

        return await ListAsync<OrderListItemDto>(query, input, nameof(GetMyListAsync), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<OrderAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        ReadAsync<OrderAdminDto>(orderRepository.GetQueryable().Where(order => order.Id == id), result => result.Items, id.ToString(), nameof(GetAsync), cancellationToken);

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Orders.UniqueOrderNumber"/>.</remarks>
    public Task<OrderAdminDto> GetByNumberAsync(string? orderNumber, CancellationToken cancellationToken = default)
    {
        var number = Check.Text(orderNumber, OrdersFieldKeys.OrderNumber, OrderConstants.OrderNumberMaxLength, OrdersMessageKeys.FieldRequired, OrdersMessageKeys.FieldTooLong);
        var query = orderRepository.GetQueryable().Where(new OrderByNumberSpecification(number).ToExpression());

        return ReadAsync<OrderAdminDto>(query, result => result.Items, number, nameof(GetByNumberAsync), cancellationToken);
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

        return ListAsync<OrderListItemAdminDto>(query, input, nameof(GetListAsync), cancellationToken);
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

    /// <summary>One order, and one more query for the names of all its products.</summary>
    private async Task<TDto> ReadAsync<TDto>(
        IQueryable<Order> query,
        Func<TDto, IReadOnlyList<OrderItemDto>> itemsOf,
        string key,
        string useCase,
        CancellationToken cancellationToken)
        where TDto : class
    {
        logger.ReadingOrder(useCase, key);

        var order = await queryableExecuter.FirstOrDefaultAsync(query.ProjectToType<TDto>(mapper.Config), cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, OrdersMessageKeys.OrderNotFound, key);
        var items = itemsOf(order);
        NameProducts(items, await orderLineReader.ReadNamesAsync([.. items.Select(item => item.ProductId)], cancellationToken).ConfigureAwait(false));
        logger.OrderRead(useCase, key);

        return order;
    }

    private static void NameProducts(IReadOnlyList<OrderItemDto> items, IReadOnlyDictionary<Guid, string> productNames)
    {
        foreach (var item in items)
        {
            item.ProductName = productNames.GetValueOrDefault(item.ProductId);
        }
    }

    private async Task<PagedResultDto<TDto>> ListAsync<TDto>(IQueryable<Order> query, GetMyOrdersDto input, string useCase, CancellationToken cancellationToken)
    {
        logger.ListingOrders(useCase);

        var page = await pagedQueryReader.ReadAsync<Order, TDto>(Sort(query, input), input, cancellationToken).ConfigureAwait(false);
        logger.OrdersListed(useCase, page.Items.Count, page.TotalCount);

        return page;
    }
}
