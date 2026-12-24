using OrderFlow.Application.Contracts.Catalog.Dtos;

namespace OrderFlow.Application.Contracts.Catalog;

/// <summary>
/// The use cases of the stock of a product. Administration only: orders reserve stock through IOrderAppService.
/// </summary>
public interface IStockAppService
{
    /// <summary>Creates the stock record of a product that has none.</summary>
    /// <param name="input">The product and its quantity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<StockItemAdminDto> CreateAsync(CreateStockItemDto input, CancellationToken cancellationToken = default);

    /// <summary>Sets the quantity on hand of a product.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="input">The new quantity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<StockItemAdminDto> AdjustOnHandAsync(Guid productId, AdjustStockDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns the stock of a product.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<StockItemAdminDto> GetByProductAsync(Guid productId, CancellationToken cancellationToken = default);
}
