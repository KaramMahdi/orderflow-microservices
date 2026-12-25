using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Errors;

namespace OrderFlow.EntityFrameworkCore.Tests.Errors;

public sealed class EfExceptionMapperTests
{
    private readonly EfExceptionMapper _mapper = new();

    [Fact]
    public void AConcurrentChangeIsAConflict()
    {
        var error = _mapper.Map(new DbUpdateConcurrencyException());

        Assert.NotNull(error);
        Assert.Equal(ErrorCode.Conflict, error.Code);
        Assert.Equal(CommonMessageKeys.Conflict, error.Key);
    }

    [Theory]
    [InlineData(SqlServerErrorNumbers.UniqueIndexViolation, "duplicate key row", true)]
    [InlineData(SqlServerErrorNumbers.UniqueConstraintViolation, "duplicate key", true)]
    [InlineData(SqlServerErrorNumbers.ConstraintConflict, $"CHECK constraint \"{CheckConstraintNames.StockItemsReservedWithinOnHand}\"", true)]
    [InlineData(SqlServerErrorNumbers.ConstraintConflict, "FOREIGN KEY constraint \"FK_OrderItems_Orders_OrderId\"", false)]
    [InlineData(1205, "deadlock", false)]
    public void OnlyTheKnownSqlServerErrorsAreConflicts(int number, string message, bool expected)
    {
        Assert.Equal(expected, EfExceptionMapper.IsConflict(number, message));
    }

    /// <summary>A server that is really down is tested on the host (HostTests).</summary>
    [Theory]
    [InlineData(SqlServerErrorNumbers.Timeout, 11, true)]
    [InlineData(10061, 20, true)]
    [InlineData(1205, 13, false)]
    [InlineData(SqlServerErrorNumbers.UniqueIndexViolation, 14, false)]
    public void ALostConnectionOrATimeoutIsUnavailable(int number, byte severity, bool expected)
    {
        Assert.Equal(expected, EfExceptionMapper.IsUnavailable(number, severity));
    }

    [Fact]
    public void AnyOtherExceptionIsNotKnown()
    {
        Assert.Null(_mapper.Map(new InvalidOperationException()));
        Assert.Null(_mapper.Map(new DbUpdateException("other", new InvalidOperationException())));
    }
}
