using System.Security.Cryptography;
using System.Text;
using Hangfire.Common;
using Hangfire.Server;
using Hangfire.Storage;
using Microsoft.Extensions.Logging;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>
/// A job never runs twice at the same time with the same arguments (ADR-0008). The run holds a lock in SQL Server, so the
/// rule also holds between several hosts, and a crashed host loses its lock with its connection. When the lock is taken,
/// the new run is skipped: it does not wait, does not fail and is not tried again.
/// </summary>
/// <param name="logger">The logger.</param>
internal sealed class SkipOverlappingRunsFilter(ILogger<SkipOverlappingRunsFilter> logger) : IServerFilter
{
    private const string LockKey = $"{nameof(SkipOverlappingRunsFilter)}.Lock";
    private const string LockPrefix = "job-run:";
    private const char PartSeparator = '\n';

    /// <inheritdoc />
    public void OnPerforming(PerformingContext context)
    {
        var job = context.BackgroundJob.Job;
        var (jobId, jobName, attempt) = (context.BackgroundJob.Id, job.DisplayName(), context.Attempt());

        // Handled here (golden rule 20): a lock that is taken is no error, it is the answer.
        try
        {
            context.Items[LockKey] = context.Connection.AcquireDistributedLock(LockNameOf(job), TimeSpan.Zero);
        }
        catch (DistributedLockTimeoutException)
        {
            logger.JobSkipped(jobId, jobName);
            context.Canceled = true;

            return;
        }

        logger.JobStarted(jobId, jobName, attempt);
    }

    /// <inheritdoc />
    public void OnPerformed(PerformedContext context) => ((IDisposable)context.Items[LockKey]).Dispose();

    /// <summary>The method and its arguments, as a hash: SQL Server cuts a lock name after 255 characters without a word.</summary>
    private static string LockNameOf(Job job)
    {
        // Hangfire writes a CancellationToken as null, so only the ids count.
        var data = InvocationData.SerializeJob(job);
        var identity = string.Join(PartSeparator, data.Type, data.Method, data.ParameterTypes, data.Arguments);

        return LockPrefix + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }
}
