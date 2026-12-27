namespace Domain.Shared.Layer.Repositories;

/// <summary>
/// Saves every change tracked in the current unit of work in one transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Saves the pending changes.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs work that also changes rows with a statement of a repository, saves the pending changes, and commits both in
    /// one transaction. When anything throws, everything rolls back. Afterwards nothing is tracked, so an aggregate loaded
    /// in the work is not saved by a later call.
    /// </summary>
    /// <param name="work">The work. It does not save.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task ExecuteInTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets every loaded aggregate and its unsaved changes. A loop over many records calls it after an error, or the next
    /// save would try the failed change again.
    /// </summary>
    void DiscardChanges();
}
