using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.Logging;

/// <summary>
/// The settings of the log file that must not be missing: Serilog reads the same section, and would only leave the file
/// out. A missing path stops the start of the host.
/// </summary>
public sealed class LogFileOptions
{
    /// <summary>The configuration section: the arguments of the File sink.</summary>
    public const string SectionName = "Serilog:WriteTo:File:Args";

    /// <summary>The path of the file. The date goes before the extension.</summary>
    [Required]
    public string Path { get; init; } = string.Empty;
}
