using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Exports;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Catalog;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>The export helper on SQL Server.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class KeysetBatchReaderTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7(), ("Export:BatchSize", "2"));

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData(0, new int[0])]
    [InlineData(1, new[] { 1 })]
    [InlineData(4, new[] { 2, 2 })]
    [InlineData(5, new[] { 2, 2, 1 })]
    public async Task EveryRowIsReadOnceInTheOrderOfTheKey(int rows, int[] expectedBatches)
    {
        var prefix = Shop.Unique();
        var names = Enumerable.Range(1, rows).Select(number => $"{prefix}-{number}").ToList();
        await _host.InsertAsync([.. names.AsEnumerable().Reverse().Select(name => Category.Create(name))]);

        var batches = await ReadAsync(prefix);

        Assert.Equal(expectedBatches, batches.Select(batch => batch.Count));
        Assert.Equal(names, batches.SelectMany(batch => batch).Select(category => category.Name));
    }

    /// <summary>The reason for a keyset instead of an offset: a new row before the key moves no other row.</summary>
    [Fact]
    public async Task ARowInsertedDuringTheExportRepeatsNothing()
    {
        var prefix = Shop.Unique();
        await _host.InsertAsync([.. Enumerable.Range(1, 4).Select(number => Category.Create($"{prefix}-{number}"))]);

        var batches = await ReadAsync(prefix, afterFirstBatch: () => _host.InsertAsync(Category.Create($"{prefix}-0")));

        Assert.Equal([$"{prefix}-1", $"{prefix}-2", $"{prefix}-3", $"{prefix}-4"], batches.SelectMany(batch => batch).Select(category => category.Name));
    }

    private Task<List<IReadOnlyList<CategoryDto>>> ReadAsync(string prefix, Func<Task>? afterFirstBatch = null) =>
        _host.CallAsync(async (KeysetExport export) =>
        {
            var batches = new List<IReadOnlyList<CategoryDto>>();

            await foreach (var batch in export.ReadAsync(prefix).WithCancellation(TestContext.Current.CancellationToken))
            {
                batches.Add(batch);

                if (batches.Count == 1 && afterFirstBatch is not null)
                {
                    await afterFirstBatch();
                }
            }

            return batches;
        });
}

/// <summary>An export as a service would write it.</summary>
internal sealed class KeysetExport(KeysetBatchReader reader, ICategoryRepository categories)
{
    public IAsyncEnumerable<IReadOnlyList<CategoryDto>> ReadAsync(string prefix) =>
        reader.ReadAsync<Category, CategoryDto>(categories.GetQueryable().Where(category => category.Name.StartsWith(prefix)), category => category.Name, category => category.Name);
}
