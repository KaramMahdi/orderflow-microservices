using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// Stock rules that span several stock items (ADR-0001): one stock item per product, and an order
/// reserves all its products or none, in ProductId order. The stock item decides, and a conditional statement of the
/// repository writes the change at once. So the Application Service calls the methods of an order inside
/// <see cref="IUnitOfWork.ExecuteInTransactionAsync"/>: a failure rolls everything back.
/// </summary>
/// <param name="stockItemRepository">The stock item repository.</param>
/// <param name="queryableExecuter">Executes the uniqueness query.</param>
public sealed class StockManager(IStockItemRepository stockItemRepository, IAsyncQueryableExecuter queryableExecuter)
{
    /// <summary>Creates the stock of a product after checking it has none.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="onHand">The initial quantity on hand.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<StockItem> CreateAsync(Guid productId, int onHand, CancellationToken cancellationToken = default)
    {
        var query = stockItemRepository.GetQueryable()
            .Where(new StockItemsOfProductsSpecification([productId]).ToExpression());

        if (await queryableExecuter.CountAsync(query, cancellationToken).ConfigureAwait(false) > 0)
        {
            throw new ErrorException(ErrorCode.Conflict, CatalogMessageKeys.StockItemAlreadyExists, productId);
        }

        return StockItem.Create(productId, onHand);
    }

    /// <summary>Reserves every product of an order, in ProductId order. Throws on the first product that cannot be reserved.</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="quantitiesByProduct">The quantity of each product.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<IReadOnlyList<StockItem>> ReserveForOrderAsync(
        Guid orderId,
        IReadOnlyDictionary<Guid, int> quantitiesByProduct,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quantitiesByProduct);

        var productIds = quantitiesByProduct.Keys.Order().ToList();
        var stockItems = await stockItemRepository.ListByProductsAsync(productIds, orderId, cancellationToken).ConfigureAwait(false);
        var reserved = new List<StockItem>(productIds.Count);

        foreach (var productId in productIds)
        {
            var stockItem = stockItems.Find(item => item.ProductId == productId)
                ?? throw new ErrorException(ErrorCode.NotFound, CatalogMessageKeys.StockItemNotFound, productId);

            var movement = stockItem.Reserve(orderId, quantitiesByProduct[productId]);

            // Another order can take the stock after it was read. Only this statement decides.
            if (!await stockItemRepository.TryReserveAsync(stockItem.Id, movement, cancellationToken).ConfigureAwait(false))
            {
                throw new ErrorException(ErrorCode.Conflict, CatalogMessageKeys.OutOfStock, productId, movement.Quantity);
            }

            reserved.Add(stockItem);
        }

        return reserved;
    }

    /// <summary>
    /// Completes the reservations of a paid order and returns the stock items that changed. See
    /// <see cref="StockItem.CompleteReservation"/>.
    /// </summary>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<IReadOnlyList<StockItem>> CompleteForOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var changed = new List<StockItem>();

        foreach (var stockItem in await stockItemRepository.ListByOrderAsync(orderId, cancellationToken).ConfigureAwait(false))
        {
            if (stockItem.CompleteReservation(orderId) is { } movement)
            {
                EnsureWritten(await stockItemRepository.TryCompleteAsync(stockItem.Id, movement, cancellationToken).ConfigureAwait(false));
                changed.Add(stockItem);
            }
        }

        return changed;
    }

    /// <summary>
    /// Releases the reservations of an order and returns the stock items that changed. See
    /// <see cref="StockItem.ReleaseReservation"/>.
    /// </summary>
    /// <param name="orderId">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<IReadOnlyList<StockItem>> ReleaseForOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var changed = new List<StockItem>();

        foreach (var stockItem in await stockItemRepository.ListByOrderAsync(orderId, cancellationToken).ConfigureAwait(false))
        {
            if (stockItem.ReleaseReservation(orderId) is { } movement)
            {
                EnsureWritten(await stockItemRepository.TryReleaseAsync(stockItem.Id, movement, cancellationToken).ConfigureAwait(false));
                changed.Add(stockItem);
            }
        }

        return changed;
    }

    /// <summary>A payment and the expiry job met: the one that came second changes nothing. As with a rowversion, it is a conflict.</summary>
    private static void EnsureWritten(bool isWritten)
    {
        if (!isWritten)
        {
            throw new ErrorException(ErrorCode.Conflict, CommonMessageKeys.Conflict);
        }
    }
}
