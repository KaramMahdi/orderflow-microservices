namespace Domain.Shared.Layer.Storage;

/// <summary>
/// Looks for malware in file content (ADR-0012). Implemented once in Shared.Infrastructure (ADR-0017). The content is
/// streamed to the scanner, never loaded whole into memory.
/// </summary>
public interface IFileScanner
{
    /// <summary>
    /// Scans the stream from its current position. It throws when the scanner gives no clear answer: content that was
    /// not scanned is never reported as clean.
    /// </summary>
    /// <param name="content">The content. The caller disposes it.</param>
    /// <param name="cancellationToken">Cancels the scan.</param>
    Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default);
}
