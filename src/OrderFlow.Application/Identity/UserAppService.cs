using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Identity;
using OrderFlow.Application.Contracts.Identity.Dtos;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Identity;

namespace OrderFlow.Application.Identity;

/// <summary>The use cases of users and roles.</summary>
public sealed partial class UserAppService(
    IUserDirectory userDirectory,
    IRequestContext requestContext,
    IOptions<PagingOptions> pagingOptions,
    IMapper mapper,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<UserAppService> logger) : IUserAppService
{
    // Customer is not here: every user has it through the default role of the realm, so it cannot be taken away.
    private static readonly string[] AssignableRoles = [RoleNames.Admin, RoleNames.Manager];

    /// <inheritdoc />
    public async Task<PagedResultDto<UserListItemDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);

        var (skip, take) = pagingOptions.Value.GetRange(input);
        var totalCount = await userDirectory.CountAsync(cancellationToken).ConfigureAwait(false);

        IReadOnlyList<DirectoryUser> users = skip >= totalCount
            ? []
            : await userDirectory.GetListAsync((int)skip, take, cancellationToken).ConfigureAwait(false);

        return new PagedResultDto<UserListItemDto>(mapper.Map<List<UserListItemDto>>(users), totalCount);
    }

    /// <inheritdoc />
    public async Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
        var roles = await userDirectory.GetRolesAsync(id, cancellationToken).ConfigureAwait(false);

        return mapper.Map<UserDto>((user, roles));
    }

    /// <inheritdoc />
    public async Task AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        var adminId = requestContext.GetRequiredUserId();
        CheckAssignable(role);
        await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
        await userDirectory.AssignRoleAsync(id, role, cancellationToken).ConfigureAwait(false);
        LogRoleAssigned(logger, adminId, role, id);
    }

    /// <inheritdoc />
    public async Task RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        var adminId = requestContext.GetRequiredUserId();
        CheckAssignable(role);

        if (role == RoleNames.Admin)
        {
            CheckNotSelf(adminId, id);
        }

        await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
        await userDirectory.RemoveRoleAsync(id, role, cancellationToken).ConfigureAwait(false);
        LogRoleRemoved(logger, adminId, role, id);
    }

    /// <inheritdoc />
    public async Task DisableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var adminId = requestContext.GetRequiredUserId();
        CheckNotSelf(adminId, id);
        await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
        await userDirectory.DisableAsync(id, cancellationToken).ConfigureAwait(false);
        LogDisabled(logger, adminId, id);
    }

    private static void CheckAssignable(string role)
    {
        if (!AssignableRoles.Contains(role, StringComparer.Ordinal))
        {
            throw new ErrorException(ErrorCode.ValidationFailed, IdentityMessageKeys.RoleNotAssignable, role);
        }
    }

    // Keeps an administrator from locking themselves out (ADR-0025).
    private static void CheckNotSelf(Guid adminId, Guid userId)
    {
        if (adminId == userId)
        {
            throw new ErrorException(ErrorCode.Forbidden, IdentityMessageKeys.OwnAdminAccessIsKept);
        }
    }

    private async Task<DirectoryUser> GetExistingAsync(Guid id, CancellationToken cancellationToken) =>
        await userDirectory.FindAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, IdentityMessageKeys.UserNotFound, id);

    // Keycloak records only our service account, so these lines are the only trace of the admin. Ids only.
    [LoggerMessage(Level = LogLevel.Information, Message = "Admin {AdminId} assigned the role {Role} to user {UserId}")]
    private static partial void LogRoleAssigned(ILogger logger, Guid adminId, string role, Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin {AdminId} removed the role {Role} from user {UserId}")]
    private static partial void LogRoleRemoved(ILogger logger, Guid adminId, string role, Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin {AdminId} disabled user {UserId}")]
    private static partial void LogDisabled(ILogger logger, Guid adminId, Guid userId);
}
