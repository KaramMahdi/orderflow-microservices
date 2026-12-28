using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Catalog.Dtos;

namespace OrderFlow.Application.Contracts.Catalog;

/// <summary>
/// The use cases of categories.
/// </summary>
public interface ICategoryAppService
{
    /// <summary>Creates a category. Administration only.</summary>
    /// <param name="input">The category.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CategoryAdminDto> CreateAsync(CreateCategoryDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns a category.</summary>
    /// <param name="id">The category id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CategoryDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the categories, sorted by name.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<CategoryDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default);
}
