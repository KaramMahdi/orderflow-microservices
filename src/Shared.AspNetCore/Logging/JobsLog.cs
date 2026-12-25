using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace Shared.AspNetCore.Logging;

/// <summary>
/// The log messages of the background jobs. The correlation id and the source are not in the texts: every line of a job
/// has them. The arguments of a job are never logged.
/// </summary>
internal static partial class JobsLog
{
    [LoggerMessage(EventId = LogEventRanges.Jobs + 1, Level = LogLevel.Information, Message = "Job {JobId} ({JobName}) started, attempt {Attempt}")]
    public static partial void JobStarted(this ILogger logger, string jobId, string jobName, int attempt);

    [LoggerMessage(EventId = LogEventRanges.Jobs + 2, Level = LogLevel.Information, Message = "Job {JobId} ({JobName}) completed in {ElapsedMilliseconds} ms")]
    public static partial void JobCompleted(this ILogger logger, string jobId, string jobName, long elapsedMilliseconds);

    [LoggerMessage(EventId = LogEventRanges.Jobs + 3, Level = LogLevel.Information, Message = "Job {JobId} ({JobName}) skipped: a run with the same arguments is not finished")]
    public static partial void JobSkipped(this ILogger logger, string jobId, string jobName);

    [LoggerMessage(EventId = LogEventRanges.Jobs + 4, Level = LogLevel.Error, Message = "Job {JobId} ({JobName}) failed in attempt {Attempt}")]
    public static partial void JobFailed(this ILogger logger, Exception exception, string jobId, string jobName, int attempt);

    /// <summary>The values of the error are not logged: they can be personal data.</summary>
    [LoggerMessage(EventId = LogEventRanges.Jobs + 5, Level = LogLevel.Warning, Message = "Job {JobId} ({JobName}) failed with {StatusCode} ({Module}.{Name}) and is not tried again")]
    public static partial void JobRefused(this ILogger logger, string jobId, string jobName, int statusCode, string module, string name);

    [LoggerMessage(EventId = LogEventRanges.Jobs + 6, Level = LogLevel.Warning, Message = "Job {JobId} ({JobName}) interrupted by {ExceptionType}: the host stops, and the job is queued again")]
    public static partial void JobInterrupted(this ILogger logger, string jobId, string jobName, string exceptionType);

    [LoggerMessage(EventId = LogEventRanges.Jobs + 7, Level = LogLevel.Warning, Message = "Job {JobId} ({JobName}) stopped: its state was changed while it was running")]
    public static partial void JobAborted(this ILogger logger, string jobId, string jobName);
}
