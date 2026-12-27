using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Logging;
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
    IOptions<StockOptions> stockOptions,
    IEnumerable<IExceptionMapper> exceptionMappers,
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
    /// Index: <see cref="Domain.Shared.Persistence.IndexNames.StockMovements.ReservedByCreationTime"/>. It reads the orders
    /// in batches, the oldest first, until none is left.
    /// </remarks>
    public async Task ReleaseExpiredReservationsAsync(CancellationToken cancellationToken = default)
    {
        var reservedBefore = timeProvider.GetLocalNow().DateTime - stockOptions.Value.ReservationLifetime;
        logger.ReleasingExpiredReservations(reservedBefore);

        // They stay Reserved, so without this list every batch would find them again.
        var skipped = new List<Guid>();
        var released = 0;

        while (await ReadExpiredAsync(reservedBefore, skipped, cancellationToken).ConfigureAwait(false) is { Count: > 0 } orderIds)
        {
            foreach (var orderId in orderIds)
            {
                if (await TryReleaseExpiredAsync(orderId, cancellationToken).ConfigureAwait(false))
                {
                    released++;
                }
                else
                {
                    skipped.Add(orderId);
                }
            }
        }

        logger.ExpiredReservationsReleased(released);
    }

    private Task<List<Guid>> ReadExpiredAsync(DateTime reservedBefore, List<Guid> skipped, CancellationToken cancellationToken)
    {
        var expired = stockItemRepository.GetQueryable()
            .SelectMany(stockItem => stockItem.Movements)
            .Where(new ExpiredReservationsSpecification(reservedBefore).ToExpression())
            .Where(movement => !skipped.Contains(movement.OrderId))
            .GroupBy(movement => movement.OrderId)
            .OrderBy(movements => movements.Min(movement => movement.CreationTime))
            .Select(movements => movements.Key)
            .Take(stockOptions.Value.ReleaseBatchSize);

        return queryableExecuter.ToListAsync(expired, cancellationToken);
    }

    /// <summary>
    /// Releases the stock of one order and cancels it, in one transaction. A job that is interrupted between two orders
    /// has finished the first one. An order that cannot be released is skipped (ADR-0001); any other error, such as a
    /// database that does not answer, ends the run, and Hangfire runs it again.
    /// </summary>
    private async Task<bool> TryReleaseExpiredAsync(Guid orderId, CancellationToken cancellationToken)
    {
        bool? isCancelled = null;

        try
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async () => isCancelled = await ReleaseExpiredAsync(orderId, cancellationToken).ConfigureAwait(false),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsRefusal(exception))
        {
            logger.ReservationNotReleased(exception, orderId);

            return false;
        }

        if (isCancelled is null)
        {
            return false;
        }

        logger.ReservationExpired(orderId, isCancelled.Value);

        return true;
    }

    /// <summary>Returns whether the order was cancelled too, and null when there was nothing to release.</summary>
    private async Task<bool?> ReleaseExpiredAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await orderRepository.FindAsync(orderId, cancellationToken).ConfigureAwait(false);

        // The quantity was sold. Its movement should be Completed, and releasing it would sell it a second time.
        if (order is { Status: OrderStatus.Paid })
        {
            logger.PaidOrderStillReserved(orderId);

            return null;
        }

        var changed = await stockManager.ReleaseForOrderAsync(orderId, cancellationToken).ConfigureAwait(false);

        // Somebody else completed or released it after the batch was read.
        if (changed.Count == 0)
        {
            return null;
        }

        var isCancelled = order?.CanChangeTo(OrderStatus.Cancelled) == true;

        if (isCancelled)
        {
            order!.Cancel();
        }

        return isCancelled;
    }

    /// <summary>An error below 500 is about this order only: a rule, a concurrent change or a constraint.</summary>
    private bool IsRefusal(Exception exception)
    {
        var error = exception as ErrorException ?? exceptionMappers.Select(mapper => mapper.Map(exception)).FirstOrDefault(mapped => mapped is not null);

        return error is { Code: < ErrorCode.InternalServerError };
    }

    /// <summary>Index: <see cref="Domain.Shared.Persistence.IndexNames.StockItems.UniqueProduct"/>.</summary>
    private IQueryable<StockItem> OfProduct(Guid productId) =>
        stockItemRepository.GetQueryable().Where(stockItem => stockItem.ProductId == productId);

    private static ErrorException NotFound(Guid productId) => new(ErrorCode.NotFound, CatalogMessageKeys.StockItemNotFound, productId);
}
