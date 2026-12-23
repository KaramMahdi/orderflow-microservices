namespace Domain.Shared.Layer.Errors;

/// <summary>
/// Turns a known framework exception into an <see cref="ErrorException"/>, so the shared error handler
/// does not depend on the framework that threw it (ADR-0021). The handler logs the original exception.
/// </summary>
public interface IExceptionMapper
{
    /// <summary>Returns the matching <see cref="ErrorException"/>, or null when the exception is not known here.</summary>
    /// <param name="exception">The exception that was thrown.</param>
    ErrorException? Map(Exception exception);
}
