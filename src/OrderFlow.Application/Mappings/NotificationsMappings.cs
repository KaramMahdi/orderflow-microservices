using Mapster;
using OrderFlow.Application.Contracts.Notifications.Dtos;
using OrderFlow.Domain.Notifications;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Notifications.</summary>
public sealed class NotificationsMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        config.NewConfig<Notification, NotificationListItemDto>();
        config.NewConfig<Notification, NotificationDto>();
    }
}
