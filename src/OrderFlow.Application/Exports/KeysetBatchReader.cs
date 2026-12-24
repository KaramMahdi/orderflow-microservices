using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrderFlow.Application.Exports;

/// <summary>
/// Reads a large result in batches, for exports. Each batch starts after the last key of the one before
/// (keyset paging), so a late batch costs the same as the first one and only one batch is in memory.
/// Screens use offset paging instead (ADR-0006).
/// </summary>
/// <param name="queryableExecuter">Executes the queries.</param>
/// <param name="mapper">Holds the projections.</param>
/// <param name="options">The batch size.</param>
/// <param name="logger">The logger.</param>
public sealed partial class KeysetBatchReader(
    IAsyncQueryableExecuter queryableExecuter,
    IMapper mapper,
    IOptions<ExportOptions> options,
    ILogger<KeysetBatchReader> logger)
{
    /// <summary>Returns the rows in key order, one batch at a time. The next batch is read when the caller asks for it.</summary>
    /// <typeparam name="TEntity">The queried type.</typeparam>
    /// <typeparam name="TDto">The exported row.</typeparam>
    /// <param name="query">The filtered query, not sorted: the reader sorts by the key.</param>
    /// <param name="entityKey">The key: a unique text column with an index, for example the order number.</param>
    /// <param name="dtoKey">The same key in the exported row.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async IAsyncEnumerable<IReadOnlyList<TDto>> ReadAsync<TEntity, TDto>(
        IQueryable<TEntity> query,
        Expression<Func<TEntity, string>> entityKey,
        Func<TDto, string> dtoKey,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(entityKey);
        ArgumentNullException.ThrowIfNull(dtoKey);

        var batchSize = options.Value.BatchSize;
        var remaining = query;
        List<TDto> batch;

        do
        {
            batch = await queryableExecuter
                .ToListAsync(remaining.OrderBy(entityKey).Take(batchSize).ProjectToType<TDto>(mapper.Config), cancellationToken)
                .ConfigureAwait(false);

            LogBatchRead(logger, typeof(TDto).Name, batch.Count);

            if (batch.Count > 0)
            {
                yield return batch;
                remaining = query.Where(IsAfter(entityKey, dtoKey(batch[^1])));
            }
        }
        while (batch.Count == batchSize);
    }

    /// <summary>
    /// Builds <c>entity => string.Compare(entity.Key, lastKey) > 0</c>, which becomes <c>[Key] > @lastKey</c> in SQL.
    /// The database compares, with the collation it sorts by.
    /// </summary>
    private static Expression<Func<TEntity, bool>> IsAfter<TEntity>(Expression<Func<TEntity, string>> entityKey, string lastKey)
    {
        // The body of a lambda over a local, so EF Core sends the value as a parameter and reuses the query plan.
        Expression<Func<string>> last = () => lastKey;
        var comparison = Expression.Call(typeof(string), nameof(string.Compare), typeArguments: null, entityKey.Body, last.Body);

        return Expression.Lambda<Func<TEntity, bool>>(Expression.GreaterThan(comparison, Expression.Constant(0)), entityKey.Parameters);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Read an export batch of {ItemCount} {ItemType}")]
    private static partial void LogBatchRead(ILogger logger, string itemType, int itemCount);
}
