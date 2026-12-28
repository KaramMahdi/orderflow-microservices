using Domain.Shared.Layer.Context;
using Serilog.Core;
using Serilog.Events;

namespace Shared.AspNetCore.Logging;

/// <summary>
/// Adds the correlation id, the user and the source to every line of a request (ADR-0013). They are read when the line
/// is written: the user is known only after the authentication, and the lines after it must have it.
/// </summary>
/// <param name="requestContext">The context of the request.</param>
internal sealed class RequestContextEnricher(IRequestContext requestContext) : ILogEventEnricher
{
    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        logEvent.AddOrUpdateProperty(new LogEventProperty(nameof(IRequestContext.CorrelationId), new ScalarValue(requestContext.CorrelationId)));
        logEvent.AddOrUpdateProperty(new LogEventProperty(nameof(IRequestContext.UserId), new ScalarValue(requestContext.UserId)));
        logEvent.AddOrUpdateProperty(new LogEventProperty(nameof(IRequestContext.Source), new ScalarValue(requestContext.Source)));
    }
}
