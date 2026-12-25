using Domain.Shared.Layer.Constants;
using Hangfire;
using OrderFlow.Application.Contracts.Files;

namespace OrderFlow.Application.Jobs;

/// <summary>The background jobs of the files. Thin, as a controller is: one call, no logic (golden rule 12).</summary>
/// <param name="files">The use cases.</param>
public sealed class FileJobs(IFileAppService files)
{
    /// <summary>Marks the uploads that never finished as Failed (ADR-0012).</summary>
    /// <param name="cancellationToken">Cancelled by Hangfire when the host stops.</param>
    [Queue(HangfireQueues.Low)]
    public Task MarkStalePendingAsync(CancellationToken cancellationToken) => files.MarkStalePendingAsync(cancellationToken);
}
