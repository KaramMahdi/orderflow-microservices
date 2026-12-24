namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of a new category.</summary>
public sealed class CreateCategoryDto
{
    /// <summary>The name, unique among categories.</summary>
    public string? Name { get; init; }
}
