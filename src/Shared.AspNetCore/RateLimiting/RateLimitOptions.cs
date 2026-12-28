using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.RateLimiting;

/// <summary>The numbers of the rate limiting policies (ADR-0001, ADR-0002, ADR-0012).</summary>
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

    /// <summary>How many files one user can upload in a window. A refused upload counts too.</summary>
    [Range(1, int.MaxValue)]
    public int UploadFilePermitLimit { get; init; }

    /// <summary>The length of the window.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan UploadFileWindow { get; init; }

    /// <summary>How many attempts to pay one user has in a window. A declined or refused attempt counts too.</summary>
    [Range(1, int.MaxValue)]
    public int CollectPaymentPermitLimit { get; init; }

    /// <summary>The length of the window.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan CollectPaymentWindow { get; init; }
}
