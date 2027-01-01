using System.Reflection;
using Domain.Shared.Layer.DomainModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Payments;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.EntityFrameworkCore.Tests.Model;

/// <summary>Rules every table must follow, checked on the EF Core model.</summary>
public sealed class ModelTests
{
    // Tables owned by a framework (ADR-0016). Empty until Identity adds its link tables.
    private static readonly string[] TablesWithoutAuditColumns = [];

    private static readonly IModel Model = TestDbContext.Create().Model;

    [Fact]
    public void EveryEntityIsMapped()
    {
        // Translation is not a domain concept: it lives in EntityFrameworkCore (ADR-0021).
        var entities = typeof(Order).Assembly.GetTypes()
            .Concat(typeof(OrderFlowDbContext).Assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(Entity).IsAssignableFrom(type));

        Assert.Equal(entities.Select(type => type.Name).Order(), Model.GetEntityTypes().Select(type => type.ClrType.Name).Order());
    }

    [Fact]
    public void EveryTableHasTheSixNullableAuditColumns()
    {
        var tables = Model.GetEntityTypes().Where(type => !TablesWithoutAuditColumns.Contains(type.GetTableName()));

        Assert.All(tables, table => Assert.All(AuditColumnNames.All, column => Assert.True(table.FindProperty(column)?.IsNullable, $"{table.GetTableName()}.{column}")));
    }

    [Fact]
    public void EveryTableHidesSoftDeletedRows()
    {
        Assert.All(Model.GetEntityTypes(), type => Assert.NotNull(type.FindDeclaredQueryFilter(QueryFilterNames.SoftDelete)));
    }

    [Fact]
    public void EveryKeyIsAGuidTheDatabaseNeverGenerates()
    {
        Assert.All(Model.GetEntityTypes(), type =>
        {
            var key = Assert.Single(type.FindPrimaryKey()!.Properties);
            Assert.Equal(typeof(Guid), key.ClrType);
            Assert.Equal(ValueGenerated.Never, key.ValueGenerated);
        });
    }

    [Fact]
    public void NoForeignKeyDeletesRowsInTheDatabase()
    {
        Assert.All(Model.GetEntityTypes().SelectMany(type => type.GetForeignKeys()), key => Assert.Equal(DeleteBehavior.ClientCascade, key.DeleteBehavior));
    }

    [Fact]
    public void EveryDecimalIsDecimal18And2AndNoTextIsUnlimited()
    {
        var properties = Model.GetEntityTypes().SelectMany(type => type.GetFlattenedProperties()).ToList();

        var decimals = properties.Where(property => (Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) == typeof(decimal)).ToLookup(IsExchangeRate);
        Assert.All(decimals[false], property => Assert.Equal("decimal(18,2)", property.GetColumnType()));
        Assert.Equal(2, decimals[true].Count());
        Assert.All(decimals[true], property => Assert.Equal("decimal(18,8)", property.GetColumnType()));
        Assert.DoesNotContain(properties, property => property.GetColumnType().EndsWith("(max)", StringComparison.Ordinal));
    }

    /// <summary>
    /// Golden rule 14: no file content in the database. The only binary columns are the two rowversions: 8 bytes that SQL
    /// Server writes itself, and shadow properties that no entity has.
    /// </summary>
    [Fact]
    public void NoEntityHasBinaryData()
    {
        var binaries = Model.GetEntityTypes().SelectMany(type => type.GetFlattenedProperties())
            .Where(property => property.ClrType == typeof(byte[]) || property.GetColumnType().Contains("binary", StringComparison.OrdinalIgnoreCase));

        Assert.All(binaries, property => Assert.Equal(("rowversion", true), (property.GetColumnType(), property.IsShadowProperty())));
    }

    /// <summary>Also what is not mapped, and what is no array: a stream or a memory of bytes in an entity would hold a content too.</summary>
    [Fact]
    public void NoEntityHasAMemberForAFileContent()
    {
        Type[] contents = [typeof(byte[]), typeof(Memory<byte>), typeof(ReadOnlyMemory<byte>), typeof(IEnumerable<byte>)];
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        var fields = Model.GetEntityTypes().SelectMany(type => type.ClrType.GetFields(all)).ToList();

        Assert.NotEmpty(fields);
        Assert.DoesNotContain(fields, field => contents.Any(content => content.IsAssignableFrom(field.FieldType)) || typeof(Stream).IsAssignableFrom(field.FieldType));
    }

    [Fact]
    public void OnlyOrderAndPaymentHaveARowVersion()
    {
        var types = Model.GetEntityTypes().Where(type => type.GetProperties().Any(property => property.IsConcurrencyToken));

        Assert.Equal([typeof(Order), typeof(Payment)], types.Select(type => type.ClrType).OrderBy(type => type.Name));
    }

    private static bool IsExchangeRate(IProperty property) =>
        property.Name is nameof(ExchangeRate.Rate) or nameof(OrderItem.ExchangeRate);

    [Fact]
    public void StockItemsHasTheCheckConstraintOfAdr0001()
    {
        using var context = TestDbContext.Create();
        var designModel = context.GetService<IDesignTimeModel>().Model;

        var constraint = Assert.Single(designModel.FindEntityType(typeof(StockItem))!.GetCheckConstraints());

        Assert.Equal(CheckConstraintNames.StockItemsReservedWithinOnHand, constraint.Name);
        Assert.Equal("[Reserved] >= 0 AND [Reserved] <= [OnHand]", constraint.Sql);
    }

    [Fact]
    public void TheMigrationsMatchTheModel()
    {
        using var context = TestDbContext.Create();

        Assert.False(context.Database.HasPendingModelChanges(), "The model changed: add a migration.");
    }
}
