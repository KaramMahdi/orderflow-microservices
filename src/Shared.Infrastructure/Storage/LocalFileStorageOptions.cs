using System.ComponentModel.DataAnnotations;

namespace Shared.Infrastructure.Storage;

/// <summary>Where the files are (ADR-0011). A missing value stops the start of the host.</summary>
public sealed class LocalFileStorageOptions
{
    /// <summary>The configuration section. The limits of an upload are in the same section and belong to the Files module.</summary>
    public const string SectionName = "FileStorage";

    /// <summary>The root folder: in a container, the path of the volume. A relative one starts at the working directory.</summary>
    [Required]
    public string RootPath { get; init; } = string.Empty;
}
