using System.Diagnostics;
using Domain.Shared.Layer.Errors;
using Hangfire.Server;
using Microsoft.Extensions.Logging;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.BackgroundJobs;

/// <summary>
/// Logs how the run of a job ended. It comes before <see cref="SkipOverlappingRunsFilter"/>, so it also sees a run that
/// could not start.
/// </summary>
/// <param name="logger">The logger.</param>
internal sealed class JobResultFilter(ILogger<JobResultFilter> logger) : IServerFilter
{
    private const string StartKey = $"{nameof(JobResultFilter)}.Start";

    /// <inheritdoc />
    public void OnPerforming(PerformingContext context) => context.Items[StartKey] = Stopwatch.GetTimestamp();

    /// <inheritdoc />
    public void OnPerformed(PerformedContext context)
    {
        // The filter that skipped the run has already said so.
        if (context.Canceled)
        {
            return;
        }

        var (jobId, jobName) = (context.BackgroundJob.Id, context.BackgroundJob.Job.DisplayName());
        var elapsed = (long)Stopwatch.GetElapsedTime((long)context.Items[StartKey]).TotalMilliseconds;

        switch (context.Exception)
        {
            case null:
                logger.JobCompleted(jobId, jobName, elapsed);
                break;

            // Somebody deleted the job or queued it again in the dashboard.
            case JobAbortedException:
                logger.JobAborted(jobId, jobName);
                break;

            // The host stops and has cancelled the token of the job. Not every library answers with this exception.
            case OperationCanceledException when context.CancellationToken.ShutdownToken.IsCancellationRequested:
                logger.JobInterrupted(jobId, jobName, nameof(OperationCanceledException));
                break;

            case var exception when context.CancellationToken.ShutdownToken.IsCancellationRequested && Unwrap(exception) is not ErrorException:
                var cause = Unwrap(exception);
                logger.JobInterrupted(jobId, jobName, cause.GetType().Name);

                // SqlClient throws a SqlException. For Hangfire that is a failure, which uses one attempt; this exception
                // makes it queue the job again.
                throw new OperationCanceledException(cause.Message, cause, context.CancellationToken.ShutdownToken);

            default:
                LogFailure(context, jobId, jobName);
                break;
        }
    }

    /// <summary>Hangfire wraps what the job threw.</summary>
    private static Exception Unwrap(Exception exception) => exception is JobPerformanceException { InnerException: { } inner } ? inner : exception;

    private void LogFailure(PerformedContext context, string jobId, string jobName)
    {
        var exception = Unwrap(context.Exception);

        // As for a request: below 500 nothing is broken, so there is no stack trace (ADR-0021).
        if (exception is ErrorException { Code: < ErrorCode.InternalServerError } error)
        {
            logger.JobRefused(jobId, jobName, (int)error.Code, error.Key.Module, error.Key.Name);

            return;
        }

        var attempt = context.Attempt();
        logger.JobFailed(exception, jobId, jobName, attempt);
    }
}
