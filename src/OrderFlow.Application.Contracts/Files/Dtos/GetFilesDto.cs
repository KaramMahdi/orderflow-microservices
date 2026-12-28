using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Files.Dtos;

/// <summary>The input of the file list of a business record.</summary>
public sealed class GetFilesDto : PagedRequestDto
{
    /// <summary>The module of the record, one of the Modules constants.</summary>
    public string? ModuleName { get; init; }

    /// <summary>The entity of the record.</summary>
    public string? EntityName { get; init; }

    /// <summary>The id of the record.</summary>
    public Guid EntityId { get; init; }
}
