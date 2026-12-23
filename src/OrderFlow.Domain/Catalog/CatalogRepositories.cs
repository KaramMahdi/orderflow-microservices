using Domain.Shared.Layer.Repositories;

namespace OrderFlow.Domain.Catalog;

/// <summary>The repository of <see cref="Category"/>. Implemented in EntityFrameworkCore.</summary>
public interface ICategoryRepository : IRepository<Category>;

/// <summary>The repository of <see cref="Product"/>. Implemented in EntityFrameworkCore.</summary>
public interface IProductRepository : IRepository<Product>;

/// <summary>
/// The repository of <see cref="StockItem"/>. Implemented in EntityFrameworkCore. It loads only the
/// movements a use case needs, never all of them (glossary: Stock movement), so
/// <see cref="IRepository{TEntity}.FindAsync"/> loads a stock item without movements: use it for
/// <see cref="StockItem.AdjustOnHand"/> only.
/// </summary>
public interface IStockItemRepository : IRepository<StockItem>
{
    /// <summary>Loads for writing the stock items of a set of products, in ProductId order, with the movements of one order only.</summary>
    /// <param name="productIds">The products.</param>
    /// <param name="orderId">The order whose movements are loaded.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<List<StockItem>> ListByProductsAsync(IReadOnlyCollection<Guid> productIds, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Loads for writing the stock items that hold a movement for an order, in ProductId order, with the movements of that order only.</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<List<StockItem>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
}
