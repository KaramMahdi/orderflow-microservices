using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Constants;

namespace OrderFlow.EntityFrameworkCore.Errors;

/// <summary>
/// Turns the expected database conflicts into <see cref="ErrorCode.Conflict"/> with
/// <see cref="CommonMessageKeys.Conflict"/>: a concurrent change (rowversion), a duplicate value in a
/// unique index, and the stock CHECK constraint (ADR-0001). A database that does not answer is
/// <see cref="ErrorCode.ServiceUnavailable"/>. Any other database error is not known here.
/// </summary>
public sealed class EfExceptionMapper : IExceptionMapper
{
    /// <inheritdoc />
    public ErrorException? Map(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (IsConflict(exception))
        {
            return new ErrorException(ErrorCode.Conflict, CommonMessageKeys.Conflict);
        }

        return IsUnavailable(exception) ? new ErrorException(ErrorCode.ServiceUnavailable, CommonMessageKeys.ServiceUnavailable) : null;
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

    // EF Core wraps the errors it calls transient in an InvalidOperationException, around the DbUpdateException of a save.
    private static bool IsUnavailable(Exception? exception) => exception switch
    {
        null => false,
        SqlException sqlException => IsUnavailable(sqlException.Number, sqlException.Class),
        _ => IsUnavailable(exception.InnerException),
    };

    /// <summary>Returns true when the server cannot be reached, closed the connection, or did not answer in time.</summary>
    /// <param name="number">The error number.</param>
    /// <param name="severity">The severity; from <see cref="SqlServerErrorNumbers.FatalSeverity"/> on, the connection is lost.</param>
    internal static bool IsUnavailable(int number, byte severity) =>
        number == SqlServerErrorNumbers.Timeout || severity >= SqlServerErrorNumbers.FatalSeverity;
}
