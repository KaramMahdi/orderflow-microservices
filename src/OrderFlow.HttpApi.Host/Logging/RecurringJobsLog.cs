using Domain.Shared.Layer.Constants;

namespace OrderFlow.HttpApi.Host.Logging;

/// <summary>The log messages of the schedules of the recurring jobs.</summary>
internal static partial class RecurringJobsLog
{
    [LoggerMessage(EventId = LogEventRanges.RecurringJobs + 1, Level = LogLevel.Information, Message = "Recurring job {RecurringJobId} scheduled: {Schedule}")]
    public static partial void RecurringJobScheduled(this ILogger logger, string recurringJobId, string schedule);
}
