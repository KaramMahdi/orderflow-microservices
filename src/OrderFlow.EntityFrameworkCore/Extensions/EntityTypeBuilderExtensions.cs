using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Catalog;
using OrderFlow.EntityFrameworkCore.Constants;

namespace OrderFlow.EntityFrameworkCore.Extensions;

/// <summary>The mapping shared by the entity configurations.</summary>
internal static class EntityTypeBuilderExtensions
{
    /// <summary>Maps the table and the key. The domain creates the id (ADR-0010), never the database.</summary>
    /// <param name="builder">The entity builder.</param>
    /// <param name="tableName">The table, one of <see cref="TableNames"/>.</param>
    public static void ConfigureEntity<TEntity>(this EntityTypeBuilder<TEntity> builder, string tableName)
        where TEntity : Entity
    {
        builder.ToTable(tableName);
        builder.HasKey(entity => entity.Id);

        // Without this, EF Core reads a new child that already has an id as an existing row and updates it.
        builder.Property(entity => entity.Id).ValueGeneratedNever();
    }

    /// <summary>Maps an aggregate root: <see cref="ConfigureEntity"/>, without its domain events.</summary>
    /// <param name="builder">The entity builder.</param>
    /// <param name="tableName">The table, one of <see cref="TableNames"/>.</param>
    public static void ConfigureAggregateRoot<TRoot>(this EntityTypeBuilder<TRoot> builder, string tableName)
        where TRoot : AggregateRoot
    {
        builder.ConfigureEntity(tableName);
        builder.Ignore(root => root.DomainEvents);
    }

    /// <summary>Adds a rowversion shadow column, so two concurrent changes of one row cannot both be saved.</summary>
    /// <param name="builder">The entity builder.</param>
    public static void HasRowVersion<TRoot>(this EntityTypeBuilder<TRoot> builder)
        where TRoot : AggregateRoot =>
        builder.Property<byte[]>(ColumnNames.RowVersion).IsRequired().IsRowVersion();

    /// <summary>Maps an amount column: decimal(18,2) (ADR-0003).</summary>
    /// <param name="builder">The property builder.</param>
    public static PropertyBuilder<TAmount> IsMoneyAmount<TAmount>(this PropertyBuilder<TAmount> builder) =>
        builder.HasPrecision(Money.Precision, Money.MaxDecimalPlaces);

    /// <summary>Maps a currency column: three ASCII letters (ADR-0003).</summary>
    /// <param name="builder">The property builder.</param>
    public static PropertyBuilder<TCode> IsCurrencyCode<TCode>(this PropertyBuilder<TCode> builder) =>
        builder.HasMaxLength(Money.CurrencyCodeLength).IsFixedLength().IsUnicode(false);

    /// <summary>Maps an exchange rate: decimal(18,8) (ADR-0044).</summary>
    /// <param name="builder">The property builder.</param>
    public static PropertyBuilder<TRate> IsExchangeRate<TRate>(this PropertyBuilder<TRate> builder) =>
        builder.HasPrecision(ExchangeRate.Precision, ExchangeRate.DecimalPlaces);

    /// <summary>Maps the columns of an address.</summary>
    /// <param name="builder">The complex property builder.</param>
    public static void ConfigureAddress(this ComplexPropertyBuilder<Address> builder)
    {
        builder.IsRequired();
        builder.Property(address => address.Street).HasMaxLength(Address.StreetMaxLength);
        builder.Property(address => address.City).HasMaxLength(Address.CityMaxLength);
        builder.Property(address => address.PostalCode).HasMaxLength(Address.PostalCodeMaxLength);
        builder.Property(address => address.CountryCode).HasMaxLength(Address.CountryCodeLength).IsFixedLength().IsUnicode(false);
    }
}
