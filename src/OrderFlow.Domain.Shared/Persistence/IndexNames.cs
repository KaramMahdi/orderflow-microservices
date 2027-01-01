namespace OrderFlow.Domain.Shared.Persistence;

/// <summary>
/// The database index names, one nested class per table: IX_ for an index, UX_ for a unique one.
/// Their properties and the queries they serve are in docs/indexes.md. Every list or search query
/// names the index that serves it (golden rule 15).
/// </summary>
public static class IndexNames
{
    /// <summary>Indexes of the Categories table.</summary>
    public static class Categories
    {
        /// <summary>Name lookup and uniqueness.</summary>
        public const string UniqueName = "UX_Categories_Name";
    }

    /// <summary>Indexes of the Products table.</summary>
    public static class Products
    {
        /// <summary>The active products of a category, sorted by name.</summary>
        public const string ActiveByCategoryName = "IX_Products_CategoryId_Name";

        /// <summary>SKU lookup and uniqueness.</summary>
        public const string UniqueSku = "UX_Products_Sku";

        /// <summary>Prefix search on the normalized name (ADR-0014).</summary>
        public const string ByNormalizedName = "IX_Products_NormalizedName";
    }

    /// <summary>Indexes of the ProductPrices table.</summary>
    public static class ProductPrices
    {
        /// <summary>The price of a product in a currency; one per currency.</summary>
        public const string UniqueProductCurrency = "UX_ProductPrices_ProductId_Currency";
    }

    /// <summary>Indexes of the ExchangeRates table.</summary>
    public static class ExchangeRates
    {
        /// <summary>The rates of a base currency; one per currency (ADR-0044).</summary>
        public const string UniqueBaseCurrency = "UX_ExchangeRates_BaseCurrency_Currency";
    }

    /// <summary>Indexes of the StockItems table.</summary>
    public static class StockItems
    {
        /// <summary>The stock of a product; one row per product.</summary>
        public const string UniqueProduct = "UX_StockItems_ProductId";
    }

    /// <summary>Indexes of the StockMovements table.</summary>
    public static class StockMovements
    {
        /// <summary>The movement of an order in a stock item; one per order and product.</summary>
        public const string UniqueStockItemOrder = "UX_StockMovements_StockItemId_OrderId";

        /// <summary>The Reserved movements older than the cut-off (the expiry job).</summary>
        public const string ReservedByCreationTime = "IX_StockMovements_Status_CreationTime";

        /// <summary>The movements of an order.</summary>
        public const string ByOrder = "IX_StockMovements_OrderId";
    }

    /// <summary>Indexes of the Customers table.</summary>
    public static class Customers
    {
        /// <summary>Email lookup and uniqueness.</summary>
        public const string UniqueEmail = "UX_Customers_Email";

        /// <summary>The customer of an Identity user; one per user.</summary>
        public const string UniqueUser = "UX_Customers_UserId";
    }

    /// <summary>Indexes of the Orders table.</summary>
    public static class Orders
    {
        /// <summary>"My orders", newest first.</summary>
        public const string ByCustomerCreated = "IX_Orders_CustomerId_CreationTime";

        /// <summary>Lookup by business number.</summary>
        public const string UniqueOrderNumber = "UX_Orders_OrderNumber";

        /// <summary>The operations queues: the open orders of a status, newest first.</summary>
        public const string OpenByStatusCreated = "IX_Orders_Status_CreationTime";

        /// <summary>All orders, newest first (the administration list).</summary>
        public const string ByCreated = "IX_Orders_CreationTime";
    }

    /// <summary>Indexes of the OrderNumberCounters table.</summary>
    public static class OrderNumberCounters
    {
        /// <summary>The counter of a year; one per year, also across deleted rows (ADR-0024).</summary>
        public const string UniqueYear = "UX_OrderNumberCounters_Year";
    }

    /// <summary>Indexes of the OrderItems table.</summary>
    public static class OrderItems
    {
        /// <summary>The items of an order.</summary>
        public const string ByOrder = "IX_OrderItems_OrderId";
    }

    /// <summary>Indexes of the Payments table.</summary>
    public static class Payments
    {
        /// <summary>The payments of an order.</summary>
        public const string ByOrderStatus = "IX_Payments_OrderId_Status";

        /// <summary>Provider callbacks and duplicate protection.</summary>
        public const string UniqueProviderReference = "UX_Payments_ProviderReference";

        /// <summary>One payment per order, unless the earlier one was refunded.</summary>
        public const string UniqueOrder = "UX_Payments_OrderId";

        /// <summary>The payments whose provider did not answer (the job that finishes them).</summary>
        public const string ByProviderAskedAt = "IX_Payments_ProviderAskedAt";
    }

    /// <summary>Indexes of the PaymentAttempts table.</summary>
    public static class PaymentAttempts
    {
        /// <summary>The attempts of a payment.</summary>
        public const string ByPayment = "IX_PaymentAttempts_PaymentId";
    }

    /// <summary>Indexes of the Notifications table.</summary>
    public static class Notifications
    {
        /// <summary>The notifications of a recipient, newest first.</summary>
        public const string ByRecipientCreated = "IX_Notifications_RecipientId_CreationTime";

        /// <summary>The pending notifications due for a try.</summary>
        public const string PendingByNextAttempt = "IX_Notifications_NextAttemptAt";
    }

    /// <summary>Indexes of the FileRecords table.</summary>
    public static class FileRecords
    {
        /// <summary>The files of a business record.</summary>
        public const string ByOwner = "IX_FileRecords_ModuleName_EntityName_EntityId";

        /// <summary>The name on disk is never duplicated.</summary>
        public const string UniqueStorageName = "UX_FileRecords_StorageName";

        /// <summary>The stale Pending records (the cleanup job).</summary>
        public const string PendingByCreationTime = "IX_FileRecords_Status_CreationTime";
    }

    /// <summary>Indexes of the Translations table.</summary>
    public static class Translations
    {
        /// <summary>One text per message key and language.</summary>
        public const string UniqueKeyLanguage = "UX_Translations_ModuleName_ListName_Name_Language";

        /// <summary>Every text of a module in a language.</summary>
        public const string ByModuleLanguage = "IX_Translations_ModuleName_Language";
    }
}
