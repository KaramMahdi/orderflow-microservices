using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Application.Jobs;

/// <summary>
/// When the recurring jobs run that have no options of their own. The job of the stock is in
/// <see cref="Catalog.StockOptions"/>, the one of the payments in <see cref="Payments.PaymentOptions"/> and the one of the exchange
/// rates in <see cref="Catalog.ExchangeRateOptions"/>. A missing or wrong value stops the start of the host.
/// </summary>
public sealed class JobScheduleOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "JobSchedules";

    /// <summary>The job that marks the stale Pending files as Failed.</summary>
    [Required]
    [CronSchedule]
    public string MarkStalePendingFiles { get; init; } = string.Empty;
}
