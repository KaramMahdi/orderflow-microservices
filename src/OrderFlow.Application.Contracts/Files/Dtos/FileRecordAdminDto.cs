using Domain.Shared.Layer.Dtos;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Contracts.Files.Dtos;

/// <summary>The metadata of a file with its audit columns, for the administration. The place on disk is never shown.</summary>
public sealed class FileRecordAdminDto : FullAuditedDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The name the user uploaded.</summary>
    public required string OriginalName { get; init; }

    /// <summary>The content type.</summary>
    public required string ContentType { get; init; }

    /// <summary>The size in bytes; zero until the content is saved.</summary>
    public long SizeBytes { get; init; }

    /// <summary>The SHA-256 of the content; null until the content is saved.</summary>
    public string? Sha256 { get; init; }

    /// <summary>The status.</summary>
    public FileStatus Status { get; init; }

    /// <summary>The module of the owning record.</summary>
    public required string ModuleName { get; init; }

    /// <summary>The entity of the owning record.</summary>
    public required string EntityName { get; init; }

    /// <summary>The id of the owning record.</summary>
    public Guid EntityId { get; init; }
}
