using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace Shared.AspNetCore.Logging;

/// <summary>
/// The log messages of the shared request handling. The correlation id, the user and the source are not in the texts:
/// every line of a request has them (<see cref="RequestContextEnricher"/>).
/// </summary>
internal static partial class RequestsLog
{
    /// <summary>The values of the message are never logged: they can be personal data.</summary>
    [LoggerMessage(EventId = LogEventRanges.Requests + 1, Message = "The request failed with {StatusCode} ({Module}.{Name}), exception {ExceptionType}")]
    public static partial void RequestFailed(this ILogger logger, LogLevel level, Exception? exception, int statusCode, string module, string name, string? exceptionType);

    [LoggerMessage(EventId = LogEventRanges.Requests + 2, Level = LogLevel.Warning, Message = "The translation {Module}.{List}.{Name} is missing in {Language}")]
    public static partial void TranslationMissing(this ILogger logger, string module, string? list, string name, string language);

    [LoggerMessage(EventId = LogEventRanges.Requests + 3, Level = LogLevel.Error, Message = "The translation {Module}.{Name} in {Language} could not be loaded; the last text in memory is used")]
    public static partial void TranslationNotLoaded(this ILogger logger, Exception exception, string module, string name, string language);

    [LoggerMessage(EventId = LogEventRanges.Requests + 4, Level = LogLevel.Warning, Message = "The placeholders of the translation {Module}.{Name} in {Language} do not match the {ArgumentCount} values of the error")]
    public static partial void TranslationPlaceholdersWrong(this ILogger logger, Exception exception, string module, string name, string language, int argumentCount);

    [LoggerMessage(EventId = LogEventRanges.Requests + 5, Level = LogLevel.Warning, Message = "The rate limit {Policy} refused the request")]
    public static partial void RateLimitExceeded(this ILogger logger, string? policy);
}
