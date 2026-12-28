namespace OrderFlow.EntityFrameworkCore.Constants;

/// <summary>Columns that exist only in the database: the domain has no property for them (shadow properties).</summary>
public static class ColumnNames
{
    /// <summary>The rowversion used for optimistic concurrency.</summary>
    public const string RowVersion = nameof(RowVersion);

    /// <summary>The foreign key of a child to its Order.</summary>
    public const string OrderId = nameof(OrderId);

    /// <summary>The foreign key of a child to its Payment.</summary>
    public const string PaymentId = nameof(PaymentId);

    /// <summary>The foreign key of a child to its Product.</summary>
    public const string ProductId = nameof(ProductId);

    /// <summary>The foreign key of a child to its StockItem.</summary>
    public const string StockItemId = nameof(StockItemId);
}
