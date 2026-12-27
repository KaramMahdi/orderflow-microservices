using System.Data;
using System.Diagnostics;
using System.Globalization;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.DomainModel;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>
/// The test of ADR-0010: one million rows with Guid.CreateVersion7() as the clustered primary key, next to a random Guid.
/// It reports the insert time and the fragmentation and judges neither: what they mean is a decision of Karam. SQL Server
/// compares the last six bytes of a uniqueidentifier first, and a version 7 has its time in the first six.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class GuidKeyTests(SqlServerFixture sqlServer, ITestOutputHelper output)
{
    private const int RowCount = 1_000_000;

    // One batch is one transaction. The ids of a batch are spread over the table as those of single inserts are.
    private const int BatchSize = 1_000;

    private const int CommandTimeoutSeconds = 300;
    private const string TableName = "GuidKeys";
    private const string PayloadColumn = "Payload";

    // About the size of a row of an order: the key, the six audit columns and a text of 100 letters.
    private static readonly string Payload = new('x', 100);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>
    /// Runs only when it is asked for: it takes two minutes, loads the disk while the other tests run, and has no result that
    /// could be wrong. The command is in docs/golden-rule-tests.md.
    /// </summary>
    [Fact(Explicit = true)]
    public async Task OneMillionRowsAreInsertedAndMeasured()
    {
        await MeasureAsync("Guid.CreateVersion7()", Guid.CreateVersion7);
        await MeasureAsync("Guid.NewGuid() (random)", Guid.NewGuid);
    }

    private async Task MeasureAsync(string name, Func<Guid> createId)
    {
        await using var context = sqlServer.CreateContextFor($"Guids{Guid.NewGuid():N}");
        await CreateTableAsync(context);

        var time = await InsertAsync(context.Database.GetConnectionString()!, createId);

        var index = await context.Database.SqlQuery<IndexState>(
            $"""
            SELECT record_count AS [RowCount], page_count AS PageCount, avg_fragmentation_in_percent AS Fragmentation, avg_page_space_used_in_percent AS PageFullness
            FROM sys.dm_db_index_physical_stats(DB_ID(), OBJECT_ID({TableName}), 1, NULL, 'DETAILED')
            WHERE index_level = 0
            """).SingleAsync(CancellationToken);

        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{name}: {index.RowCount:N0} rows, insert {time.TotalSeconds:F1} s, fragmentation {index.Fragmentation:F2} %, {index.PageCount:N0} pages, {index.PageFullness:F1} % full"));

        await context.Database.EnsureDeletedAsync(CancellationToken);

        // Only that the measurement is one of a million rows. The numbers themselves have no limit here.
        Assert.Equal(RowCount, index.RowCount);
    }

    /// <summary>A database of its own with room for every row, so no run waits for a file that grows.</summary>
    private static async Task CreateTableAsync(OrderFlowDbContext context)
    {
        context.Database.SetCommandTimeout(CommandTimeoutSeconds);
        await context.Database.GetService<IRelationalDatabaseCreator>().CreateAsync(CancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            """
            ALTER DATABASE CURRENT SET RECOVERY SIMPLE;
            DECLARE @grow nvarchar(max) = (
                SELECT STRING_AGG(CONCAT('ALTER DATABASE CURRENT MODIFY FILE (NAME = ', QUOTENAME(name), ', SIZE = 512MB);'), ' ')
                FROM sys.database_files);
            EXEC (@grow);
            """,
            CancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"""
            CREATE TABLE [{TableName}] (
                [{nameof(Entity.Id)}] uniqueidentifier NOT NULL CONSTRAINT [PK_{TableName}] PRIMARY KEY CLUSTERED,
                [{AuditColumns.CreatorId}] uniqueidentifier NULL,
                [{AuditColumns.CreationTime}] datetime2 NULL,
                [{AuditColumns.LastModifierId}] uniqueidentifier NULL,
                [{AuditColumns.LastModificationTime}] datetime2 NULL,
                [{AuditColumns.DeletedBy}] uniqueidentifier NULL,
                [{AuditColumns.DeletedAt}] datetime2 NULL,
                [{PayloadColumn}] nvarchar(200) NOT NULL);
            """,
            CancellationToken);
    }

    private static async Task<TimeSpan> InsertAsync(string connectionString, Func<Guid> createId)
    {
        var creator = Guid.CreateVersion7();
        var now = TimeProvider.System.GetLocalNow().DateTime;
        using var rows = new DataTable();
        rows.Columns.Add(nameof(Entity.Id), typeof(Guid));
        rows.Columns.Add(AuditColumns.CreatorId, typeof(Guid));
        rows.Columns.Add(AuditColumns.CreationTime, typeof(DateTime));
        rows.Columns.Add(PayloadColumn, typeof(string));

        using var copy = new SqlBulkCopy(connectionString, SqlBulkCopyOptions.UseInternalTransaction) { DestinationTableName = TableName };
        foreach (DataColumn column in rows.Columns)
        {
            copy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        }

        var watch = Stopwatch.StartNew();
        for (var inserted = 0; inserted < RowCount; inserted += BatchSize)
        {
            rows.Clear();
            for (var row = 0; row < BatchSize; row++)
            {
                rows.Rows.Add(createId(), creator, now, Payload);
            }

            await copy.WriteToServerAsync(rows, CancellationToken);
        }

        return watch.Elapsed;
    }

    private sealed record IndexState(long RowCount, long PageCount, double Fragmentation, double PageFullness);
}
