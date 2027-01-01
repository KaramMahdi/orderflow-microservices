using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Notifications;

/// <summary>The names of the fields of the Notifications module, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class NotificationsFieldKeys
{
    /// <summary>The id of the recipient.</summary>
    public static readonly MessageKey RecipientId = new(Modules.Notifications, nameof(RecipientId), MessageLists.Fields);

    /// <summary>The address that a notification goes to.</summary>
    public static readonly MessageKey RecipientAddress = new(Modules.Notifications, nameof(RecipientAddress), MessageLists.Fields);

    /// <summary>The subject of a notification.</summary>
    public static readonly MessageKey Subject = new(Modules.Notifications, nameof(Subject), MessageLists.Fields);

    /// <summary>The text of a notification.</summary>
    public static readonly MessageKey Body = new(Modules.Notifications, nameof(Body), MessageLists.Fields);
}
