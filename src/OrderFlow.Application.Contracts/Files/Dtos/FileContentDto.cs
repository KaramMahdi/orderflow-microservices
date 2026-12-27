namespace OrderFlow.Application.Contracts.Files.Dtos;

/// <summary>The content of a file, for a download.</summary>
public sealed class FileContentDto
{
    /// <summary>The name for the user who downloads it.</summary>
    public required string OriginalName { get; init; }

    /// <summary>The content type.</summary>
    public required string ContentType { get; init; }

    /// <summary>The content. The caller disposes it.</summary>
    public required Stream Content { get; init; }
}
