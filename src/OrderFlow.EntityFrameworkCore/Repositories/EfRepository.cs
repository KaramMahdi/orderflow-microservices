using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Repositories;
using Microsoft.EntityFrameworkCore;

namespace OrderFlow.EntityFrameworkCore.Repositories;

/// <summary>The base of the repositories: one per aggregate root (golden rule 3).</summary>
/// <typeparam name="TEntity">The aggregate root type.</typeparam>
/// <param name="dbContext">The database context.</param>
public abstract class EfRepository<TEntity>(OrderFlowDbContext dbContext) : IRepository<TEntity>
    where TEntity : AggregateRoot
{
    /// <summary>The tracked aggregates, for loading what will be changed.</summary>
    protected IQueryable<TEntity> Tracked => dbContext.Set<TEntity>().AsTracking();

    /// <inheritdoc />
    public IQueryable<TEntity> GetQueryable() => dbContext.Set<TEntity>().AsNoTracking();

    /// <inheritdoc />
    public Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        WithChildren(Tracked).FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task InsertAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        dbContext.Set<TEntity>().Add(entity);

        return Task.CompletedTask;
    }

    /// <summary>Adds the children <see cref="FindAsync"/> loads with the root; none by default.</summary>
    /// <param name="query">The query over the roots.</param>
    protected virtual IQueryable<TEntity> WithChildren(IQueryable<TEntity> query) => query;
}
