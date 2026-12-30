using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Catalog;

/// <summary>Maps <see cref="ExchangeRate"/>. Index properties: docs/indexes.md.</summary>
public sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.ExchangeRates);

        builder.Property(rate => rate.BaseCurrency).IsCurrencyCode();
        builder.Property(rate => rate.Currency).IsCurrencyCode();
        builder.Property(rate => rate.Rate).IsExchangeRate();

        builder.HasIndex(rate => new { rate.BaseCurrency, rate.Currency })
            .IsUnique()
            .HasFilter(IndexFilters.NotDeleted)
            .IncludeProperties(rate => new { rate.Rate, rate.RetrievedAt, rate.DeletedAt })
            .HasDatabaseName(IndexNames.ExchangeRates.UniqueBaseCurrency);
    }
}
