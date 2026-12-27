namespace OrderFlow.Application.Contracts.Files.Dtos;

/// <summary>A file that was uploaded and is ready to be downloaded.</summary>
public sealed class FileDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The name the user uploaded.</summary>
    public required string OriginalName { get; init; }

    /// <summary>The content type.</summary>
    public required string ContentType { get; init; }

    /// <summary>The size in bytes.</summary>
    public long SizeBytes { get; init; }

    /// <summary>The SHA-256 of the content, as 64 lowercase hexadecimal characters.</summary>
    public required string Sha256 { get; init; }
}
