using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Contracts.Notifications;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Notifications;
using OrderFlow.Domain.Shared.Files;
using OrderFlow.Domain.Shared.Notifications;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>The read services of Notifications and Files on SQL Server.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class NotificationAndFileServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task AUserSeesOnlyTheirOwnNotifications()
    {
        var (mine, ofAnother) = (NotificationTo(_host.UserId!.Value), NotificationTo(Guid.CreateVersion7()));
        await _host.InsertAsync(mine, ofAnother);

        var list = await _host.CallAsync((INotificationAppService service) => service.GetMyListAsync(new PagedRequestDto(), CancellationToken));
        var read = await _host.CallAsync((INotificationAppService service) => service.GetMineAsync(mine.Id, CancellationToken));

        Assert.Equal((mine.Id, NotificationStatus.Pending), (Assert.Single(list.Items).Id, list.Items[0].Status));
        Assert.Equal(("Subject", "Body", NotificationChannel.Email), (read.Subject, read.Body, read.Channel));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, NotificationsMessageKeys.NotificationNotFound, () => _host.CallAsync((INotificationAppService service) => service.GetMineAsync(ofAnother.Id, CancellationToken)));
    }

    [Fact]
    public async Task TheFilesOfARecordAreListed()
    {
        var ownerId = Guid.CreateVersion7();
        var (file, ofAnother) = (FileOf(ownerId), FileOf(Guid.CreateVersion7()));
        await _host.InsertAsync(file, ofAnother);

        var list = await _host.CallAsync((IFileAppService service) => service.GetListAsync(
            new GetFilesDto { ModuleName = " Catalog ", EntityName = "Product", EntityId = ownerId }, CancellationToken));
        var read = await _host.CallAsync((IFileAppService service) => service.GetAsync(file.Id, CancellationToken));

        Assert.Equivalent(read, Assert.Single(list.Items), strict: true);
        Assert.Equal((file.Id, "photo.png", "image/png", FileStatus.Pending, ownerId), (read.Id, read.OriginalName, read.ContentType, read.Status, read.EntityId));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, () => _host.CallAsync((IFileAppService service) => service.GetAsync(Guid.CreateVersion7(), CancellationToken)));
    }

    private static Notification NotificationTo(Guid userId) =>
        Notification.Create(userId, NotificationChannel.Email, "a@example.com", "Subject", "Body", TimeProvider.System);

    private static FileRecord FileOf(Guid entityId) =>
        FileRecord.CreatePending("photo.png", "image/png", ".png", "Catalog", "Product", entityId, TimeProvider.System);
}
