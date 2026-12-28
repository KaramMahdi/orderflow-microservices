namespace OrderFlow.EntityFrameworkCore.Constants;

/// <summary>The CHECK constraint names.</summary>
public static class CheckConstraintNames
{
    /// <summary>Reserved is never negative and never above OnHand: the last safety net of ADR-0001.</summary>
    public const string StockItemsReservedWithinOnHand = "CK_StockItems_Reserved_OnHand";
}
