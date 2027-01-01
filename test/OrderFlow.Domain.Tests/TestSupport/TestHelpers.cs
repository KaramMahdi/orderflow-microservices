using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;
using OrderFlow.Domain.Catalog;

namespace OrderFlow.Domain.Tests.TestSupport;

/// <summary>A clock fixed at one instant, with UTC as the local zone so local time equals the instant.</summary>
/// <param name="now">The instant.</param>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Runs queries with LINQ to Objects, standing in for the EF Core executer.</summary>
internal sealed class InMemoryQueryableExecuter : IAsyncQueryableExecuter
{
    public Task<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default) =>
        Task.FromResult(query.ToList());

    public Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default) =>
        Task.FromResult(query.Count());

    public Task<T?> FirstOrDefaultAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default) =>
        Task.FromResult(query.FirstOrDefault());
}

/// <summary>A repository over a list, standing in for the EF Core one.</summary>
/// <param name="items">The stored aggregates.</param>
internal class InMemoryRepository<TEntity>(List<TEntity> items) : IRepository<TEntity>
    where TEntity : AggregateRoot
{
    protected List<TEntity> Items { get; } = items;

    public IQueryable<TEntity> GetQueryable() => Items.AsQueryable();

    public Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(item => item.Id == id));

    public Task InsertAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        Items.Add(entity);

        return Task.CompletedTask;
    }
}

/// <summary>A product repository over a list.</summary>
/// <param name="products">The stored products.</param>
internal sealed class InMemoryProductRepository(List<Product> products) : InMemoryRepository<Product>(products), IProductRepository;

/// <summary>A stock item repository over a list. The stock items hold their changes already, so it only answers.</summary>
/// <param name="stockItems">The stored stock items.</param>
internal sealed class InMemoryStockItemRepository(List<StockItem> stockItems) : InMemoryRepository<StockItem>(stockItems), IStockItemRepository
{
    /// <summary>False when another transaction changed the rows after they were read.</summary>
    public bool AcceptsChanges { get; set; } = true;

    public Task<List<StockItem>> ListByProductsAsync(IReadOnlyCollection<Guid> productIds, Guid orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Where(item => productIds.Contains(item.ProductId)).OrderBy(item => item.ProductId).ToList());

    public Task<List<StockItem>> ListByOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Where(item => item.Movements.Any(movement => movement.OrderId == orderId)).OrderBy(item => item.ProductId).ToList());

    public Task<bool> TryReserveAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default) => Task.FromResult(AcceptsChanges);

    public Task<bool> TryCompleteAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default) => Task.FromResult(AcceptsChanges);

    public Task<bool> TryReleaseAsync(Guid stockItemId, StockMovement movement, CancellationToken cancellationToken = default) => Task.FromResult(AcceptsChanges);
}

/// <summary>Assertions for <see cref="ErrorException"/>.</summary>
internal static class ErrorAssert
{
    public static ErrorException Throws(ErrorCode code, MessageKey key, Action action)
    {
        var exception = Assert.Throws<ErrorException>(action);
        Assert.Equal(code, exception.Code);
        Assert.Equal(key, exception.Key);

        return exception;
    }

    public static async Task<ErrorException> ThrowsAsync(ErrorCode code, MessageKey key, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<ErrorException>(action);
        Assert.Equal(code, exception.Code);
        Assert.Equal(key, exception.Key);

        return exception;
    }
}
