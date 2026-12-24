using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using OrderFlow.Application.Contracts.Notifications;
using OrderFlow.Application.Contracts.Notifications.Dtos;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Notifications;
using OrderFlow.Domain.Notifications.Specifications;
using OrderFlow.Domain.Shared.Notifications;

namespace OrderFlow.Application.Notifications;

/// <summary>The use cases of notifications. Read only, so <see cref="PagedQueryReader"/> does the logging.</summary>
public sealed class NotificationAppService(
    INotificationRepository notificationRepository,
    IRequestContext requestContext,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<PagedRequestDto> pageValidator) : INotificationAppService
{
    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Notifications.ByRecipientCreated"/>.</remarks>
    public Task<PagedResultDto<NotificationListItemDto>> GetMyListAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);

        var query = QueryMine().OrderByDescending(notification => notification.CreationTime).ThenBy(notification => notification.Id);

        return pagedQueryReader.ReadAsync<Notification, NotificationListItemDto>(query, input, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<NotificationDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = QueryMine().Where(notification => notification.Id == id).ProjectToType<NotificationDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, NotificationsMessageKeys.NotificationNotFound, id);
    }

    private IQueryable<Notification> QueryMine() =>
        notificationRepository.GetQueryable().Where(new NotificationsOfRecipientSpecification(requestContext.GetRequiredUserId()).ToExpression());
}
