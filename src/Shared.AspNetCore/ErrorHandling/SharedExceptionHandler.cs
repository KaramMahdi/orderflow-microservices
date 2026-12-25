using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>
/// Turns every exception into an <see cref="Domain.Shared.Layer.Dtos.ErrorDto"/> (golden rule 20): an
/// <see cref="ErrorException"/> as it is, a known framework exception through the first
/// <see cref="IExceptionMapper"/> that knows it, and anything else as a generic 500 without details.
/// </summary>
/// <param name="mappers">The mappers of the layers.</param>
/// <param name="responseWriter">Writes the response.</param>
internal sealed class SharedExceptionHandler(IEnumerable<IExceptionMapper> mappers, ErrorResponseWriter responseWriter) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var error = exception as ErrorException
            ?? mappers.Select(mapper => mapper.Map(exception)).FirstOrDefault(mapped => mapped is not null)
            ?? new ErrorException(ErrorCode.InternalServerError, CommonMessageKeys.InternalServerError);

        await responseWriter.WriteAsync(httpContext, error.Code, error.Key, error.Args, exception).ConfigureAwait(false);

        return true;
    }
}
