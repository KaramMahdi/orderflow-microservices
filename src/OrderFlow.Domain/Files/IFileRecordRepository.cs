using Domain.Shared.Layer.Repositories;

namespace OrderFlow.Domain.Files;

/// <summary>The repository of <see cref="FileRecord"/>. Implemented in EntityFrameworkCore.</summary>
public interface IFileRecordRepository : IRepository<FileRecord>
{
    /// <summary>
    /// Saves the status, the size and the hash of a record that left Pending, in one statement and only when its row is
    /// still Pending: an upload and the cleanup job cannot both win. It does not wait for the unit of work.
    /// </summary>
    /// <param name="file">The record, already changed.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>False when the row had left Pending before; then nothing is saved.</returns>
    Task<bool> TryLeavePendingAsync(FileRecord file, CancellationToken cancellationToken = default);
}
