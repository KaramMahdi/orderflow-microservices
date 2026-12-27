using System.Net.Sockets;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.Options;
using nClam;

namespace Shared.Infrastructure.Scanning;

/// <summary>Streams the content to the ClamAV daemon in small chunks (its command INSTREAM), over one connection for each scan.</summary>
/// <param name="options">The address and the time limit.</param>
internal sealed class ClamAvFileScanner(IOptions<ClamAvOptions> options) : IFileScanner
{
    // nClam allocates one buffer of this size for each scan. Its own 128 KB would be in the large object heap.
    private const int ChunkSize = 64 * 1024;

    /// <inheritdoc />
    public async Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var result = await SendAsync(content, cancellationToken).ConfigureAwait(false);

        return result.Result switch
        {
            ClamScanResults.Clean => new FileScanResult(ThreatName: null),
            ClamScanResults.VirusDetected => new FileScanResult(result.InfectedFiles?.FirstOrDefault()?.VirusName ?? result.RawResult),

            // For example a stream above StreamMaxLength of the daemon. It was not scanned, so it is not clean.
            _ => throw new FileScannerException($"ClamAV gave no result: {result.RawResult}"),
        };
    }

    private async Task<ClamScanResult> SendAsync(Stream content, CancellationToken cancellationToken)
    {
        var settings = options.Value;

        // The upload limit is checked before the scan, and the daemon has a limit of its own.
        var client = new ClamClient(settings.Host, settings.Port) { MaxStreamSize = long.MaxValue, MaxChunkSize = ChunkSize };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

        try
        {
            // nClam gives its token to the reads and writes but not to the connection, so WaitAsync ends that one.
            return await client.SendAndScanFileAsync(content, timeout.Token).WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsConnectionError(exception) && !cancellationToken.IsCancellationRequested)
        {
            throw new FileScannerException("ClamAV did not answer.", exception);
        }
    }

    // A cancellation that is not of the caller is our time limit.
    private static bool IsConnectionError(Exception exception) =>
        exception is SocketException or IOException or OperationCanceledException or UnknownClamResponseException;
}
