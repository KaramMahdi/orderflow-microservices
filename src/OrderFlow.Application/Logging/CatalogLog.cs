using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Catalog: categories, products and stock. Never the text of a search.</summary>
internal static partial class CatalogLog
{
    [LoggerMessage(EventId = LogEventRanges.Catalog + 1, Level = LogLevel.Information, Message = "Creating a category")]
    public static partial void CreatingCategory(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 2, Level = LogLevel.Information, Message = "Category {CategoryId} created")]
    public static partial void CategoryCreated(this ILogger logger, Guid categoryId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 3, Level = LogLevel.Information, Message = "Reading category {CategoryId}")]
    public static partial void ReadingCategory(this ILogger logger, Guid categoryId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 4, Level = LogLevel.Information, Message = "Category {CategoryId} read")]
    public static partial void CategoryRead(this ILogger logger, Guid categoryId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 5, Level = LogLevel.Information, Message = "Listing categories")]
    public static partial void ListingCategories(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 6, Level = LogLevel.Information, Message = "{ItemCount} of {TotalCount} categories listed")]
    public static partial void CategoriesListed(this ILogger logger, int itemCount, int totalCount);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 7, Level = LogLevel.Information, Message = "Creating a product in category {CategoryId}")]
    public static partial void CreatingProduct(this ILogger logger, Guid categoryId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 8, Level = LogLevel.Information, Message = "Product {ProductId} created with the SKU {Sku} and {PriceCount} prices")]
    public static partial void ProductCreated(this ILogger logger, Guid productId, string sku, int priceCount);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 9, Level = LogLevel.Information, Message = "{UseCase}: changing product {ProductId}")]
    public static partial void ChangingProduct(this ILogger logger, string useCase, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 10, Level = LogLevel.Information, Message = "{UseCase}: product {ProductId} changed")]
    public static partial void ProductChanged(this ILogger logger, string useCase, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 11, Level = LogLevel.Information, Message = "{UseCase}: reading product {ProductId}")]
    public static partial void ReadingProduct(this ILogger logger, string useCase, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 12, Level = LogLevel.Information, Message = "{UseCase}: product {ProductId} read")]
    public static partial void ProductRead(this ILogger logger, string useCase, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 13, Level = LogLevel.Information, Message = "{UseCase}: listing products")]
    public static partial void ListingProducts(this ILogger logger, string useCase);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 14, Level = LogLevel.Information, Message = "{UseCase}: {ItemCount} of {TotalCount} products listed")]
    public static partial void ProductsListed(this ILogger logger, string useCase, int itemCount, int totalCount);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 15, Level = LogLevel.Information, Message = "Creating the stock of product {ProductId}")]
    public static partial void CreatingStock(this ILogger logger, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 16, Level = LogLevel.Information, Message = "Stock of product {ProductId} created with {OnHand} on hand")]
    public static partial void StockCreated(this ILogger logger, Guid productId, int onHand);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 17, Level = LogLevel.Information, Message = "Adjusting the stock of product {ProductId}")]
    public static partial void AdjustingStock(this ILogger logger, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 18, Level = LogLevel.Information, Message = "Stock of product {ProductId} adjusted from {PreviousOnHand} to {OnHand} on hand, {Reserved} reserved")]
    public static partial void StockAdjusted(this ILogger logger, Guid productId, int previousOnHand, int onHand, int reserved);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 19, Level = LogLevel.Information, Message = "Reading the stock of product {ProductId}")]
    public static partial void ReadingStock(this ILogger logger, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 20, Level = LogLevel.Information, Message = "Stock of product {ProductId} read")]
    public static partial void StockRead(this ILogger logger, Guid productId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 21, Level = LogLevel.Information, Message = "Releasing the reservations made before {ReservedBefore}")]
    public static partial void ReleasingExpiredReservations(this ILogger logger, DateTime reservedBefore);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 22, Level = LogLevel.Information, Message = "Reservation of order {OrderId} expired: stock released, order cancelled: {IsOrderCancelled}")]
    public static partial void ReservationExpired(this ILogger logger, Guid orderId, bool isOrderCancelled);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 23, Level = LogLevel.Warning, Message = "Order {OrderId} is paid, but its stock is still reserved: nothing released")]
    public static partial void PaidOrderStillReserved(this ILogger logger, Guid orderId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 24, Level = LogLevel.Information, Message = "Reservations of {OrderCount} orders released")]
    public static partial void ExpiredReservationsReleased(this ILogger logger, int orderCount);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 25, Level = LogLevel.Error, Message = "Reservation of order {OrderId} cannot be released: the order is skipped until the next run")]
    public static partial void ReservationNotReleased(this ILogger logger, Exception exception, Guid orderId);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 26, Level = LogLevel.Information, Message = "{CurrencyCount} currencies listed")]
    public static partial void CurrenciesListed(this ILogger logger, int currencyCount);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 27, Level = LogLevel.Information, Message = "Updating the exchange rates of {BaseCurrency} to {CurrencyCount} currencies")]
    public static partial void UpdatingExchangeRates(this ILogger logger, string baseCurrency, int currencyCount);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 28, Level = LogLevel.Warning, Message = "The provider gave no usable exchange rate from {BaseCurrency} to {Currency}: the last one stays")]
    public static partial void ExchangeRateNotUsable(this ILogger logger, string baseCurrency, string currency);

    [LoggerMessage(EventId = LogEventRanges.Catalog + 29, Level = LogLevel.Information, Message = "{UpdatedCount} exchange rates of {BaseCurrency} updated")]
    public static partial void ExchangeRatesUpdated(this ILogger logger, string baseCurrency, int updatedCount);
}
