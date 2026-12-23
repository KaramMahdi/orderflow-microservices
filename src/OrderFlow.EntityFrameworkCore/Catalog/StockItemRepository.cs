using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>The EF Core repository of <see cref="StockItem"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class StockItemRepository(OrderFlowDbContext dbContext) : EfRepository<StockItem>(dbContext), IStockItemRepository
{
    /// <inheritdoc />
    public Task<List<StockItem>> ListByProductsAsync(IReadOnlyCollection<Guid> productIds, Guid orderId, CancellationToken cancellationToken = default) =>
        ListAsync(Tracked.Where(new StockItemsOfProductsSpecification(productIds).ToExpression()), orderId, cancellationToken);

    /// <inheritdoc />
    public Task<List<StockItem>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        ListAsync(Tracked.Where(new StockItemsOfOrderSpecification(orderId).ToExpression()), orderId, cancellationToken);

    private static Task<List<StockItem>> ListAsync(IQueryable<StockItem> query, Guid orderId, CancellationToken cancellationToken) =>
        query
            .Include(stockItem => stockItem.Movements.Where(movement => movement.OrderId == orderId))
            .OrderBy(stockItem => stockItem.ProductId)
            .ToListAsync(cancellationToken);
}
