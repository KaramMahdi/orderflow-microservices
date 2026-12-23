using System.Reflection;
using Domain.Shared.Layer.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Model;

/// <summary>Checks the indexes of the EF Core model against docs/indexes.md, which is read from the repository.</summary>
public sealed class IndexTests
{
    private static readonly IModel Model = CreateDesignTimeModel();

    /// <summary>The rows that name an index. The others are checked by <see cref="ARowWithoutAnIndexNameHasNoTableYet"/>.</summary>
    public static TheoryData<int> NamedRows => [.. IndexCatalog.Rows.Where(row => row.Name is not null).Select(row => row.Number)];

    [Theory]
    [MemberData(nameof(NamedRows))]
    public void TheIndexHasThePropertiesOfTheCatalog(int number)
    {
        var row = Assert.Single(IndexCatalog.Rows, row => row.Number == number);
        var entityType = Assert.Single(Model.GetEntityTypes(), type => type.GetTableName() == row.Table);
        var index = Assert.Single(entityType.GetIndexes(), candidate => candidate.GetDatabaseName() == row.Name);

        var keys = index.Properties.Select((property, position) => property.GetColumnName() + (IsDescending(index, position) ? " DESC" : string.Empty));
        var includedColumns = (index.GetIncludeProperties() ?? []).Select(property => entityType.FindProperty(property)!.GetColumnName());

        Assert.Equal(row.Columns, string.Join(", ", keys));
        Assert.Equal(row.IsUnique, index.IsUnique);
        Assert.Equal(row.Filter, index.GetFilter());
        Assert.Equal(row.Included, string.Join(", ", includedColumns));
        Assert.StartsWith(row.IsUnique ? "UX_" : "IX_", row.Name, StringComparison.Ordinal);
    }

    /// <summary>Stops a row from being skipped: once its table is mapped, the row must name its index.</summary>
    [Fact]
    public void ARowWithoutAnIndexNameHasNoTableYet()
    {
        var tables = Model.GetEntityTypes().Select(type => type.GetTableName());

        Assert.All(
            IndexCatalog.Rows.Where(row => row.Name is null && !row.IsConditional),
            row => Assert.DoesNotContain(row.Table, tables));
    }

    /// <summary>Every read checks DeletedAt, so an index that covers a query needs the column (docs/indexes.md).</summary>
    [Fact]
    public void EveryCoveringIndexIncludesDeletedAt()
    {
        var included = Model.GetEntityTypes().SelectMany(type => type.GetIndexes()).Select(index => index.GetIncludeProperties()).OfType<IReadOnlyList<string>>();

        Assert.All(included, columns => Assert.Contains(AuditColumns.DeletedAt, columns));
    }

    [Fact]
    public void EveryIndexIsNamedInIndexNamesAndListedInTheCatalog()
    {
        var names = typeof(IndexNames).GetNestedTypes()
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Order()
            .ToList();

        Assert.Equal(names, Model.GetEntityTypes().SelectMany(type => type.GetIndexes()).Select(index => index.GetDatabaseName()!).Order());
        Assert.Equal(names, IndexCatalog.Rows.Select(row => row.Name).OfType<string>().Order());
    }

    private static bool IsDescending(IIndex index, int position) =>
        index.IsDescending is { } descending && (descending.Count == 0 || descending[position]);

    private static IModel CreateDesignTimeModel()
    {
        using var context = TestDbContext.Create();

        return context.GetService<IDesignTimeModel>().Model;
    }
}
