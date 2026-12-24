using OrderFlow.Domain.Shared.Notifications;

namespace OrderFlow.Application.Contracts.Notifications.Dtos;

/// <summary>One row of the notifications of a user.</summary>
public sealed class NotificationListItemDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>How it is sent.</summary>
    public NotificationChannel Channel { get; init; }

    /// <summary>The subject, for channels that have one.</summary>
    public string? Subject { get; init; }

    /// <summary>The status.</summary>
    public NotificationStatus Status { get; init; }
}
