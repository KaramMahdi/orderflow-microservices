namespace Domain.Shared.Layer.Storage;

/// <summary>The answer of <see cref="IFileScanner"/>.</summary>
/// <param name="ThreatName">The name of the malware that was found; null when the content is clean.</param>
public sealed record FileScanResult(string? ThreatName)
{
    /// <summary>True when nothing was found.</summary>
    public bool IsClean => ThreatName is null;
}
