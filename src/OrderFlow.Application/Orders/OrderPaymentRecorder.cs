using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Application.Customers;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Orders.Specifications;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Orders;

/// <summary>What Payments needs from Orders: the state of an order of the customer, and what follows when it is paid.</summary>
/// <param name="orderRepository">The orders.</param>
/// <param name="stockManager">Completes the reservations.</param>
/// <param name="currentCustomerReader">The signed-in customer.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class OrderPaymentRecorder(
    IOrderRepository orderRepository,
    StockManager stockManager,
    CurrentCustomerReader currentCustomerReader,
    IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>Returns the status of an order of the signed-in customer, or null when the customer has no such order.</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<OrderStatus?> FindMyStatusAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var customerId = await currentCustomerReader.GetIdAsync(cancellationToken).ConfigureAwait(false);
        var query = orderRepository.GetQueryable()
            .Where(new OrdersOfCustomerSpecification(customerId).ToExpression())
            .Where(order => order.Id == orderId)
            .Select(order => (OrderStatus?)order.Status);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Returns the status of any order. Only for work that follows a check of the customer, or that has none (a job).</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task<OrderStatus?> FindStatusAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var query = orderRepository.GetQueryable().Where(order => order.Id == orderId).Select(order => (OrderStatus?)order.Status);

        return queryableExecuter.FirstOrDefaultAsync(query, cancellationToken);
    }

    /// <summary>
    /// Completes the stock movements of the order and marks it as paid. Call it inside
    /// <see cref="IUnitOfWork.ExecuteInTransactionAsync"/>. Throws a conflict when the reservation expired or the order is
    /// already paid.
    /// </summary>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task MarkPaidAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        // The stock first: its statements hold the movements, so neither the expiry job nor a second payment can change the
        // order after it is read.
        await stockManager.CompleteForOrderAsync(orderId, cancellationToken).ConfigureAwait(false);

        var order = await orderRepository.FindAsync(orderId, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, OrdersMessageKeys.OrderNotFound, orderId);
        order.MarkPaid();
    }
}
