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

    [LoggerMessage(EventId = LogEventRanges.Payments + 7, Level = LogLevel.Information, Message = "Trying payment {PaymentId} again")]
    public static partial void RetryingPayment(this ILogger logger, Guid paymentId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 8, Level = LogLevel.Information, Message = "Collecting payment {PaymentId} of order {OrderId}, attempt {AttemptKey}")]
    public static partial void CollectingPayment(this ILogger logger, Guid paymentId, Guid orderId, string attemptKey);

    [LoggerMessage(EventId = LogEventRanges.Payments + 9, Level = LogLevel.Information, Message = "Payment {PaymentId} completed, order {OrderId} is paid. Provider reference {ProviderReference}")]
    public static partial void PaymentCompleted(this ILogger logger, Guid paymentId, Guid orderId, string? providerReference);

    [LoggerMessage(EventId = LogEventRanges.Payments + 10, Level = LogLevel.Information, Message = "Payment {PaymentId} declined, order {OrderId} keeps waiting for payment. Provider reference {ProviderReference}")]
    public static partial void PaymentDeclined(this ILogger logger, Guid paymentId, Guid orderId, string? providerReference);

    [LoggerMessage(EventId = LogEventRanges.Payments + 11, Level = LogLevel.Warning, Message = "Payment {PaymentId} came after the reservation of order {OrderId} expired. The money goes back")]
    public static partial void LatePayment(this ILogger logger, Guid paymentId, Guid orderId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 12, Level = LogLevel.Information, Message = "Payment {PaymentId} of order {OrderId} refunded")]
    public static partial void PaymentRefunded(this ILogger logger, Guid paymentId, Guid orderId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 13, Level = LogLevel.Information, Message = "Finishing the payments without an answer of the provider since {AskedBefore}")]
    public static partial void FinishingAbandonedPayments(this ILogger logger, DateTime askedBefore);

    [LoggerMessage(EventId = LogEventRanges.Payments + 14, Level = LogLevel.Information, Message = "{FinishedCount} abandoned payments finished")]
    public static partial void AbandonedPaymentsFinished(this ILogger logger, int finishedCount);

    [LoggerMessage(EventId = LogEventRanges.Payments + 15, Level = LogLevel.Error, Message = "Abandoned payment {PaymentId} could not be finished. A later run tries it again")]
    public static partial void AbandonedPaymentNotFinished(this ILogger logger, Exception exception, Guid paymentId);

    [LoggerMessage(EventId = LogEventRanges.Payments + 16, Level = LogLevel.Information, Message = "The provider knows no attempt {AttemptKey} of payment {PaymentId}, order {OrderId}: no money was collected")]
    public static partial void AttemptUnknownToProvider(this ILogger logger, Guid paymentId, Guid orderId, string attemptKey);
}
