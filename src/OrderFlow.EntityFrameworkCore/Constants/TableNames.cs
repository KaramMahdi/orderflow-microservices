namespace OrderFlow.EntityFrameworkCore.Constants;

/// <summary>The table names.</summary>
public static class TableNames
{
    /// <summary>The product categories (Catalog).</summary>
    public const string Categories = nameof(Categories);

    /// <summary>Products (Catalog).</summary>
    public const string Products = nameof(Products);

    /// <summary>The prices of the products (Catalog).</summary>
    public const string ProductPrices = nameof(ProductPrices);

    /// <summary>The exchange rates (Catalog, ADR-0044).</summary>
    public const string ExchangeRates = nameof(ExchangeRates);

    /// <summary>The stock of the products (Catalog).</summary>
    public const string StockItems = nameof(StockItems);

    /// <summary>The stock movements (Catalog).</summary>
    public const string StockMovements = nameof(StockMovements);

    /// <summary>Customers.</summary>
    public const string Customers = nameof(Customers);

    /// <summary>Orders.</summary>
    public const string Orders = nameof(Orders);

    /// <summary>The items of the orders.</summary>
    public const string OrderItems = nameof(OrderItems);

    /// <summary>The last order number of each year (ADR-0024).</summary>
    public const string OrderNumberCounters = nameof(OrderNumberCounters);

    /// <summary>Payments.</summary>
    public const string Payments = nameof(Payments);

    /// <summary>The attempts of the payments.</summary>
    public const string PaymentAttempts = nameof(PaymentAttempts);

    /// <summary>Notifications.</summary>
    public const string Notifications = nameof(Notifications);

    /// <summary>File records (Files).</summary>
    public const string FileRecords = nameof(FileRecords);

    /// <summary>The message texts, one row per key and language (ADR-0021).</summary>
    public const string Translations = nameof(Translations);
}
