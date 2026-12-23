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

    [Fact]
    public void AnyOtherExceptionIsNotKnown()
    {
        Assert.Null(_mapper.Map(new InvalidOperationException()));
        Assert.Null(_mapper.Map(new DbUpdateException("other", new InvalidOperationException())));
    }
}
