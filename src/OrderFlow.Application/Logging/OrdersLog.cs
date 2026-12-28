using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Orders. Ids, numbers and amounts only: never the delivery address.</summary>
internal static partial class OrdersLog
{
    [LoggerMessage(EventId = LogEventRanges.Orders + 1, Level = LogLevel.Information, Message = "Creating an order of {ItemCount} items for customer {CustomerId}")]
    public static partial void CreatingOrder(this ILogger logger, Guid customerId, int itemCount);

    [LoggerMessage(EventId = LogEventRanges.Orders + 2, Level = LogLevel.Information, Message = "Order {OrderId} ({OrderNumber}) created and confirmed for customer {CustomerId}: {TotalAmount} {Currency}")]
    public static partial void OrderCreated(this ILogger logger, Guid orderId, string orderNumber, Guid customerId, decimal totalAmount, string currency);

    [LoggerMessage(EventId = LogEventRanges.Orders + 3, Level = LogLevel.Information, Message = "{UseCase}: reading order {OrderKey}")]
    public static partial void ReadingOrder(this ILogger logger, string useCase, string orderKey);

    [LoggerMessage(EventId = LogEventRanges.Orders + 4, Level = LogLevel.Information, Message = "{UseCase}: order {OrderKey} read")]
    public static partial void OrderRead(this ILogger logger, string useCase, string orderKey);

    [LoggerMessage(EventId = LogEventRanges.Orders + 5, Level = LogLevel.Information, Message = "{UseCase}: listing orders")]
    public static partial void ListingOrders(this ILogger logger, string useCase);

    [LoggerMessage(EventId = LogEventRanges.Orders + 6, Level = LogLevel.Information, Message = "{UseCase}: {ItemCount} of {TotalCount} orders listed")]
    public static partial void OrdersListed(this ILogger logger, string useCase, int itemCount, int totalCount);
}
