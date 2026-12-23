using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Notifications;
using OrderFlow.Domain.Shared.Notifications;
using OrderFlow.Domain.Shared.Persistence;
using OrderFlow.EntityFrameworkCore.Constants;
using OrderFlow.EntityFrameworkCore.Extensions;

namespace OrderFlow.EntityFrameworkCore.Notifications;

/// <summary>Maps the <see cref="Notification"/> aggregate. Index properties: docs/indexes.md.</summary>
public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureAggregateRoot(TableNames.Notifications);

        builder.Property(notification => notification.RecipientAddress).HasMaxLength(NotificationConstants.RecipientAddressMaxLength);
        builder.Property(notification => notification.Subject).HasMaxLength(NotificationConstants.SubjectMaxLength);
        builder.Property(notification => notification.Body).HasMaxLength(NotificationConstants.BodyMaxLength);
        builder.Property(notification => notification.LastError).HasMaxLength(NotificationConstants.LastErrorMaxLength);

        builder.HasIndex(notification => new { notification.RecipientId, notification.CreationTime })
            .IsDescending(false, true)
            .IncludeProperties(notification => new { notification.Status, notification.DeletedAt })
            .HasDatabaseName(IndexNames.Notifications.ByRecipientCreated);

        builder.HasIndex(notification => notification.NextAttemptAt)
            .HasFilter(IndexFilters.OneOf(nameof(Notification.Status), NotificationStatus.Pending))
            .HasDatabaseName(IndexNames.Notifications.PendingByNextAttempt);
    }
}
