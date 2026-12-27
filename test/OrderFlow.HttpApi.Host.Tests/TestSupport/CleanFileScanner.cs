using Domain.Shared.Layer.Storage;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>Stands for ClamAV, whose adapter has tests of its own: every file is clean.</summary>
internal sealed class CleanFileScanner : IFileScanner
{
    public Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default) => Task.FromResult(new FileScanResult(ThreatName: null));
}
