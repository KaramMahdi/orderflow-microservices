using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Notifications;
using OrderFlow.Application.Contracts.Notifications.Dtos;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Notifications;
using OrderFlow.Domain.Notifications.Specifications;
using OrderFlow.Domain.Shared.Notifications;

namespace OrderFlow.Application.Notifications;

/// <summary>The use cases of notifications.</summary>
public sealed class NotificationAppService(
    INotificationRepository notificationRepository,
    IRequestContext requestContext,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<NotificationAppService> logger) : INotificationAppService
{
    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Notifications.ByRecipientCreated"/>.</remarks>
    public async Task<PagedResultDto<NotificationListItemDto>> GetMyListAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);
        logger.ListingNotifications();

        var query = QueryMine().OrderByDescending(notification => notification.CreationTime).ThenBy(notification => notification.Id);
        var page = await pagedQueryReader.ReadAsync<Notification, NotificationListItemDto>(query, input, cancellationToken).ConfigureAwait(false);
        logger.NotificationsListed(page.Items.Count, page.TotalCount);

        return page;
    }

    /// <inheritdoc />
    public async Task<NotificationDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.ReadingNotification(id);

        var query = QueryMine().Where(notification => notification.Id == id).ProjectToType<NotificationDto>(mapper.Config);
        var notification = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, NotificationsMessageKeys.NotificationNotFound, id);
        logger.NotificationRead(id);

        return notification;
    }

    private IQueryable<Notification> QueryMine() =>
        notificationRepository.GetQueryable().Where(new NotificationsOfRecipientSpecification(requestContext.GetRequiredUserId()).ToExpression());
}
