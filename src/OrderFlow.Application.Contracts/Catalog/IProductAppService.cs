using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Catalog.Dtos;

namespace OrderFlow.Application.Contracts.Catalog;

/// <summary>
/// The use cases of products and their prices.
/// </summary>
public interface IProductAppService
{
    /// <summary>Creates a product, active and with the given prices. Administration only.</summary>
    /// <param name="input">The product.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> CreateAsync(CreateProductDto input, CancellationToken cancellationToken = default);

    /// <summary>Changes the name. Administration only.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="input">The new name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> RenameAsync(Guid id, RenameProductDto input, CancellationToken cancellationToken = default);

    /// <summary>Sets the price in one currency: adds it, or changes the existing one. Administration only.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="input">The price.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> SetPriceAsync(Guid id, MoneyDto input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets or replaces the image: an Active image file that was uploaded for this product. The old file stays.
    /// Administration only.
    /// </summary>
    /// <param name="id">The product id.</param>
    /// <param name="input">The file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> SetImageAsync(Guid id, SetProductImageDto input, CancellationToken cancellationToken = default);

    /// <summary>Lists the product again. Does nothing when it is already active. Administration only.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Takes the product out of the lists; it can no longer be ordered. Does nothing when it is already inactive. Administration only.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a product, also when it is inactive.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the active products of a category, sorted by name.</summary>
    /// <param name="input">The category and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<ProductListItemDto>> GetListAsync(GetProductsDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the active products whose name starts with a text, sorted by normalized name (ADR-0014).</summary>
    /// <param name="input">The text and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<ProductListItemDto>> SearchAsync(SearchProductsDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns a product with its audit columns. Administration only.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<ProductAdminDto> GetForAdminAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of all products, inactive ones included, sorted by SKU. Administration only.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<ProductAdminDto>> GetListForAdminAsync(PagedRequestDto input, CancellationToken cancellationToken = default);
}
