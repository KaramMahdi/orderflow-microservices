using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Notifications;
using OrderFlow.Application.Contracts.Notifications.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Notifications;
using OrderFlow.Domain.Shared.Notifications;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>
/// The page sizes of ADR-0006 with the settings file of the host, on more rows than the largest page. Notifications,
/// because the list of a new user has only the rows of this test.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class PagingTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 1000;
    private const int Rows = MaxPageSize + 5;

    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task ThePageSizeIsTenByDefaultAndNeverAboveAThousand()
    {
        await _host.InsertAsync([.. Enumerable.Range(1, Rows).Select(_ => NotificationToMe())]);

        Assert.Equal(DefaultPageSize, (await ReadAsync(new PagedRequestDto())).Count);
        Assert.Equal(MaxPageSize, (await ReadAsync(new PagedRequestDto { PageSize = MaxPageSize })).Count);
        Assert.Equal(MaxPageSize, (await ReadAsync(new PagedRequestDto { PageSize = MaxPageSize + 1 })).Count);

        // The second page starts after the capped size, so a capped request misses and repeats no row.
        var first = await ReadAsync(new PagedRequestDto { PageSize = int.MaxValue });
        var second = await ReadAsync(new PagedRequestDto { PageSize = int.MaxValue, PageNumber = 2 });
        Assert.Equal((MaxPageSize, Rows - MaxPageSize), (first.Count, second.Count));
        Assert.Equal(Rows, first.Concat(second).Select(notification => notification.Id).Distinct().Count());
    }

    private async Task<IReadOnlyList<NotificationListItemDto>> ReadAsync(PagedRequestDto input)
    {
        var page = await _host.CallAsync((INotificationAppService service) => service.GetMyListAsync(input, TestContext.Current.CancellationToken));
        Assert.Equal(Rows, page.TotalCount);

        return page.Items;
    }

    private Notification NotificationToMe() =>
        Notification.Create(_host.UserId!.Value, NotificationChannel.Email, "a@example.com", "Subject", "Body", TimeProvider.System);
}
