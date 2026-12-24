using System.Globalization;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Domain.Orders;

/// <summary>
/// Writes an order number: <c>ORD-2026-000123</c>, the prefix, the year and the number of the order in that
/// year (ADR-0024). The text sorts in creation order while the number fits in its six digits.
/// </summary>
public static class OrderNumberFormat
{
    private static readonly string YearFormat = $"D{OrderConstants.OrderNumberYearDigits}";
    private static readonly string SequenceFormat = $"D{OrderConstants.OrderNumberSequenceDigits}";

    /// <summary>Returns the order number.</summary>
    /// <param name="year">The year, server local time (ADR-0004).</param>
    /// <param name="sequence">The number of the order in the year, starting at 1.</param>
    public static string Format(int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(year);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);

        return string.Join(
            OrderConstants.OrderNumberSeparator,
            OrderConstants.OrderNumberPrefix,
            year.ToString(YearFormat, CultureInfo.InvariantCulture),
            sequence.ToString(SequenceFormat, CultureInfo.InvariantCulture));
    }
}
