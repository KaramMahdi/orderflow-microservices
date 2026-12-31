using System.Net.Mime;

namespace OrderFlow.Domain.Files;

/// <summary>
/// A type of file the system can recognize: its content type, the extension of its storage name, and the bytes every
/// file of this type starts with (ADR-0011, ADR-0012). The options choose the allowed ones from this list.
/// </summary>
public sealed class FileType
{
    private readonly byte[] _signature;

    private FileType(string contentType, string extension, ReadOnlySpan<byte> signature)
    {
        ContentType = contentType;
        Extension = extension;
        _signature = signature.ToArray();
    }

    /// <summary>Every known type.</summary>
    public static IReadOnlyList<FileType> All { get; } =
    [
        new(MediaTypeNames.Image.Png, ".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        new(MediaTypeNames.Image.Jpeg, ".jpg", [0xFF, 0xD8, 0xFF]),
        // What "GIF87a" and "GIF89a" have in common.
        new(MediaTypeNames.Image.Gif, ".gif", "GIF8"u8),
        new(MediaTypeNames.Application.Pdf, ".pdf", "%PDF-"u8),
    ];

    /// <summary>The content type.</summary>
    public string ContentType { get; }

    /// <summary>The extension, with its dot.</summary>
    public string Extension { get; }

    /// <summary>The number of bytes <see cref="Matches"/> needs.</summary>
    public int SignatureLength => _signature.Length;

    /// <summary>Returns the type with this content type, or null when it is not known. The case does not matter.</summary>
    /// <param name="contentType">The content type.</param>
    public static FileType? Find(string? contentType) =>
        All.FirstOrDefault(type => string.Equals(type.ContentType, contentType, StringComparison.OrdinalIgnoreCase));

    /// <summary>Returns true when the content starts with the signature of this type.</summary>
    /// <param name="start">The first bytes of the content.</param>
    public bool Matches(ReadOnlySpan<byte> start) => start.StartsWith(_signature);
}
