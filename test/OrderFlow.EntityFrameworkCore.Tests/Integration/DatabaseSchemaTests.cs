using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>
/// The rules for every table, checked on the tables the migrations really create. The model tests cover the
/// mapped entities; this also catches a table that a migration or a package adds outside the model.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class DatabaseSchemaTests(SqlServerFixture sqlServer)
{
    private const string HangfireSchema = "HangFire";

    // Tables that are not ours (ADR-0016). Every other table needs the six columns.
    private static readonly string[] TablesWithoutAuditColumns = [HistoryRepository.DefaultTableName];

    [Fact]
    public async Task EveryTableHasTheSixNullableAuditColumns()
    {
        var tables = (await ReadColumnsAsync())
            .Where(column => column.SchemaName != HangfireSchema && !TablesWithoutAuditColumns.Contains(column.TableName))
            .GroupBy(column => column.TableName)
            .ToList();

        Assert.NotEmpty(tables);
        Assert.All(tables, table => Assert.All(AuditColumnNames.All, name =>
            Assert.True(table.SingleOrDefault(column => column.ColumnName == name)?.IsNullable, $"{table.Key}.{name}")));
    }

    /// <summary>Golden rule 14: no file content in the database.</summary>
    [Fact]
    public async Task NoColumnHoldsUnlimitedBinaryData()
    {
        var columns = await ReadColumnsAsync();

        Assert.DoesNotContain(columns, column => column is { TypeName: "varbinary", MaxLength: -1 } or { TypeName: "image" });
    }

    private async Task<List<ColumnRow>> ReadColumnsAsync()
    {
        await using var context = sqlServer.CreateContext();

        return await context.Database.SqlQuery<ColumnRow>(
            $"""
            SELECT s.name AS SchemaName, t.name AS TableName, c.name AS ColumnName, y.name AS TypeName, c.max_length AS MaxLength, c.is_nullable AS IsNullable
            FROM sys.tables t
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            JOIN sys.columns c ON c.object_id = t.object_id
            JOIN sys.types y ON y.user_type_id = c.user_type_id
            """).ToListAsync(TestContext.Current.CancellationToken);
    }

    private sealed record ColumnRow(string SchemaName, string TableName, string ColumnName, string TypeName, short MaxLength, bool IsNullable);
}
