using System.Globalization;
using System.Text;
using Domain.Shared.Layer.Storage;
using Shared.Infrastructure.Tests.TestSupport;

namespace Shared.Infrastructure.Tests;

/// <summary>The scanner with a real ClamAV (ADR-0012).</summary>
public sealed class ClamAvFileScannerTests(ClamAvFixture clamAv) : IClassFixture<ClamAvFixture>
{
    private readonly IFileScanner _scanner = Adapters.Create<IFileScanner>(
        ("FileStorage:ClamAv:Host", clamAv.Host), ("FileStorage:ClamAv:Port", clamAv.Port.ToString(CultureInfo.InvariantCulture)));

    [Fact]
    public async Task ACleanFileIsCleanAndItsStreamStaysOpen()
    {
        using var content = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.7 a small document"));

        var result = await ScanAsync(content);

        Assert.Equal((true, null), (result.IsClean, result.ThreatName));
        Assert.True(content.CanRead);
    }

    [Fact]
    public async Task TheTestVirusIsFound()
    {
        using var content = new MemoryStream(Eicar.CreateFile());

        var result = await ScanAsync(content);

        Assert.False(result.IsClean);
        Assert.Contains("Eicar", result.ThreatName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A correct signature is no proof: the malware is inside a real PDF.</summary>
    [Fact]
    public async Task TheTestVirusInsideAPdfIsFound()
    {
        using var content = new MemoryStream(Eicar.CreatePdf());

        Assert.False((await ScanAsync(content)).IsClean);
    }

    /// <summary>
    /// The largest upload that the options allow is still scanned: the daemon and nClam have limits of their own. It passes
    /// through a buffer that stays out of the large object heap (golden rule 10).
    /// </summary>
    [Fact]
    public async Task ALargeFileIsScanned()
    {
        const int largeObject = 85_000;
        using var content = new ZeroStream(25 * 1024 * 1024);

        Assert.True((await ScanAsync(content)).IsClean);
        Assert.InRange(content.LargestRead, 1, largeObject - 1);
    }

    private Task<FileScanResult> ScanAsync(Stream content) => _scanner.ScanAsync(content, TestContext.Current.CancellationToken);
}
