using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Payments;
using OrderFlow.Domain.Shared.Payments;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Payments;

/// <summary>Maps the <see cref="Payment"/> aggregate: Payments and PaymentAttempts. Index properties: docs/indexes.md.</summary>
public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>, IEntityTypeConfiguration<PaymentAttempt>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Payments);
        builder.HasRowVersion();

        builder.Property(payment => payment.AmountValue).HasColumnName(nameof(Payment.Amount)).IsMoneyAmount();
        builder.Property(payment => payment.Currency).IsCurrencyCode();
        builder.Property(payment => payment.ProviderReference).HasMaxLength(PaymentConstants.ProviderReferenceMaxLength);
        builder.Ignore(payment => payment.Amount);

        builder.HasMany(payment => payment.Attempts)
            .WithOne()
            .HasForeignKey(ColumnNames.PaymentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.HasIndex(payment => new { payment.OrderId, payment.Status })
            .IncludeProperties(payment => new { payment.AmountValue, payment.Currency, payment.DeletedAt })
            .HasDatabaseName(IndexNames.Payments.ByOrderStatus);

        builder.HasIndex(payment => payment.ProviderReference)
            .IsUnique()
            .HasFilter(IndexFilters.HasValue(nameof(Payment.ProviderReference)))
            .HasDatabaseName(IndexNames.Payments.UniqueProviderReference);

        builder.HasIndex(payment => payment.ProviderAskedAt)
            .HasFilter(IndexFilters.HasValue(nameof(Payment.ProviderAskedAt)))
            .HasDatabaseName(IndexNames.Payments.ByProviderAskedAt);

        // Two concurrent requests both pass the check of PaymentManager; only one row can be saved.
        builder.HasIndex(payment => payment.OrderId)
            .IsUnique()
            .HasFilter(IndexFilters.OneOfAndNotDeleted(nameof(Payment.Status), PaymentStatus.Pending, PaymentStatus.Completed, PaymentStatus.Failed))
            .HasDatabaseName(IndexNames.Payments.UniqueOrder);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureEntity(TableNames.PaymentAttempts);

        builder.Property<Guid>(ColumnNames.PaymentId);
        builder.Property(attempt => attempt.ProviderReference).HasMaxLength(PaymentConstants.ProviderReferenceMaxLength);
        builder.Property(attempt => attempt.FailureReason).HasMaxLength(PaymentConstants.FailureReasonMaxLength);

        builder.HasIndex(ColumnNames.PaymentId)
            .HasDatabaseName(IndexNames.PaymentAttempts.ByPayment);
    }
}
