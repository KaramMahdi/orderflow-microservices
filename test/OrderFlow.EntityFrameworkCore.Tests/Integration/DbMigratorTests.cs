using Domain.Shared.Layer.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OrderFlow.DbMigrator;
using OrderFlow.DbMigrator.Seeding;
using OrderFlow.EntityFrameworkCore.Localization;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Integration;

/// <summary>The DbMigrator as its container runs it: the exit code, and what it leaves in a new database.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class DbMigratorTests(SqlServerFixture sqlServer)
{
    private const string EditedText = "Edited by hand";

    private readonly string _databaseName = $"Migrator{Guid.NewGuid():N}";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ItCreatesTheDatabaseAndSeedsEveryText()
    {
        Assert.Equal(MigratorRunner.Success, await RunAsync(sqlServer.ConnectionStringFor(_databaseName)));

        await using var context = sqlServer.CreateContextFor(_databaseName);
        Assert.Empty(await context.Database.GetPendingMigrationsAsync(CancellationToken));

        var expected = TranslationSeedFile.ReadAll(TranslationSeedFile.DefaultFolder)
            .SelectMany(file => file.Texts.Select(text => $"{text.Key.Module}.{text.Key.List}.{text.Key.Name}.{file.Language}={text.Value}"));
        var rows = await context.Set<Translation>().ToListAsync(CancellationToken);
        Assert.Equal(expected.Order(), rows.Select(row => $"{row.ModuleName}.{row.ListName}.{row.Name}.{row.Language}={row.Value}").Order());
        Assert.All(rows, row => Assert.True(row is { CreationTime: not null, CreatorId: null }));
    }

    /// <summary>The seed is idempotent: the rows of the first run stay as they are, with no copy and no update.</summary>
    [Fact]
    public async Task ASecondRunChangesNothing()
    {
        Assert.Equal(MigratorRunner.Success, await RunAsync(sqlServer.ConnectionStringFor(_databaseName)));
        var before = await ReadRowsAsync();

        Assert.Equal(MigratorRunner.Success, await RunAsync(sqlServer.ConnectionStringFor(_databaseName)));

        Assert.NotEmpty(before);
        Assert.Equal(before, await ReadRowsAsync());
    }

    /// <summary>A second run restores a missing text, and keeps a text that was edited (ADR-0021).</summary>
    [Fact]
    public async Task ASecondRunAddsOnlyWhatIsMissing()
    {
        Assert.Equal(MigratorRunner.Success, await RunAsync(sqlServer.ConnectionStringFor(_databaseName)));

        await using var context = sqlServer.CreateContextFor(_databaseName);
        var before = await context.Set<Translation>().AsNoTracking().OrderBy(row => row.Id).ToListAsync(CancellationToken);
        var (edited, removed) = (before[0], before[1]);
        await context.Set<Translation>().Where(row => row.Id == edited.Id).ExecuteUpdateAsync(row => row.SetProperty(translation => translation.Value, EditedText), CancellationToken);
        await context.Database.ExecuteSqlAsync($"DELETE FROM Translations WHERE Id = {removed.Id}", CancellationToken);

        Assert.Equal(MigratorRunner.Success, await RunAsync(sqlServer.ConnectionStringFor(_databaseName)));

        var after = await context.Set<Translation>().AsNoTracking().ToListAsync(CancellationToken);
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(before.Select(row => row.Id).Except([removed.Id]).Order(), after.Select(row => row.Id).Intersect(before.Select(row => row.Id)).Order());
        Assert.Equal(EditedText, after.Single(row => row.Id == edited.Id).Value);
        Assert.Single(after, row => (row.ModuleName, row.Name, row.Language, row.Value) == (removed.ModuleName, removed.Name, removed.Language, removed.Value));
    }

    /// <summary>A migration that SQL Server rejects: its table is already there. (EF Core retries a failed login for a minute.)</summary>
    [Fact]
    public async Task AFailedMigrationIsAFailure()
    {
        await using var context = sqlServer.CreateContextFor(_databaseName);
        await context.GetService<IRelationalDatabaseCreator>().CreateAsync(CancellationToken);
        await context.Database.ExecuteSqlAsync($"CREATE TABLE Categories (Id int)", CancellationToken);

        Assert.Equal(MigratorRunner.Failure, await RunAsync(sqlServer.ConnectionStringFor(_databaseName)));
    }

    [Fact]
    public async Task AMissingConnectionStringIsAFailure()
    {
        Assert.Equal(MigratorRunner.Failure, await RunAsync(string.Empty));
    }

    /// <summary>Every row, the soft-deleted ones too, with the columns a second run could change.</summary>
    private async Task<List<string>> ReadRowsAsync()
    {
        await using var context = sqlServer.CreateContextFor(_databaseName);

        return await context.Set<Translation>().IgnoreQueryFilters().OrderBy(row => row.Id)
            .Select(row => $"{row.Id} {row.ModuleName}.{row.ListName}.{row.Name}.{row.Language}={row.Value} {row.CreationTime:O} {row.LastModificationTime:O} {row.DeletedAt:O}")
            .ToListAsync(CancellationToken);
    }

    private static Task<int> RunAsync(string connectionString) =>
        MigratorRunner.RunAsync([$"--ConnectionStrings:{ConnectionStringNames.Default}={connectionString}"]);
}
