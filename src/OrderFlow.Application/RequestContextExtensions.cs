using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Application;

/// <summary>What the use cases ask the request context.</summary>
internal static class RequestContextExtensions
{
    /// <summary>Returns the signed-in user, or throws <see cref="ErrorCode.Unauthorized"/> for an anonymous call.</summary>
    /// <param name="requestContext">The request context.</param>
    public static Guid GetRequiredUserId(this IRequestContext requestContext) =>
        requestContext.UserId ?? throw new ErrorException(ErrorCode.Unauthorized, CommonMessageKeys.Unauthorized);

    /// <summary>Returns true when the signed-in user is an administrator or a manager.</summary>
    /// <param name="requestContext">The request context.</param>
    public static bool IsStaff(this IRequestContext requestContext) => RoleNames.Staff.Any(requestContext.IsInRole);
}
