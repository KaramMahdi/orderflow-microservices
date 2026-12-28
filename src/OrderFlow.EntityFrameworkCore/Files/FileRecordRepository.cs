using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Files.Specifications;
using OrderFlow.Domain.Shared.Files;
using OrderFlow.EntityFrameworkCore.Auditing;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Files;

/// <summary>The EF Core repository of <see cref="FileRecord"/>.</summary>
/// <param name="dbContext">The database context.</param>
/// <param name="updater">Runs the conditional update.</param>
public sealed class FileRecordRepository(OrderFlowDbContext dbContext, AuditedUpdater updater) : EfRepository<FileRecord>(dbContext), IFileRecordRepository
{
    /// <inheritdoc />
    public Task<List<FileRecord>> ListStalePendingAsync(DateTime createdBefore, int maxCount, CancellationToken cancellationToken = default) =>
        GetQueryable()
            .Where(new StalePendingFilesSpecification(createdBefore).ToExpression())
            .OrderBy(file => file.CreationTime)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> TryLeavePendingAsync(FileRecord file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        var (id, status, sizeBytes, sha256) = (file.Id, file.Status, file.SizeBytes, file.Sha256);

        return await updater.ExecuteAsync(
            GetQueryable().Where(row => row.Id == id && row.Status == FileStatus.Pending),
            set => set
                .SetProperty(row => row.Status, status)
                .SetProperty(row => row.SizeBytes, sizeBytes)
                .SetProperty(row => row.Sha256, sha256),
            cancellationToken).ConfigureAwait(false) > 0;
    }
}
