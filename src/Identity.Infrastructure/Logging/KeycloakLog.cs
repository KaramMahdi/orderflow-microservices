using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Logging;

/// <summary>The log messages of the Keycloak adapter. Never a token or the secret of the service account.</summary>
internal static partial class KeycloakLog
{
    [LoggerMessage(EventId = LogEventRanges.Keycloak + 1, Level = LogLevel.Information, Message = "New access token for the service account, valid for {ExpiresInSeconds} s")]
    public static partial void ServiceAccountTokenReceived(this ILogger logger, int expiresInSeconds);
}
