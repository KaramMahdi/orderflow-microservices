using Domain.Shared.Layer.Repositories;

namespace OrderFlow.EntityFrameworkCore.Repositories;

/// <summary>Saves the changes of every repository that shares the same context, in one transaction.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class UnitOfWork(OrderFlowDbContext dbContext) : IUnitOfWork
{
    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        // Disposed without a commit, it rolls back.
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await using (transaction.ConfigureAwait(false))
        {
            try
            {
                await work().ConfigureAwait(false);
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                dbContext.ChangeTracker.Clear();
            }
        }
    }

    /// <inheritdoc />
    public void DiscardChanges() => dbContext.ChangeTracker.Clear();
}
