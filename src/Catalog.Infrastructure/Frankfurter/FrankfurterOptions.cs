using System.ComponentModel.DataAnnotations;

namespace Catalog.Infrastructure.Frankfurter;

/// <summary>Where the exchange rates come from (ADR-0044). It needs no key. A missing or wrong value stops the start of the host.</summary>
public sealed class FrankfurterOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "ExchangeRates:Frankfurter";

    /// <summary>The address of the API, with a slash at the end.</summary>
    [Required]
    [Url]
    public string BaseAddress { get; init; } = string.Empty;

    /// <summary>How long one call may take. The job tries a failed call again.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan Timeout { get; init; }
}
