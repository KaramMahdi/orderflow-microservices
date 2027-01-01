using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Contracts.Identity;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Shared.Identity;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>The rules of the user service. The calls to Keycloak itself are tested in Identity.Infrastructure.Tests.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class UserServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private readonly ApplicationHost _admin = new(sqlServer, Guid.CreateVersion7(), ("Paging:DefaultPageSize", "2"), ("Paging:MaxPageSize", "3"));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _admin.DisposeAsync();

    [Theory]
    [InlineData(1, null, 0, 2)]
    [InlineData(2, 2, 2, 2)]
    [InlineData(1, 1000, 0, 3)]
    public async Task TheListHasThePageSizesOfTheOptions(int pageNumber, int? pageSize, int skip, int take)
    {
        AddUsers(4);

        var page = await _admin.CallAsync((IUserAppService service) => service.GetListAsync(new PagedRequestDto { PageNumber = pageNumber, PageSize = pageSize }, Cancellation));

        Assert.Equal((skip, take), _admin.UserDirectory.LastRange);
        Assert.Equal((4, take), (page.TotalCount, page.Items.Count));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(int.MaxValue)]
    public async Task APageAfterTheLastOneIsEmptyAndNotAsked(int pageNumber)
    {
        AddUsers(4);

        var page = await _admin.CallAsync((IUserAppService service) => service.GetListAsync(new PagedRequestDto { PageNumber = pageNumber }, Cancellation));

        Assert.Empty(page.Items);
        Assert.Equal(4, page.TotalCount);
        Assert.Null(_admin.UserDirectory.LastRange);
    }

    [Fact]
    public async Task AUserIsShownWithItsRoles()
    {
        var user = _admin.UserDirectory.Add("mona", RoleNames.Customer, RoleNames.Manager);

        var dto = await _admin.CallAsync((IUserAppService service) => service.GetAsync(user.Id, Cancellation));

        Assert.Equal((user.Id, "mona", "mona@example.com", true), (dto.Id, dto.UserName, dto.Email, dto.IsEnabled));
        Assert.Equal([RoleNames.Customer, RoleNames.Manager], dto.Roles);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    public async Task ARoleIsAssignedAndRemoved(string role)
    {
        var user = _admin.UserDirectory.Add("omar");

        await CallAsync(service => service.AssignRoleAsync(user.Id, role, Cancellation));
        await CallAsync(service => service.RemoveRoleAsync(user.Id, role, Cancellation));

        Assert.Equal([$"assign {role} {user.Id}", $"remove {role} {user.Id}"], _admin.UserDirectory.Changes);
    }

    [Theory]
    [InlineData(RoleNames.Customer)]
    [InlineData("admin")]
    [InlineData("realm-admin")]
    [InlineData("")]
    public async Task AnotherRoleIsRejected(string role)
    {
        var user = _admin.UserDirectory.Add("sara");

        await ThrowsAsync(ErrorCode.ValidationFailed, IdentityMessageKeys.RoleNotAssignable, service => service.AssignRoleAsync(user.Id, role, Cancellation));
        await ThrowsAsync(ErrorCode.ValidationFailed, IdentityMessageKeys.RoleNotAssignable, service => service.RemoveRoleAsync(user.Id, role, Cancellation));
        Assert.Empty(_admin.UserDirectory.Changes);
    }

    [Fact]
    public async Task AUserIsDisabled()
    {
        var user = _admin.UserDirectory.Add("ziad");

        await CallAsync(service => service.DisableAsync(user.Id, Cancellation));

        Assert.Equal([$"disable {user.Id}"], _admin.UserDirectory.Changes);
    }

    /// <summary>Otherwise the last administrator could lock everyone out of the administration.</summary>
    [Fact]
    public async Task AdministratorsCannotDisableThemselvesOrRemoveTheirOwnRoleAdmin()
    {
        var self = _admin.UserDirectory.Add(_admin.UserId!.Value, "self", RoleNames.Admin, RoleNames.Manager);

        await ThrowsAsync(ErrorCode.Forbidden, IdentityMessageKeys.OwnAdminAccessIsKept, service => service.DisableAsync(self.Id, Cancellation));
        await ThrowsAsync(ErrorCode.Forbidden, IdentityMessageKeys.OwnAdminAccessIsKept, service => service.RemoveRoleAsync(self.Id, RoleNames.Admin, Cancellation));
        Assert.Empty(_admin.UserDirectory.Changes);

        await CallAsync(service => service.RemoveRoleAsync(self.Id, RoleNames.Manager, Cancellation));
        Assert.Equal([$"remove {RoleNames.Manager} {self.Id}"], _admin.UserDirectory.Changes);
    }

    [Fact]
    public async Task AnUnknownUserIsNotFound()
    {
        var id = Guid.CreateVersion7();

        await ThrowsAsync(ErrorCode.NotFound, IdentityMessageKeys.UserNotFound, service => service.GetAsync(id, Cancellation));
        await ThrowsAsync(ErrorCode.NotFound, IdentityMessageKeys.UserNotFound, service => service.AssignRoleAsync(id, RoleNames.Manager, Cancellation));
        await ThrowsAsync(ErrorCode.NotFound, IdentityMessageKeys.UserNotFound, service => service.RemoveRoleAsync(id, RoleNames.Manager, Cancellation));
        await ThrowsAsync(ErrorCode.NotFound, IdentityMessageKeys.UserNotFound, service => service.DisableAsync(id, Cancellation));
    }

    /// <summary>A change is always logged with an admin, so a call without a user changes nothing.</summary>
    [Fact]
    public async Task AChangeNeedsASignedInUser()
    {
        await using var anonymous = new ApplicationHost(sqlServer, userId: null);
        var user = anonymous.UserDirectory.Add("lina");

        await ErrorAssert.ThrowsAsync(ErrorCode.Unauthorized, CommonMessageKeys.Unauthorized, () => CallAsync(anonymous, service => service.AssignRoleAsync(user.Id, RoleNames.Admin, Cancellation)));
        await ErrorAssert.ThrowsAsync(ErrorCode.Unauthorized, CommonMessageKeys.Unauthorized, () => CallAsync(anonymous, service => service.DisableAsync(user.Id, Cancellation)));
        Assert.Empty(anonymous.UserDirectory.Changes);
    }

    private static Task<bool> CallAsync(ApplicationHost host, Func<IUserAppService, Task> call) =>
        host.CallAsync<IUserAppService, bool>(async service =>
        {
            await call(service);

            return true;
        });

    private Task<bool> CallAsync(Func<IUserAppService, Task> call) => CallAsync(_admin, call);

    private Task<ErrorException> ThrowsAsync(ErrorCode code, MessageKey key, Func<IUserAppService, Task> call) =>
        ErrorAssert.ThrowsAsync(code, key, () => CallAsync(call));

    private void AddUsers(int count)
    {
        for (var number = 0; number < count; number++)
        {
            _admin.UserDirectory.Add($"user{number}");
        }
    }
}
