using Domain.Shared.Layer.Constants;
using Microsoft.AspNetCore.Http;

namespace Shared.AspNetCore.Context;

/// <summary>Fills the request context and sends the correlation id back.</summary>
/// <param name="next">The next middleware.</param>
internal sealed class RequestContextMiddleware(RequestDelegate next)
{
    /// <summary>Runs the middleware.</summary>
    /// <param name="httpContext">The request.</param>
    /// <param name="requestContext">The context of the request.</param>
    public async Task InvokeAsync(HttpContext httpContext, RequestContext requestContext)
    {
        requestContext.Fill(httpContext);

        // Set at the last moment: the error handler clears the headers that are already there.
        httpContext.Response.OnStarting(() =>
        {
            httpContext.Response.Headers[ApiHeaders.CorrelationId] = requestContext.CorrelationId;

            return Task.CompletedTask;
        });

        try
        {
            await next(httpContext).ConfigureAwait(false);
        }
        finally
        {
            requestContext.Release();
        }
    }
}
