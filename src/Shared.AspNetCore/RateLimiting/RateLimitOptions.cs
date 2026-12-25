using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.RateLimiting;

/// <summary>The numbers of the rate limiting policies (ADR-0002).</summary>
public sealed class RateLimitOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "RateLimiting";

    /// <summary>How many orders one user can send in a window. A refused order counts too.</summary>
    [Range(1, int.MaxValue)]
    public int CreateOrderPermitLimit { get; init; }

    /// <summary>The length of the window.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan CreateOrderWindow { get; init; }
}
