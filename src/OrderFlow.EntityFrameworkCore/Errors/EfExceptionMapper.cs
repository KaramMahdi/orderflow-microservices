using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Constants;

namespace OrderFlow.EntityFrameworkCore.Errors;

/// <summary>
/// Turns the expected database conflicts into <see cref="ErrorCode.Conflict"/> with
/// <see cref="CommonMessageKeys.Conflict"/>: a concurrent change (rowversion), a duplicate value in a
/// unique index, and the stock CHECK constraint (ADR-0001). Any other database error is not known here.
/// </summary>
public sealed class EfExceptionMapper : IExceptionMapper
{
    /// <inheritdoc />
    public ErrorException? Map(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return IsConflict(exception) ? new ErrorException(ErrorCode.Conflict, CommonMessageKeys.Conflict) : null;
    }

    // SaveChanges wraps the SqlException in a DbUpdateException; ExecuteUpdate throws it as it is.
    private static bool IsConflict(Exception exception) => exception switch
    {
        DbUpdateConcurrencyException => true,
        DbUpdateException { InnerException: SqlException sqlException } => IsConflict(sqlException),
        SqlException sqlException => IsConflict(sqlException),
        _ => false,
    };

    private static bool IsConflict(SqlException exception) =>
        exception.Errors.Cast<SqlError>().Any(error => IsConflict(error.Number, error.Message));

    /// <summary>Returns true when a SQL Server error is one of the known conflicts.</summary>
    /// <param name="number">The error number.</param>
    /// <param name="message">The error text; it names the violated constraint.</param>
    internal static bool IsConflict(int number, string message) => number switch
    {
        SqlServerErrorNumbers.UniqueIndexViolation or SqlServerErrorNumbers.UniqueConstraintViolation => true,
        SqlServerErrorNumbers.ConstraintConflict => message.Contains(CheckConstraintNames.StockItemsReservedWithinOnHand, StringComparison.Ordinal),
        _ => false,
    };
}
