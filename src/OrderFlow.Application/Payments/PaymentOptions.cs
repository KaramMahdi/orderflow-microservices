using System.ComponentModel.DataAnnotations;
using OrderFlow.Application.Jobs;

namespace OrderFlow.Application.Payments;

/// <summary>The settings of the job that finishes abandoned payments (ADR-0001). A missing or wrong value stops the start of the host.</summary>
public sealed class PaymentOptions
{
    /// <summary>The configuration section. The settings of the provider are a section of their own inside it.</summary>
    public const string SectionName = "Payments";

    /// <summary>
    /// How long the answer of the provider may be missing before the job asks for it. Longer than the time limit of one
    /// call (at most a minute), or the job would take over a payment that a customer is just making.
    /// </summary>
    [Range(typeof(TimeSpan), "00:02:00", "1.00:00:00")]
    public TimeSpan AbandonedAfter { get; init; }

    /// <summary>When the job runs: a cron expression.</summary>
    [Required]
    [CronSchedule]
    public string FinishSchedule { get; init; } = string.Empty;

    /// <summary>How many payments one run finishes at most, the longest waiting first. The next run goes on.</summary>
    [Range(1, 1000)]
    public int FinishBatchSize { get; init; }
}
