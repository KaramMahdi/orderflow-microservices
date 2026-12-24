using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Domain.Tests.Orders;

/// <summary>The order number format of ADR-0024.</summary>
public sealed class OrderNumberFormatTests
{
    [Theory]
    [InlineData(2026, 123, "ORD-2026-000123")]
    [InlineData(2027, 1, "ORD-2027-000001")]
    [InlineData(2026, 999_999, "ORD-2026-999999")]
    public void TheNumberHasTheYearAndSixDigits(int year, int sequence, string expected)
    {
        Assert.Equal(expected, OrderNumberFormat.Format(year, sequence));
    }

    [Fact]
    public void TheLongestNumberFitsTheColumn()
    {
        Assert.True(OrderNumberFormat.Format(9999, int.MaxValue).Length <= OrderConstants.OrderNumberMaxLength);
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(0, 1)]
    public void TheYearAndTheNumberStartAtOne(int year, int sequence)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OrderNumberFormat.Format(year, sequence));
    }
}
