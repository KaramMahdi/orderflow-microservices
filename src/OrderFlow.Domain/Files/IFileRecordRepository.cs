using Domain.Shared.Layer.Repositories;

namespace OrderFlow.Domain.Files;

/// <summary>The repository of <see cref="FileRecord"/>. Implemented in EntityFrameworkCore.</summary>
public interface IFileRecordRepository : IRepository<FileRecord>
{
    /// <summary>
    /// Loads the records that are Pending since before a cut-off, the oldest first. Changing them saves nothing:
    /// <see cref="TryLeavePendingAsync"/> does.
    /// </summary>
    /// <remarks>Index: <see cref="Shared.Persistence.IndexNames.FileRecords.PendingByCreationTime"/>.</remarks>
    /// <param name="createdBefore">The cut-off, server local time.</param>
    /// <param name="maxCount">The largest number of records to load.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<List<FileRecord>> ListStalePendingAsync(DateTime createdBefore, int maxCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the status, the size and the hash of a record that left Pending, in one statement and only when its row is
    /// still Pending: an upload and the cleanup job cannot both win. It does not wait for the unit of work.
    /// </summary>
    /// <param name="file">The record, already changed.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>False when the row had left Pending before; then nothing is saved.</returns>
    Task<bool> TryLeavePendingAsync(FileRecord file, CancellationToken cancellationToken = default);
}
