using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.EntityFrameworkCore.Auditing;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>The EF Core repository of <see cref="StockItem"/>.</summary>
public sealed class StockItemRepository : EfRepository<StockItem>, IStockItemRepository
{
    private readonly OrderFlowDbContext _dbContext;
    private readonly AuditedUpdater _updater;

    /// <summary>Creates the repository.</summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="updater">Runs the conditional updates.</param>
    public StockItemRepository(OrderFlowDbContext dbContext, AuditedUpdater updater)
        : base(dbContext)
    {
        _dbContext = dbContext;
        _updater = updater;
    }

    /// <inheritdoc />
    public Task<List<StockItem>> ListByProductsAsync(IReadOnlyCollection<Guid> productIds, Guid orderId, CancellationToken cancellationToken = default) =>
        ListAsync(GetQueryable().Where(new StockItemsOfProductsSpecification(productIds).ToExpression()), orderId, cancellationToken);

    /// <inheritdoc />
    public Task<List<StockItem>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        ListAsync(GetQueryable().Where(new StockItemsOfOrderSpecification(orderId).ToExpression()), orderId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> TryReserveAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        var quantity = movement.Quantity;

        var changed = await _updater.ExecuteAsync(
            Items(stockItemId).Where(item => item.OnHand - item.Reserved >= quantity),
            set => set.SetProperty(item => item.Reserved, item => item.Reserved + quantity),
            cancellationToken).ConfigureAwait(false);

        if (changed == 0)
        {
            return false;
        }

        // The stock item is not tracked, so its key is set here.
        _dbContext.Add(movement).Property(ColumnNames.StockItemId).CurrentValue = stockItemId;

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> TryCompleteAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        var quantity = movement.Quantity;

        return await TryLeaveReservedAsync(movement.Id, StockMovementStatus.Completed, cancellationToken).ConfigureAwait(false)
            && await _updater.ExecuteAsync(
                Items(stockItemId).Where(item => item.Reserved >= quantity && item.OnHand >= quantity),
                set => set.SetProperty(item => item.OnHand, item => item.OnHand - quantity).SetProperty(item => item.Reserved, item => item.Reserved - quantity),
                cancellationToken).ConfigureAwait(false) > 0;
    }

    /// <inheritdoc />
    public async Task<bool> TryReleaseAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        var quantity = movement.Quantity;

        return await TryLeaveReservedAsync(movement.Id, StockMovementStatus.Failed, cancellationToken).ConfigureAwait(false)
            && await _updater.ExecuteAsync(
                Items(stockItemId).Where(item => item.Reserved >= quantity),
                set => set.SetProperty(item => item.Reserved, item => item.Reserved - quantity),
                cancellationToken).ConfigureAwait(false) > 0;
    }

    /// <summary>
    /// Sorted here and not by the query: SQL Server compares a uniqueidentifier in another order than .NET. Every transaction
    /// must change the products in one order, or an order and a payment block each other (a deadlock).
    /// </summary>
    private static async Task<List<StockItem>> ListAsync(IQueryable<StockItem> query, Guid orderId, CancellationToken cancellationToken)
    {
        var stockItems = await query
            .Include(stockItem => stockItem.Movements.Where(movement => movement.OrderId == orderId))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return [.. stockItems.OrderBy(stockItem => stockItem.ProductId)];
    }

    private IQueryable<StockItem> Items(Guid id) => GetQueryable().Where(item => item.Id == id);

    /// <summary>Changes the status only when it is still Reserved, so a payment and the expiry job cannot both win.</summary>
    private async Task<bool> TryLeaveReservedAsync(Guid movementId, StockMovementStatus status, CancellationToken cancellationToken) =>
        await _updater.ExecuteAsync(
            _dbContext.Set<StockMovement>().Where(movement => movement.Id == movementId && movement.Status == StockMovementStatus.Reserved),
            set => set.SetProperty(movement => movement.Status, status),
            cancellationToken).ConfigureAwait(false) > 0;
}
