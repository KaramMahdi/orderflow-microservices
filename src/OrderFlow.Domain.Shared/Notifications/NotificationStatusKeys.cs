using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Notifications;

/// <summary>The words for the status of a notification, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class NotificationStatusKeys
{
    /// <summary>The word for <see cref="NotificationStatus.Pending"/>.</summary>
    public static readonly MessageKey Pending = new(Modules.Notifications, nameof(Pending), nameof(NotificationStatus));

    /// <summary>The word for <see cref="NotificationStatus.Sent"/>.</summary>
    public static readonly MessageKey Sent = new(Modules.Notifications, nameof(Sent), nameof(NotificationStatus));

    /// <summary>The word for <see cref="NotificationStatus.Failed"/>.</summary>
    public static readonly MessageKey Failed = new(Modules.Notifications, nameof(Failed), nameof(NotificationStatus));

    /// <summary>Returns the word for a status.</summary>
    /// <param name="status">The status.</param>
    public static MessageKey For(NotificationStatus status) => status switch
    {
        NotificationStatus.Pending => Pending,
        NotificationStatus.Sent => Sent,
        NotificationStatus.Failed => Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, message: null),
    };
}
