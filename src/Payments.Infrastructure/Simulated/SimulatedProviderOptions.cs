using System.ComponentModel.DataAnnotations;

namespace Payments.Infrastructure.Simulated;

/// <summary>The settings of the simulated provider. A missing or wrong value stops the start of the host.</summary>
public sealed class SimulatedProviderOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Payments:SimulatedProvider";

    /// <summary>The answer of the provider.</summary>
    [EnumDataType(typeof(SimulatedOutcome))]
    public SimulatedOutcome Outcome { get; init; }

    /// <summary>How long the adapter waits for an answer.</summary>
    [Range(typeof(TimeSpan), "00:00:00.1", "00:01:00")]
    public TimeSpan Timeout { get; init; }
}
