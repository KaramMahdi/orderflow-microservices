using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Application.Files;

/// <summary>The settings of the stored files (ADR-0012). A missing or wrong value stops the start of the host.</summary>
public sealed class FileStorageOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "FileStorage";

    /// <summary>How long an upload may stay Pending. After that it is stale, and the cleanup job marks it as Failed.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "7.00:00:00")]
    public TimeSpan PendingTimeout { get; init; }
}
