using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of the stock of a product.</summary>
public sealed partial class StockAppService(
    StockManager stockManager,
    IStockItemRepository stockItemRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    IMapper mapper,
    IInputValidator<CreateStockItemDto> createValidator,
    IInputValidator<AdjustStockDto> adjustValidator,
    ILogger<StockAppService> logger) : IStockAppService
{
    /// <inheritdoc />
    public async Task<StockItemAdminDto> CreateAsync(CreateStockItemDto input, CancellationToken cancellationToken = default)
    {
        createValidator.Validate(input);

        var product = productRepository.GetQueryable().Where(product => product.Id == input.ProductId);

        if (await queryableExecuter.CountAsync(product, cancellationToken).ConfigureAwait(false) == 0)
        {
            throw new ErrorException(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, input.ProductId);
        }

        var stockItem = await stockManager.CreateAsync(input.ProductId, input.OnHand, cancellationToken).ConfigureAwait(false);
        await stockItemRepository.InsertAsync(stockItem, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogCreated(logger, stockItem.ProductId, stockItem.OnHand);

        return mapper.Map<StockItemAdminDto>(stockItem);
    }

    /// <inheritdoc />
    public async Task<StockItemAdminDto> AdjustOnHandAsync(Guid productId, AdjustStockDto input, CancellationToken cancellationToken = default)
    {
        adjustValidator.Validate(input);

        var idQuery = OfProduct(productId).Select(item => (Guid?)item.Id);
        var id = await queryableExecuter.FirstOrDefaultAsync(idQuery, cancellationToken).ConfigureAwait(false) ?? throw NotFound(productId);
        var stockItem = await stockItemRepository.FindAsync(id, cancellationToken).ConfigureAwait(false) ?? throw NotFound(productId);
        var previous = stockItem.OnHand;

        stockItem.AdjustOnHand(input.OnHand);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogAdjusted(logger, productId, previous, stockItem.OnHand, stockItem.Reserved);

        return mapper.Map<StockItemAdminDto>(stockItem);
    }

    /// <inheritdoc />
    public async Task<StockItemAdminDto> GetByProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var query = OfProduct(productId).ProjectToType<StockItemAdminDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw NotFound(productId);
    }

    /// <summary>Index: <see cref="Domain.Shared.Persistence.IndexNames.StockItems.UniqueProduct"/>.</summary>
    private IQueryable<StockItem> OfProduct(Guid productId) =>
        stockItemRepository.GetQueryable().Where(stockItem => stockItem.ProductId == productId);

    private static ErrorException NotFound(Guid productId) => new(ErrorCode.NotFound, CatalogMessageKeys.StockItemNotFound, productId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stock of product {ProductId} created with {OnHand} on hand")]
    private static partial void LogCreated(ILogger logger, Guid productId, int onHand);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stock of product {ProductId} adjusted from {PreviousOnHand} to {OnHand} on hand, {Reserved} reserved")]
    private static partial void LogAdjusted(ILogger logger, Guid productId, int previousOnHand, int onHand, int reserved);
}
