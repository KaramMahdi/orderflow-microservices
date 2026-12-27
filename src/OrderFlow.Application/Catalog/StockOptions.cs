using System.ComponentModel.DataAnnotations;
using OrderFlow.Application.Jobs;

namespace OrderFlow.Application.Catalog;

/// <summary>The settings of the stock reservations (ADR-0001). A missing or wrong value stops the start of the host.</summary>
public sealed class StockOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Stock";

    /// <summary>
    /// How long the stock of an unpaid order is held. The job releases it in its first run after that, so a reservation
    /// lives longer by up to one interval of the job.
    /// </summary>
    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan ReservationLifetime { get; init; }

    /// <summary>When the job releases the expired reservations: a cron expression, every five minutes (ADR-0001).</summary>
    [Required]
    [CronSchedule]
    public string ReleaseSchedule { get; init; } = string.Empty;

    /// <summary>How many expired orders the job reads at once. It goes on until none is left.</summary>
    [Range(1, 1000)]
    public int ReleaseBatchSize { get; init; }
}
