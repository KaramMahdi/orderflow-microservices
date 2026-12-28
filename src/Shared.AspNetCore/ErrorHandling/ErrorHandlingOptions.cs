using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>How the shared error handler loads its messages (ADR-0021).</summary>
public sealed class ErrorHandlingOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "ErrorHandling";

    /// <summary>The largest number of texts kept in memory for the time the translations cannot be read.</summary>
    [Range(1, 100_000)]
    public int MessageCacheSize { get; init; }

    /// <summary>
    /// How long one text may take to load. When the database is down, the client waits for its error no longer than this.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.1", "00:00:30")]
    public TimeSpan MessageLoadTimeout { get; init; }
}
