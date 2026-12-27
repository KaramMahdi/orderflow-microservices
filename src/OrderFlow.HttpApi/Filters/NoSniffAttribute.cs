using Microsoft.AspNetCore.Mvc.Filters;

namespace OrderFlow.HttpApi.Filters;

/// <summary>Tells the browser to trust the content type of the response and not to guess another one from the content (ADR-0011).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class NoSniffAttribute : ResultFilterAttribute
{
    private const string NoSniff = "nosniff";

    /// <inheritdoc />
    public override void OnResultExecuting(ResultExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.HttpContext.Response.Headers.XContentTypeOptions = NoSniff;
    }
}
