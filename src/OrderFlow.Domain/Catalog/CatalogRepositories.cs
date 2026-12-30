using Domain.Shared.Layer.Repositories;

namespace OrderFlow.Domain.Catalog;

/// <summary>The repository of <see cref="Category"/>. Implemented in EntityFrameworkCore.</summary>
public interface ICategoryRepository : IRepository<Category>;

/// <summary>The repository of <see cref="Product"/>. Implemented in EntityFrameworkCore.</summary>
public interface IProductRepository : IRepository<Product>;

/// <summary>The repository of <see cref="ExchangeRate"/>. Implemented in EntityFrameworkCore.</summary>
public interface IExchangeRateRepository : IRepository<ExchangeRate>
{
    /// <summary>Loads the rates of a base currency for writing.</summary>
    /// <remarks>Index: <see cref="Shared.Persistence.IndexNames.ExchangeRates.UniqueBaseCurrency"/>.</remarks>
    /// <param name="baseCurrency">The base currency.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<List<ExchangeRate>> ListByBaseAsync(string baseCurrency, CancellationToken cancellationToken = default);
}

/// <summary>
/// The repository of <see cref="StockItem"/>. Implemented in EntityFrameworkCore. The reservations change the counters
/// with conditional statements, never through a loaded stock item (ADR-0001): <see cref="StockManager"/> calls them inside
/// <see cref="IUnitOfWork.ExecuteInTransactionAsync"/>. It loads only the
/// movements a use case needs, never all of them (glossary: Stock movement), so
/// <see cref="IRepository{TEntity}.FindAsync"/> loads a stock item without movements: use it for
/// <see cref="StockItem.AdjustOnHand"/> only.
/// </summary>
public interface IStockItemRepository : IRepository<StockItem>
{
    /// <summary>Reads the stock items of a set of products, in ProductId order, with the movements of one order only. Changing them saves nothing.</summary>
    /// <remarks>
    /// Indexes: <see cref="Shared.Persistence.IndexNames.StockItems.UniqueProduct"/>, and
    /// <see cref="Shared.Persistence.IndexNames.StockMovements.UniqueStockItemOrder"/> for the movements.
    /// </remarks>
    /// <param name="productIds">The products.</param>
    /// <param name="orderId">The order whose movements are loaded.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<List<StockItem>> ListByProductsAsync(IReadOnlyCollection<Guid> productIds, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Reads the stock items that hold a movement for an order, in ProductId order, with the movements of that order only. Changing them saves nothing.</summary>
    /// <remarks>
    /// Indexes: <see cref="Shared.Persistence.IndexNames.StockMovements.ByOrder"/>, and
    /// <see cref="Shared.Persistence.IndexNames.StockMovements.UniqueStockItemOrder"/> for the movements.
    /// </remarks>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<List<StockItem>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds the quantity to Reserved in one statement, only where OnHand minus Reserved is enough, and adds the movement.
    /// Returns false when the statement touched no row: the stock is not enough.
    /// </summary>
    /// <param name="stockItemId">The stock item.</param>
    /// <param name="movement">The new movement.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<bool> TryReserveAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the movement Completed, only when it is still Reserved, and lowers OnHand and Reserved by its quantity. Returns
    /// false when a row was not in the expected state: the caller must roll back.
    /// </summary>
    /// <param name="stockItemId">The stock item.</param>
    /// <param name="movement">The movement.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<bool> TryCompleteAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the movement Failed, only when it is still Reserved, and lowers Reserved by its quantity. Returns false when a
    /// row was not in the expected state: the caller must roll back.
    /// </summary>
    /// <param name="stockItemId">The stock item.</param>
    /// <param name="movement">The movement.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<bool> TryReleaseAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default);
}
