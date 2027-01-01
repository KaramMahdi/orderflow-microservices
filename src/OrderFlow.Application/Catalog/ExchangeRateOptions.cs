using System.ComponentModel.DataAnnotations;
using OrderFlow.Application.Jobs;

namespace OrderFlow.Application.Catalog;

/// <summary>The settings of the exchange rates (ADR-0044). A missing or wrong value stops the start of the host.</summary>
public sealed class ExchangeRateOptions
{
    /// <summary>The configuration section. The settings of the provider are a section of their own inside it.</summary>
    public const string SectionName = "ExchangeRates";

    /// <summary>How long a rate is used after the provider gave it. After that, a product has only the prices of its own.</summary>
    [Range(typeof(TimeSpan), "01:00:00", "30.00:00:00")]
    public TimeSpan MaxAge { get; init; }

    /// <summary>When the job asks the provider: a cron expression.</summary>
    [Required]
    [CronSchedule]
    public string UpdateSchedule { get; init; } = string.Empty;

    /// <summary>Whether the job also runs when a host starts. A host that was off for a day has no usable rates.</summary>
    public bool UpdateOnStart { get; init; }
}
