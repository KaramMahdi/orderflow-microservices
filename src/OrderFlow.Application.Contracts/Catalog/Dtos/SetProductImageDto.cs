namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of a new product image.</summary>
public sealed class SetProductImageDto
{
    /// <summary>The id of the uploaded file.</summary>
    public Guid FileId { get; init; }
}
