using Domain.Shared.Layer.Dtos;

namespace OrderFlow.Application.Contracts.Catalog.Dtos;

/// <summary>The input of the product search (ADR-0014).</summary>
public sealed class SearchProductsDto : PagedRequestDto
{
    /// <summary>The start of the product name. The case and the Arabic letter forms do not matter.</summary>
    public string? Text { get; init; }
}
