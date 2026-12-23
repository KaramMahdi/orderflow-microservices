using Domain.Shared.Layer.Repositories;
using Microsoft.EntityFrameworkCore;

namespace OrderFlow.EntityFrameworkCore.Repositories;

/// <summary>Executes the queries of the repositories with the EF Core async operators (ADR-0007).</summary>
public sealed class EfAsyncQueryableExecuter : IAsyncQueryableExecuter
{
    /// <inheritdoc />
    public Task<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default) =>
        EntityFrameworkQueryableExtensions.ToListAsync(query, cancellationToken);

    /// <inheritdoc />
    public Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default) =>
        EntityFrameworkQueryableExtensions.CountAsync(query, cancellationToken);

    /// <inheritdoc />
    public Task<T?> FirstOrDefaultAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default) =>
        EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(query, cancellationToken);
}
