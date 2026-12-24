using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of the product list of a category.</summary>
public sealed class GetProductsDto : PagedRequestDto
{
    /// <summary>The category.</summary>
    public Guid CategoryId { get; init; }
}
