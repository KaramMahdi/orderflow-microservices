using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.AspNetCore.Logging;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>The only place that logs a failed request and writes its <see cref="ErrorDto"/>. The HTTP status is the code (ADR-0021).</summary>
/// <param name="messageReader">Finds the text.</param>
/// <param name="logger">The logger.</param>
/// <param name="loggerFactory">Creates the logger of the Audit category.</param>
internal sealed class ErrorResponseWriter(ErrorMessageReader messageReader, ILogger<ErrorResponseWriter> logger, ILoggerFactory loggerFactory)
{
    private readonly ILogger _auditLogger = loggerFactory.CreateLogger(LogCategories.Audit);

    /// <summary>Logs the error and writes the response.</summary>
    /// <param name="httpContext">The request; nothing of its response is sent yet.</param>
    /// <param name="code">The error code.</param>
    /// <param name="key">The message key.</param>
    /// <param name="args">The values of the message. They are not logged: they can be personal data.</param>
    /// <param name="exception">The original exception, for the logs only. Null for a bare status code.</param>
    public async Task WriteAsync(HttpContext httpContext, ErrorCode code, MessageKey key, IReadOnlyList<object?> args, Exception? exception)
    {
        var requestContext = httpContext.RequestServices.GetRequiredService<IRequestContext>();
        Log(httpContext.Request, code, key, exception);

        var message = await messageReader.ReadAsync(code, key, args, requestContext.Language, httpContext.RequestAborted).ConfigureAwait(false);

        // Without a token of ours, a client that went away is not an error.
        httpContext.Response.StatusCode = (int)code;
        await httpContext.Response.WriteAsJsonAsync(new ErrorDto(code, message)).ConfigureAwait(false);
    }

    private void Log(HttpRequest request, ErrorCode code, MessageKey key, Exception? exception)
    {
        // Below 500 nothing is broken: the type of the exception is enough, and a stack trace would only hide real failures.
        var level = LevelOf(code, exception);
        var details = code >= ErrorCode.InternalServerError ? exception : null;
        var exceptionType = exception?.GetType().Name;
        logger.RequestFailed(level, details, (int)code, key.Module, key.Name, exceptionType);

        if (code == ErrorCode.Forbidden)
        {
            _auditLogger.PermissionDenied(request.Method, request.Path, key.Module, key.Name);
        }
    }

    /// <summary>A call without a token and an unknown address are normal traffic, as long as our code did not throw (ADR-0021).</summary>
    private static LogLevel LevelOf(ErrorCode code, Exception? exception) => (code, exception) switch
    {
        ( >= ErrorCode.InternalServerError, _) => LogLevel.Error,
        (ErrorCode.Unauthorized, null) => LogLevel.Information,
        (ErrorCode.NotFound, null) => LogLevel.Debug,
        _ => LogLevel.Warning,
    };
}
