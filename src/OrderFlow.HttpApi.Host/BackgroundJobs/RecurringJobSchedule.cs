using System.Linq.Expressions;
using Hangfire;
using Hangfire.Server;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Jobs;
using OrderFlow.Application.Payments;
using OrderFlow.Domain.Shared.Jobs;
using OrderFlow.HttpApi.Host.Logging;

namespace OrderFlow.HttpApi.Host.BackgroundJobs;

/// <summary>
/// Writes the recurring jobs into the storage when the Hangfire server starts. It is a process of that server, so when
/// the database does not answer Hangfire tries it again, and the API starts anyway.
/// </summary>
/// <param name="recurringJobs">Writes the schedules.</param>
/// <param name="stockOptions">The schedule of the expiry job.</param>
/// <param name="paymentOptions">The schedule of the job that finishes abandoned payments.</param>
/// <param name="exchangeRateOptions">The schedule of the job that updates the exchange rates.</param>
/// <param name="schedules">The schedules of the other jobs.</param>
/// <param name="logger">The logger.</param>
internal sealed class RecurringJobSchedule(
    IRecurringJobManager recurringJobs,
    IOptions<StockOptions> stockOptions,
    IOptions<PaymentOptions> paymentOptions,
    IOptions<ExchangeRateOptions> exchangeRateOptions,
    IOptions<JobScheduleOptions> schedules,
    ILogger<RecurringJobSchedule> logger) : IBackgroundProcess
{
    // UTC is the default of Hangfire; ours is the server local time (ADR-0004).
    private static readonly RecurringJobOptions LocalTime = new() { TimeZone = TimeZoneInfo.Local };

    /// <inheritdoc />
    public void Execute(BackgroundProcessContext context)
    {
        // Hangfire gives a job its own token in place of this one.
        Schedule<StockJobs>(JobIds.ReleaseExpiredReservations, job => job.ReleaseExpiredReservationsAsync(CancellationToken.None), stockOptions.Value.ReleaseSchedule);
        Schedule<PaymentJobs>(JobIds.FinishAbandonedPayments, job => job.FinishAbandonedAsync(CancellationToken.None), paymentOptions.Value.FinishSchedule);
        Schedule<ExchangeRateJobs>(JobIds.UpdateExchangeRates, job => job.UpdateAsync(CancellationToken.None), exchangeRateOptions.Value.UpdateSchedule);
        Schedule<FileJobs>(JobIds.MarkStalePendingFiles, job => job.MarkStalePendingAsync(CancellationToken.None), schedules.Value.MarkStalePendingFiles);

        if (exchangeRateOptions.Value.UpdateOnStart)
        {
            recurringJobs.Trigger(JobIds.UpdateExchangeRates);
        }

        // Hangfire calls a process again as soon as it returns. Once is enough here.
        context.Wait(Timeout.InfiniteTimeSpan);
    }

    private void Schedule<TJobs>(string id, Expression<Func<TJobs, Task>> run, string schedule)
    {
        recurringJobs.AddOrUpdate(id, run, schedule, LocalTime);
        logger.RecurringJobScheduled(id, schedule);
    }
}
