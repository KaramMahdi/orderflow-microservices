using Domain.Shared.Layer.Context;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace Shared.AspNetCore.Logging;

/// <summary>Puts the request context into the log context for the time of the request.</summary>
/// <param name="next">The next middleware.</param>
internal sealed class RequestLogContextMiddleware(RequestDelegate next)
{
    /// <summary>Runs the middleware.</summary>
    /// <param name="httpContext">The request.</param>
    /// <param name="requestContext">The context of the request.</param>
    public async Task InvokeAsync(HttpContext httpContext, IRequestContext requestContext)
    {
        using (LogContext.Push(new RequestContextEnricher(requestContext)))
        {
            await next(httpContext).ConfigureAwait(false);
        }
    }
}
