using Domain.Shared.Layer.Errors;

namespace OrderFlow.Application.Errors;

/// <summary>Tells a job that works on many records whether an error is about one of them, so it can go on with the others.</summary>
/// <param name="exceptionMappers">They know the exceptions of the layers below.</param>
public sealed class ErrorClassifier(IEnumerable<IExceptionMapper> exceptionMappers)
{
    /// <summary>
    /// An error below 500 is about the record only: a rule, a concurrent change or a constraint. Anything else, such as a
    /// database that does not answer, would meet every other record too.
    /// </summary>
    /// <param name="exception">The error.</param>
    public bool IsRefusal(Exception exception)
    {
        var error = exception as ErrorException ?? exceptionMappers.Select(mapper => mapper.Map(exception)).FirstOrDefault(mapped => mapped is not null);

        return error is { Code: < ErrorCode.InternalServerError };
    }
}
