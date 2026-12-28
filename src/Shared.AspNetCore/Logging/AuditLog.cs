using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace Shared.AspNetCore.Logging;

/// <summary>
/// The audit messages of every host, written to the category <see cref="LogCategories.Audit"/>. The password is typed
/// at Keycloak, whose own log has each login (ADR-0025). A host sees only the token, and never logs it.
/// </summary>
internal static partial class AuditLog
{
    /// <summary>The reason is the type of the exception: its text can hold parts of the token.</summary>
    [LoggerMessage(EventId = LogEventRanges.Audit + 1, Level = LogLevel.Warning, Message = "Sign-in failed: the token was refused ({Reason})")]
    public static partial void TokenRefused(this ILogger logger, string reason);

    [LoggerMessage(EventId = LogEventRanges.Audit + 2, Level = LogLevel.Warning, Message = "Sign-in failed: the token is valid, but its client {ClientId} is not allowed")]
    public static partial void ClientRefused(this ILogger logger, string? clientId);

    [LoggerMessage(EventId = LogEventRanges.Audit + 3, Level = LogLevel.Warning, Message = "Permission denied: {RequestMethod} {RequestPath} ({Module}.{Name})")]
    public static partial void PermissionDenied(this ILogger logger, string requestMethod, string? requestPath, string module, string name);
}
