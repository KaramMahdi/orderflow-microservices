using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Payments;

namespace OrderFlow.Application.Orders;

/// <summary>Gives Payments the total of an order without the Order itself (glossary: Order total reader).</summary>
/// <param name="orderRepository">The orders.</param>
/// <param name="queryableExecuter">Executes the query.</param>
public sealed class OrderTotalReader(IOrderRepository orderRepository, IAsyncQueryableExecuter queryableExecuter) : IOrderTotalReader
{
    /// <inheritdoc />
    public async Task<Money?> GetTotalAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var query = orderRepository.GetQueryable()
            .Where(order => order.Id == orderId)
            .Select(order => new { order.TotalAmount, order.Currency });

        var total = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false);

        return total is null ? null : Money.Create(total.TotalAmount, total.Currency);
    }
}
