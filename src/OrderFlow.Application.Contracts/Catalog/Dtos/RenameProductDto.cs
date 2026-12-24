namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of a product rename.</summary>
public sealed class RenameProductDto
{
    /// <summary>The new name.</summary>
    public string? Name { get; init; }
}
