using System.Reflection;
using System.Text.RegularExpressions;
using OrderFlow.Domain.Shared.Persistence;

namespace OrderFlow.EntityFrameworkCore.Tests.TestSupport;

/// <summary>One row of the table in docs/indexes.md.</summary>
/// <param name="Number">The row number.</param>
/// <param name="Table">The table.</param>
/// <param name="Columns">The key columns, with DESC where it applies.</param>
/// <param name="IsUnique">True for a unique index.</param>
/// <param name="Filter">The filter as SQL, or null.</param>
/// <param name="Included">The INCLUDE columns, empty for none.</param>
/// <param name="Name">The database name, or null when the row says the index does not exist yet.</param>
/// <param name="IsConditional">True when the index is created only if it turns out to be needed.</param>
internal sealed record IndexCatalogRow(int Number, string Table, string Columns, bool IsUnique, string? Filter, string Included, string? Name, bool IsConditional);

/// <summary>Reads docs/indexes.md, so the file itself is what the model is checked against.</summary>
internal static partial class IndexCatalog
{
    private const string FileName = "indexes.md";
    private const string None = "-";

    // The filters as the file words them. An unknown wording fails the test instead of being ignored.
    private static readonly Dictionary<string, string> Filters = new(StringComparer.OrdinalIgnoreCase)
    {
        ["not deleted"] = "[DeletedAt] IS NULL",
        ["`DeletedAt IS NULL`"] = "[DeletedAt] IS NULL",
        ["active and not deleted"] = "[IsActive] = 1 AND [DeletedAt] IS NULL",
        ["not null"] = "[{0}] IS NOT NULL",
        ["not revoked"] = "[RevokedAt] IS NULL",
        ["ProcessedAt is null"] = "[ProcessedAt] IS NULL",
        ["Status = Reserved"] = "[Status] = 1",
        ["Status = Pending"] = "[Status] = 1",
        ["not refunded and not deleted"] = "[Status] IN (1, 2, 3) AND [DeletedAt] IS NULL",
        ["`Status IN (1, 2)` (Placed, Confirmed)"] = "[Status] IN (1, 2)",
    };

    public static IReadOnlyList<IndexCatalogRow> Rows { get; } =
        [.. RepositoryFiles.ReadLines(FileName).Where(line => RowPattern().IsMatch(line)).Select(Parse)];

    private static IndexCatalogRow Parse(string line)
    {
        var cells = line.Trim().Trim('|').Split('|', StringSplitOptions.TrimEntries);
        Assert.Equal(8, cells.Length);
        var (number, table, columns, properties, included, name, status) = (cells[0], cells[1], cells[2], cells[3], cells[4], cells[6], cells[7]);

        return new IndexCatalogRow(
            int.Parse(number, System.Globalization.CultureInfo.InvariantCulture),
            table,
            columns,
            properties.StartsWith("Unique", StringComparison.Ordinal),
            ParseFilter(properties, columns),
            included == None ? string.Empty : included,
            ParseName(name),
            status.StartsWith("Conditional", StringComparison.Ordinal));
    }

    private static string? ParseFilter(string properties, string columns)
    {
        var match = FilterPattern().Match(properties);

        if (!match.Success)
        {
            return null;
        }

        Assert.True(Filters.TryGetValue(match.Groups[1].Value, out var filter), $"Unknown filter in {FileName}: {properties}");

        return filter!.Replace("{0}", columns, StringComparison.Ordinal);
    }

    /// <summary>Turns `IndexNames.Orders.ByCustomerCreated` into the value of that constant.</summary>
    private static string? ParseName(string cell)
    {
        var match = NamePattern().Match(cell);

        if (!match.Success)
        {
            return null;
        }

        var constant = typeof(IndexNames).GetNestedType(match.Groups[1].Value)?.GetField(match.Groups[2].Value, BindingFlags.Public | BindingFlags.Static);
        Assert.True(constant is not null, $"{FileName} names {cell}, which does not exist.");

        return (string)constant!.GetRawConstantValue()!;
    }

    [GeneratedRegex(@"^\|\s*\d+\s*\|")]
    private static partial Regex RowPattern();

    [GeneratedRegex(@"filtered:\s*(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex FilterPattern();

    [GeneratedRegex(@"^`IndexNames\.(\w+)\.(\w+)`$")]
    private static partial Regex NamePattern();
}
