using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of the stock of a product.</summary>
public sealed class StockAppService(
    StockManager stockManager,
    IStockItemRepository stockItemRepository,
    IProductRepository productRepository,
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    IMapper mapper,
    IInputValidator<CreateStockItemDto> createValidator,
    IInputValidator<AdjustStockDto> adjustValidator,
    IOptions<StockReservationOptions> reservationOptions,
    IOptions<PagingOptions> pagingOptions,
    TimeProvider timeProvider,
    ILogger<StockAppService> logger) : IStockAppService
{
    /// <inheritdoc />
    public async Task<StockItemAdminDto> CreateAsync(CreateStockItemDto input, CancellationToken cancellationToken = default)
    {
        createValidator.Validate(input);
        logger.CreatingStock(input.ProductId);

        var product = productRepository.GetQueryable().Where(product => product.Id == input.ProductId);

        if (await queryableExecuter.CountAsync(product, cancellationToken).ConfigureAwait(false) == 0)
        {
            throw new ErrorException(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, input.ProductId);
        }

        var stockItem = await stockManager.CreateAsync(input.ProductId, input.OnHand, cancellationToken).ConfigureAwait(false);
        await stockItemRepository.InsertAsync(stockItem, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.StockCreated(stockItem.ProductId, stockItem.OnHand);

        return mapper.Map<StockItemAdminDto>(stockItem);
    }

    /// <inheritdoc />
    public async Task<StockItemAdminDto> AdjustOnHandAsync(Guid productId, AdjustStockDto input, CancellationToken cancellationToken = default)
    {
        adjustValidator.Validate(input);
        logger.AdjustingStock(productId);

        var idQuery = OfProduct(productId).Select(item => (Guid?)item.Id);
        var id = await queryableExecuter.FirstOrDefaultAsync(idQuery, cancellationToken).ConfigureAwait(false) ?? throw NotFound(productId);
        var stockItem = await stockItemRepository.FindAsync(id, cancellationToken).ConfigureAwait(false) ?? throw NotFound(productId);
        var previous = stockItem.OnHand;

        stockItem.AdjustOnHand(input.OnHand);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.StockAdjusted(productId, previous, stockItem.OnHand, stockItem.Reserved);

        return mapper.Map<StockItemAdminDto>(stockItem);
    }

    /// <inheritdoc />
    public async Task<StockItemAdminDto> GetByProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        logger.ReadingStock(productId);

        var query = OfProduct(productId).ProjectToType<StockItemAdminDto>(mapper.Config);
        var stockItem = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw NotFound(productId);
        logger.StockRead(productId);

        return stockItem;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Index: <see cref="Domain.Shared.Persistence.IndexNames.StockMovements.ReservedByCreationTime"/>. One run takes the
    /// oldest orders, at most as many as the largest page; the next run takes the rest.
    /// </remarks>
    public async Task ReleaseExpiredReservationsAsync(CancellationToken cancellationToken = default)
    {
        var reservedBefore = timeProvider.GetLocalNow().DateTime - reservationOptions.Value.Lifetime;
        logger.ReleasingExpiredReservations(reservedBefore);

        var expired = stockItemRepository.GetQueryable()
            .SelectMany(stockItem => stockItem.Movements)
            .Where(new ExpiredReservationsSpecification(reservedBefore).ToExpression())
            .GroupBy(movement => movement.OrderId)
            .OrderBy(movements => movements.Min(movement => movement.CreationTime))
            .Select(movements => movements.Key)
            .Take(pagingOptions.Value.MaxPageSize);

        var released = 0;

        foreach (var orderId in await queryableExecuter.ToListAsync(expired, cancellationToken).ConfigureAwait(false))
        {
            if (await ReleaseExpiredAsync(orderId, cancellationToken).ConfigureAwait(false))
            {
                released++;
            }
        }

        logger.ExpiredReservationsReleased(released);
    }

    /// <summary>
    /// Releases the stock of one order and cancels it, in one transaction. A job that is interrupted between two orders
    /// has finished the first one.
    /// </summary>
    private async Task<bool> ReleaseExpiredAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await orderRepository.FindAsync(orderId, cancellationToken).ConfigureAwait(false);

        // The quantity was sold. Its movement should be Completed, and releasing it would sell it a second time.
        if (order is { Status: OrderStatus.Paid })
        {
            logger.PaidOrderStillReserved(orderId);

            return false;
        }

        var isCancelled = order?.CanChangeTo(OrderStatus.Cancelled) == true;

        if (isCancelled)
        {
            order!.Cancel();
        }

        // TODO(Milestone 12): lower the counter with a conditional UPDATE too. Until then an order that reserves the same
        // product at this moment can lose its change of the counter.
        await stockManager.ReleaseForOrderAsync(orderId, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.ReservationExpired(orderId, isCancelled);

        return true;
    }

    /// <summary>Index: <see cref="Domain.Shared.Persistence.IndexNames.StockItems.UniqueProduct"/>.</summary>
    private IQueryable<StockItem> OfProduct(Guid productId) =>
        stockItemRepository.GetQueryable().Where(stockItem => stockItem.ProductId == productId);

    private static ErrorException NotFound(Guid productId) => new(ErrorCode.NotFound, CatalogMessageKeys.StockItemNotFound, productId);
}
