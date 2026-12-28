using System.Net;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Http;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>
/// Knows the exceptions of ASP.NET Core and of HttpClient: a request that cannot be read is a 400, and a service
/// that does not answer (Keycloak, later the payment provider) is a 503. A call that the other service refused
/// (4xx) is a mistake of ours, so it stays unknown here.
/// </summary>
internal sealed class FrameworkExceptionMapper : IExceptionMapper
{
    /// <inheritdoc />
    public ErrorException? Map(Exception exception) => exception switch
    {
        BadHttpRequestException => new ErrorException(ErrorCode.BadRequest, CommonMessageKeys.BadRequest),
        HttpRequestException { StatusCode: null or >= HttpStatusCode.InternalServerError } => Unavailable(),

        // How HttpClient reports its own timeout.
        TaskCanceledException { InnerException: TimeoutException } => Unavailable(),
        _ => null,
    };

    private static ErrorException Unavailable() => new(ErrorCode.ServiceUnavailable, CommonMessageKeys.ServiceUnavailable);
}
