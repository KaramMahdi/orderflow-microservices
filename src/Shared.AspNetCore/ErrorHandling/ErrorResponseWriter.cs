using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>The only place that logs a failed request and writes its <see cref="ErrorDto"/>. The HTTP status is the code (ADR-0021).</summary>
/// <param name="messageReader">Finds the text.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class ErrorResponseWriter(ErrorMessageReader messageReader, ILogger<ErrorResponseWriter> logger)
{
    /// <summary>Logs the error and writes the response.</summary>
    /// <param name="httpContext">The request; nothing of its response is sent yet.</param>
    /// <param name="code">The error code.</param>
    /// <param name="key">The message key.</param>
    /// <param name="args">The values of the message. They are not logged: they can be personal data.</param>
    /// <param name="exception">The original exception, for the logs only.</param>
    public async Task WriteAsync(HttpContext httpContext, ErrorCode code, MessageKey key, IReadOnlyList<object?> args, Exception? exception)
    {
        var requestContext = httpContext.RequestServices.GetRequiredService<IRequestContext>();
        var level = LevelOf(code);
        LogFailed(level, exception, (int)code, key.Module, key.Name, requestContext.CorrelationId, requestContext.UserId, requestContext.Source);

        var message = await messageReader.ReadAsync(code, key, args, requestContext.Language, httpContext.RequestAborted).ConfigureAwait(false);

        // Without a token of ours, a client that went away is not an error.
        httpContext.Response.StatusCode = (int)code;
        await httpContext.Response.WriteAsJsonAsync(new ErrorDto(code, message)).ConfigureAwait(false);
    }

    private static LogLevel LevelOf(ErrorCode code) => code switch
    {
        >= ErrorCode.InternalServerError => LogLevel.Error,
        ErrorCode.Unauthorized => LogLevel.Information,
        ErrorCode.NotFound => LogLevel.Debug,
        _ => LogLevel.Warning,
    };

    [LoggerMessage(Message = "The request failed with {StatusCode} ({Module}.{Name}). Correlation id {CorrelationId}, user {UserId}, source {Source}")]
    private partial void LogFailed(LogLevel level, Exception? exception, int statusCode, string module, string name, string correlationId, Guid? userId, RequestSource source);
}
