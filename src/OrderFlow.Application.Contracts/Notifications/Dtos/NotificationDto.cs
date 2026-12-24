using OrderFlow.Domain.Shared.Notifications;

namespace OrderFlow.Application.Contracts.Notifications.Dtos;

/// <summary>A notification with its text.</summary>
public sealed class NotificationDto
{
    /// <summary>The id.</summary>
    public Guid Id { get; init; }

    /// <summary>How it is sent.</summary>
    public NotificationChannel Channel { get; init; }

    /// <summary>The subject, for channels that have one.</summary>
    public string? Subject { get; init; }

    /// <summary>The status.</summary>
    public NotificationStatus Status { get; init; }

    /// <summary>The text.</summary>
    public required string Body { get; init; }
}
