using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Payments. Never card data.</summary>
internal static partial class PaymentsLog
{
    [LoggerMessage(EventId = LogEventRanges.Payments + 1, Level = LogLevel.Information, Message = "Starting the payment of order {OrderId}")]
    public static partial void StartingPayment(this ILogger logger, Guid orderId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 2, Level = LogLevel.Information, Message = "Payment {PaymentId} started for order {OrderId}: {Amount} {Currency}")]
    public static partial void PaymentStarted(this ILogger logger, Guid paymentId, Guid orderId, decimal amount, string currency);

    [LoggerMessage(EventId = LogEventRanges.Payments + 3, Level = LogLevel.Information, Message = "Reading payment {PaymentId}")]
    public static partial void ReadingPayment(this ILogger logger, Guid paymentId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 4, Level = LogLevel.Information, Message = "Payment {PaymentId} read")]
    public static partial void PaymentRead(this ILogger logger, Guid paymentId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 5, Level = LogLevel.Information, Message = "{UseCase}: listing the payments of order {OrderId}")]
    public static partial void ListingPayments(this ILogger logger, string useCase, Guid orderId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 6, Level = LogLevel.Information, Message = "{UseCase}: {ItemCount} of {TotalCount} payments of order {OrderId} listed")]
    public static partial void PaymentsListed(this ILogger logger, string useCase, Guid orderId, int itemCount, int totalCount);
}
