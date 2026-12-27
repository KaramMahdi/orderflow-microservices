using System.ComponentModel.DataAnnotations;
using OrderFlow.Domain.Files;

namespace OrderFlow.Application.Files;

/// <summary>
/// What may be uploaded, and for how long an upload may take (ADR-0012). The root folder and the scanner have their own
/// options in Shared.Infrastructure. A missing or wrong value stops the start of the host.
/// </summary>
public sealed class FileStorageOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "FileStorage";

    // 25 MiB: the default StreamMaxLength of ClamAV, which refuses to scan more. Kestrel reads no body above 28.6 MiB.
    private const long HighestUploadLimit = 25 * 1024 * 1024;

    // A week.
    private const int HighestPendingTimeoutMinutes = 7 * 24 * 60;

    /// <summary>The largest file, in bytes.</summary>
    [Range(1, HighestUploadLimit)]
    public long MaxUploadBytes { get; init; }

    /// <summary>The allowed content types, each one of <see cref="FileType.All"/>.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> AllowedContentTypes { get; init; } = [];

    /// <summary>How long an upload may stay Pending. After that it is stale, and the cleanup job marks it as Failed.</summary>
    [Range(1, HighestPendingTimeoutMinutes)]
    public int PendingTimeoutMinutes { get; init; }

    /// <summary>How many stale uploads one run of the cleanup job marks at most, the oldest first. The next run goes on.</summary>
    [Range(1, 1000)]
    public int StaleBatchSize { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        AllowedContentTypes.Where(contentType => FileType.Find(contentType) is null).Select(contentType => new ValidationResult(
            $"{SectionName}:{nameof(AllowedContentTypes)} has {contentType}, whose signature is not known. Known: {string.Join(", ", FileType.All.Select(type => type.ContentType))}.",
            [nameof(AllowedContentTypes)]));
}
