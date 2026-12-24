using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Notifications.Dtos;

namespace OrderFlow.Application.Contracts.Notifications;

/// <summary>
/// The use cases of notifications. A user reads only their own; another notification answers as if it did not exist.
/// </summary>
public interface INotificationAppService
{
    /// <summary>Returns a page of the notifications of the signed-in user, newest first.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<NotificationListItemDto>> GetMyListAsync(PagedRequestDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns a notification of the signed-in user.</summary>
    /// <param name="id">The notification id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<NotificationDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default);
}
