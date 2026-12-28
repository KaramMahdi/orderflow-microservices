using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>
/// The log messages of Identity. Ids only: never a user name or an email. The user is TargetUserId, because UserId on
/// every line is the signed-in user, here the administrator.
/// </summary>
internal static partial class IdentityLog
{
    [LoggerMessage(EventId = LogEventRanges.Identity + 1, Level = LogLevel.Information, Message = "Reading user {TargetUserId}")]
    public static partial void ReadingUser(this ILogger logger, Guid targetUserId);

    [LoggerMessage(EventId = LogEventRanges.Identity + 2, Level = LogLevel.Information, Message = "User {TargetUserId} read")]
    public static partial void UserRead(this ILogger logger, Guid targetUserId);

    [LoggerMessage(EventId = LogEventRanges.Identity + 3, Level = LogLevel.Information, Message = "Listing users")]
    public static partial void ListingUsers(this ILogger logger);

    [LoggerMessage(EventId = LogEventRanges.Identity + 4, Level = LogLevel.Information, Message = "{ItemCount} of {TotalCount} users listed")]
    public static partial void UsersListed(this ILogger logger, int itemCount, int totalCount);

    [LoggerMessage(EventId = LogEventRanges.Identity + 5, Level = LogLevel.Information, Message = "Assigning the role {Role} to user {TargetUserId}")]
    public static partial void AssigningRole(this ILogger logger, string role, Guid targetUserId);

    [LoggerMessage(EventId = LogEventRanges.Identity + 6, Level = LogLevel.Information, Message = "Removing the role {Role} from user {TargetUserId}")]
    public static partial void RemovingRole(this ILogger logger, string role, Guid targetUserId);

    [LoggerMessage(EventId = LogEventRanges.Identity + 7, Level = LogLevel.Information, Message = "Disabling user {TargetUserId}")]
    public static partial void DisablingUser(this ILogger logger, Guid targetUserId);

    // The end of a change goes to the Audit category. Keycloak records only our service account, so these lines are the
    // only trace of the administrator.
    [LoggerMessage(EventId = LogEventRanges.Identity + 8, Level = LogLevel.Information, Message = "Admin {AdminId} assigned the role {Role} to user {TargetUserId}")]
    public static partial void RoleAssigned(this ILogger logger, Guid adminId, string role, Guid targetUserId);

    [LoggerMessage(EventId = LogEventRanges.Identity + 9, Level = LogLevel.Information, Message = "Admin {AdminId} removed the role {Role} from user {TargetUserId}")]
    public static partial void RoleRemoved(this ILogger logger, Guid adminId, string role, Guid targetUserId);

    [LoggerMessage(EventId = LogEventRanges.Identity + 10, Level = LogLevel.Information, Message = "Admin {AdminId} disabled user {TargetUserId}")]
    public static partial void UserDisabled(this ILogger logger, Guid adminId, Guid targetUserId);

    // No change, so these two are not in the Audit category.
    [LoggerMessage(EventId = LogEventRanges.Identity + 11, Level = LogLevel.Information, Message = "User {TargetUserId} already had the role {Role}: nothing changed")]
    public static partial void RoleAlreadyAssigned(this ILogger logger, Guid targetUserId, string role);

    [LoggerMessage(EventId = LogEventRanges.Identity + 12, Level = LogLevel.Information, Message = "User {TargetUserId} did not have the role {Role}: nothing changed")]
    public static partial void RoleNotAssigned(this ILogger logger, Guid targetUserId, string role);
}
