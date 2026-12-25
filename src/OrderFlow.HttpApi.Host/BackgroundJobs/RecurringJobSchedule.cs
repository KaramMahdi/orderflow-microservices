using Hangfire;
using Hangfire.Server;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Jobs;
using OrderFlow.Domain.Shared.Jobs;

namespace OrderFlow.HttpApi.Host.BackgroundJobs;

/// <summary>
/// Writes the recurring jobs into the storage when the Hangfire server starts. It is a process of that server, so when
/// the database does not answer Hangfire tries it again, and the API starts anyway.
/// </summary>
/// <param name="recurringJobs">Writes the schedules.</param>
/// <param name="schedules">The cron expressions.</param>
internal sealed class RecurringJobSchedule(IRecurringJobManager recurringJobs, IOptions<JobScheduleOptions> schedules) : IBackgroundProcess
{
    // UTC is the default of Hangfire; ours is the server local time (ADR-0004).
    private static readonly RecurringJobOptions LocalTime = new() { TimeZone = TimeZoneInfo.Local };

    /// <inheritdoc />
    public void Execute(BackgroundProcessContext context)
    {
        // Hangfire gives a job its own token in place of this one.
        recurringJobs.AddOrUpdate<StockJobs>(
            JobIds.ReleaseExpiredReservations, job => job.ReleaseExpiredReservationsAsync(CancellationToken.None), schedules.Value.ReleaseExpiredReservations, LocalTime);
        recurringJobs.AddOrUpdate<FileJobs>(
            JobIds.MarkStalePendingFiles, job => job.MarkStalePendingAsync(CancellationToken.None), schedules.Value.MarkStalePendingFiles, LocalTime);

        // Hangfire calls a process again as soon as it returns. Once is enough here.
        context.Wait(Timeout.InfiniteTimeSpan);
    }
}
