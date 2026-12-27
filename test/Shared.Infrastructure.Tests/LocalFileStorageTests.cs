using System.Security.Cryptography;
using Domain.Shared.Layer.Storage;
using Shared.Infrastructure.Tests.TestSupport;

namespace Shared.Infrastructure.Tests;

/// <summary>The files in a real folder (ADR-0011).</summary>
public sealed class LocalFileStorageTests : IDisposable
{
    private const string RelativePath = "Catalog/2026/12/file.pdf";

    // Every test has a folder of its own.
    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "files", Guid.NewGuid().ToString("N"));

    private readonly IFileStorage _storage;

    public LocalFileStorageTests()
    {
        _storage = Adapters.Create<IFileStorage>(("FileStorage:RootPath", _root));
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>Only the folder of this test. The storage itself deletes nothing.</summary>
    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData((64 * 1024) + 1)]
    public async Task AFileIsSavedWithItsSizeAndHashAndReadBack(int size)
    {
        var content = RandomNumberGenerator.GetBytes(size);

        var result = await _storage.SaveAsync(RelativePath, new MemoryStream(content), CancellationToken);

        Assert.Equal(new FileWriteResult(size, Convert.ToHexStringLower(SHA256.HashData(content))), result);
        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_root, "Catalog", "2026", "12", "file.pdf"), CancellationToken));

        await using var saved = await _storage.OpenReadAsync(RelativePath, CancellationToken);
        using var copy = new MemoryStream();
        await saved.CopyToAsync(copy, CancellationToken);
        Assert.Equal(content, copy.ToArray());
    }

    /// <summary>50 MB pass through a small buffer: neither the reads nor the memory grow with the file.</summary>
    [Fact]
    public async Task ALargeFileNeedsNoMoreMemoryThanASmallOne()
    {
        const long size = 50 * 1024 * 1024;
        var content = new ZeroStream(size);
        var before = GC.GetTotalAllocatedBytes(precise: true);

        var result = await _storage.SaveAsync(RelativePath, content, CancellationToken);

        Assert.Equal(size, result.Size);
        Assert.InRange(content.LargestRead, 1, 128 * 1024);
        Assert.InRange(GC.GetTotalAllocatedBytes(precise: true) - before, 0, size / 4);
    }

    [Fact]
    public async Task AnExistingFileIsNeverOverwritten()
    {
        await _storage.SaveAsync(RelativePath, new MemoryStream([1]), CancellationToken);

        await Assert.ThrowsAsync<IOException>(() => _storage.SaveAsync(RelativePath, new MemoryStream([2]), CancellationToken));

        Assert.Equal([1], await File.ReadAllBytesAsync(Path.Combine(_root, RelativePath), CancellationToken));
    }

    [Theory]
    [InlineData("../outside.pdf")]
    [InlineData("Catalog/../../outside.pdf")]
    [InlineData("/outside.pdf")]
    [InlineData(".")]
    [InlineData(" ")]
    public async Task APathOutsideTheRootIsRefused(string relativePath)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.SaveAsync(relativePath, new MemoryStream([1]), CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.OpenReadAsync(relativePath, CancellationToken));
    }
}
