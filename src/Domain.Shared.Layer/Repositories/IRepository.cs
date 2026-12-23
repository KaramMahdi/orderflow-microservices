using Domain.Shared.Layer.DomainModel;

namespace Domain.Shared.Layer.Repositories;

/// <summary>
/// The repository of one aggregate root (golden rule 3). Reads compose the returned
/// <see cref="IQueryable{T}"/> and execute it through <see cref="IAsyncQueryableExecuter"/> (ADR-0007).
/// Aggregates that will be changed are loaded with a repository method, never through the query.
/// Nothing is saved here: <see cref="IUnitOfWork"/> saves.
/// </summary>
/// <typeparam name="TEntity">The aggregate root type.</typeparam>
public interface IRepository<TEntity>
    where TEntity : AggregateRoot
{
    /// <summary>
    /// Returns a read-only query over the aggregate roots; soft-deleted rows are hidden (ADR-0005).
    /// Its results are not tracked: changing them saves nothing.
    /// </summary>
    IQueryable<TEntity> GetQueryable();

    /// <summary>Loads an aggregate for writing, with its children; null when it does not exist or is soft deleted.</summary>
    /// <param name="id">The id of the aggregate root.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<TEntity?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Adds a new aggregate; <see cref="IUnitOfWork.SaveChangesAsync"/> writes it.</summary>
    /// <param name="entity">The new aggregate root.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task InsertAsync(TEntity entity, CancellationToken cancellationToken = default);
}
