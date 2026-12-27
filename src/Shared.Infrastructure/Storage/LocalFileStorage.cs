using System.Buffers;
using System.Security.Cryptography;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Storage;

/// <summary>Keeps the files in a folder of the server: a Docker volume (ADR-0011).</summary>
/// <param name="options">The root folder.</param>
internal sealed class LocalFileStorage(IOptions<LocalFileStorageOptions> options) : IFileStorage
{
    // The memory one copy needs, whatever the size of the file. Below 85,000 bytes, so it never reaches the large object heap.
    private const int CopyBufferSize = 64 * 1024;

    // Our own buffer is enough: the stream needs none.
    private const int NoStreamBuffer = 0;

    private readonly string _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.Value.RootPath));

    /// <inheritdoc />
    public async Task<FileWriteResult> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var path = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // CreateNew: an existing file is never overwritten.
        var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, NoStreamBuffer, FileOptions.Asynchronous);

        await using (file.ConfigureAwait(false))
        {
            var result = await CopyAsync(content, file, cancellationToken).ConfigureAwait(false);

            // On the disk before the record becomes Active: a crash after that must not leave an Active file without its content.
            RandomAccess.FlushToDisk(file.SafeFileHandle);

            return result;
        }
    }

    /// <inheritdoc />
    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult<Stream>(new FileStream(
            GetFullPath(relativePath), FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan));
    }

    private static async Task<FileWriteResult> CopyAsync(Stream content, FileStream file, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
        var size = 0L;

        try
        {
            int read;

            while ((read = await content.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                size += read;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return new FileWriteResult(size, Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

    /// <summary>The paths come from our own records, never from a user. A path outside the root is a mistake of ours, and it stops here.</summary>
    private string GetFullPath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var path = Path.GetFullPath(relativePath, _root);

        return path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? path
            : throw new ArgumentException("The path leaves the root folder of the files.", nameof(relativePath));
    }
}
