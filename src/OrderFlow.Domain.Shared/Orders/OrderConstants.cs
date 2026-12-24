namespace OrderFlow.Domain.Shared.Orders;

/// <summary>Limits and formats of the Orders model.</summary>
public static class OrderConstants
{
    /// <summary>The maximum length of an order number.</summary>
    public const int OrderNumberMaxLength = 32;

    /// <summary>The first part of an order number (ADR-0024).</summary>
    public const string OrderNumberPrefix = "ORD";

    /// <summary>The separator between the parts of an order number (ADR-0024).</summary>
    public const char OrderNumberSeparator = '-';

    /// <summary>The digits of the year in an order number (ADR-0024).</summary>
    public const int OrderNumberYearDigits = 4;

    /// <summary>The digits of the yearly number in an order number, padded with zeros (ADR-0024).</summary>
    public const int OrderNumberSequenceDigits = 6;
}
