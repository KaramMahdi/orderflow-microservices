using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Application.Exports;

/// <summary>The settings of the exports. A missing or wrong value stops the start of the host.</summary>
public sealed class ExportOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Export";

    /// <summary>The number of rows read, and held in memory, at a time.</summary>
    [Range(1, int.MaxValue)]
    public int BatchSize { get; init; }
}
