using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Notifications. Never the text of a notification or the address it goes to.</summary>
internal static partial class NotificationsLog
{
    [LoggerMessage(EventId = LogEventRanges.Notifications + 1, Level = LogLevel.Information, Message = "Reading notification {NotificationId}")]
    public static partial void ReadingNotification(this ILogger logger, Guid notificationId);

    [LoggerMessage(EventId = LogEventRanges.Notifications + 2, Level = LogLevel.Information, Message = "Notification {NotificationId} read")]
    public static partial void NotificationRead(this ILogger logger, Guid notificationId);

    [LoggerMessage(EventId = LogEventRanges.Notifications + 3, Level = LogLevel.Information, Message = "Listing the notifications of the signed-in user")]
    public static partial void ListingNotifications(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Notifications + 4, Level = LogLevel.Information, Message = "{ItemCount} of {TotalCount} notifications listed")]
    public static partial void NotificationsListed(this ILogger logger, int itemCount, int totalCount);
}
