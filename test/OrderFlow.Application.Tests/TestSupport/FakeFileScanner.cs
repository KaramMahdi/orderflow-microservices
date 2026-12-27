using Domain.Shared.Layer.Storage;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>Stands for ClamAV: reads the whole content, as the real one does, and gives the answer the test wants.</summary>
internal sealed class FakeFileScanner : IFileScanner
{
    /// <summary>What the scan finds, or null for a clean file. A test can also throw here, or do something in the middle of an upload.</summary>
    public Func<Task<string?>> FindThreatAsync { get; set; } = () => Task.FromResult<string?>(null);

    public long ScannedBytes { get; private set; }

    public async Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default)
    {
        using var counter = new MemoryStream();
        await content.CopyToAsync(counter, cancellationToken);
        ScannedBytes = counter.Length;

        return new FileScanResult(await FindThreatAsync());
    }
}
