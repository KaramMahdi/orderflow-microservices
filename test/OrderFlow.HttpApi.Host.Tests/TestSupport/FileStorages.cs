using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>
/// The real storage, but every byte on the disk is changed and changed back when it is read. The scanner gets the real
/// content, and the antivirus of a developer machine sees nothing in the file.
/// </summary>
internal sealed class EncodedFileStorage(IFileStorage storage) : IFileStorage
{
    public Task<FileWriteResult> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default) =>
        storage.SaveAsync(relativePath, new EncodedStream(content), cancellationToken);

    public async Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default) =>
        new EncodedStream(await storage.OpenReadAsync(relativePath, cancellationToken));

    private sealed class EncodedStream(Stream stream) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => stream.CanSeek;

        public override bool CanWrite => false;

        public override long Length => stream.Length;

        public override long Position
        {
            get => stream.Position;
            set => stream.Position = value;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = stream.Read(buffer, offset, count);

            for (var index = offset; index < offset + read; index++)
            {
                buffer[index] ^= 0xFF;
            }

            return read;
        }

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => stream.Seek(offset, origin);

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                stream.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

/// <summary>The process ends before the storage writes, or in the middle of it.</summary>
/// <param name="storage">The real storage.</param>
/// <param name="writtenBytes">How much is on the disk at that moment, or null when the file does not exist yet.</param>
internal sealed class CrashingFileStorage(IFileStorage storage, int? writtenBytes) : IFileStorage
{
    public async Task<FileWriteResult> SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
    {
        if (writtenBytes is { } length)
        {
            var start = new byte[length];
            await content.ReadExactlyAsync(start, cancellationToken);
            await storage.SaveAsync(relativePath, new MemoryStream(start), cancellationToken);
        }

        throw new InvalidOperationException("The process ends here.");
    }

    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default) => storage.OpenReadAsync(relativePath, cancellationToken);
}

internal static class FileStorageExtensions
{
    /// <summary>Puts a storage of the test around the one that the host registered.</summary>
    public static void DecorateFileStorage(this IServiceCollection services, Func<IFileStorage, IFileStorage> decorate)
    {
        var storage = services.Single(service => service.ServiceType == typeof(IFileStorage)).ImplementationType!;
        services.AddSingleton(provider => decorate((IFileStorage)ActivatorUtilities.CreateInstance(provider, storage)));
    }
}
