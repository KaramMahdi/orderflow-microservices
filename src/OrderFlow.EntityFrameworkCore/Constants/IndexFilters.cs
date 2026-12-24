using System.Globalization;
using Domain.Shared.Layer.Constants;

namespace OrderFlow.EntityFrameworkCore.Constants;

/// <summary>Builds the WHERE clause of the filtered indexes from column names and enum values.</summary>
internal static class IndexFilters
{
    /// <summary>The row is not soft deleted.</summary>
    public const string NotDeleted = $"[{AuditColumns.DeletedAt}] IS NULL";

    /// <summary>The bit column is true and the row is not soft deleted.</summary>
    /// <param name="column">The column.</param>
    public static string TrueAndNotDeleted(string column) => $"[{column}] = 1 AND {NotDeleted}";

    /// <summary>The column has a value.</summary>
    /// <param name="column">The column.</param>
    public static string HasValue(string column) => $"[{column}] IS NOT NULL";

    /// <summary>The column has one of the values, compared by their stored numbers.</summary>
    /// <typeparam name="TEnum">The enum of the column.</typeparam>
    /// <param name="column">The column.</param>
    /// <param name="values">The values.</param>
    public static string OneOf<TEnum>(string column, params TEnum[] values)
        where TEnum : struct, Enum
    {
        var numbers = values.Select(value => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));

        return values.Length == 1
            ? $"[{column}] = {numbers.Single()}"
            : $"[{column}] IN ({string.Join(", ", numbers)})";
    }

    /// <summary>The column has one of the values and the row is not soft deleted.</summary>
    /// <typeparam name="TEnum">The enum of the column.</typeparam>
    /// <param name="column">The column.</param>
    /// <param name="values">The values.</param>
    public static string OneOfAndNotDeleted<TEnum>(string column, params TEnum[] values)
        where TEnum : struct, Enum => $"{OneOf(column, values)} AND {NotDeleted}";
}
