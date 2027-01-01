using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Customers. Ids only: never a name, an email or an address.</summary>
internal static partial class CustomersLog
{
    [LoggerMessage(EventId = LogEventRanges.Customers + 1, Level = LogLevel.Information, Message = "Registering a customer for the signed-in user")]
    public static partial void RegisteringCustomer(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Customers + 2, Level = LogLevel.Information, Message = "Customer {CustomerId} registered for the signed-in user")]
    public static partial void CustomerRegistered(this ILogger logger, Guid customerId);

    [LoggerMessage(EventId = LogEventRanges.Customers + 3, Level = LogLevel.Information, Message = "Reading the customer of the signed-in user")]
    public static partial void ReadingOwnCustomer(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Customers + 4, Level = LogLevel.Information, Message = "Reading customer {CustomerId}")]
    public static partial void ReadingCustomer(this ILogger logger, Guid customerId);

    [LoggerMessage(EventId = LogEventRanges.Customers + 5, Level = LogLevel.Information, Message = "Customer {CustomerId} read")]
    public static partial void CustomerRead(this ILogger logger, Guid customerId);

    [LoggerMessage(EventId = LogEventRanges.Customers + 6, Level = LogLevel.Information, Message = "Listing customers")]
    public static partial void ListingCustomers(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Customers + 7, Level = LogLevel.Information, Message = "{ItemCount} of {TotalCount} customers listed")]
    public static partial void CustomersListed(this ILogger logger, int itemCount, int totalCount);

    [LoggerMessage(EventId = LogEventRanges.Customers + 8, Level = LogLevel.Information, Message = "Changing the details of customer {CustomerId}")]
    public static partial void ChangingCustomer(this ILogger logger, Guid customerId);

    [LoggerMessage(EventId = LogEventRanges.Customers + 9, Level = LogLevel.Information, Message = "The details of customer {CustomerId} changed")]
    public static partial void CustomerChanged(this ILogger logger, Guid customerId);
}
