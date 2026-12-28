namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>A category.</summary>
public sealed class CategoryDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>The name.</summary>
    public required string Name { get; init; }
}
