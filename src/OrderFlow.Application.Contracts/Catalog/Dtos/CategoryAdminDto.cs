using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>A category with its audit columns, for the administration.</summary>
public sealed class CategoryAdminDto : FullAuditedDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The name.</summary>
    public required string Name { get; init; }
}
