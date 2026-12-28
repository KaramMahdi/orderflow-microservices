namespace Domain.Shared.Layer.Constants;

/// <summary>The HTTP headers of our own that clients send or receive.</summary>
public static class ApiHeaders
{
    /// <summary>The id that follows a request through logs, messages and jobs. Read from the request, always in the response.</summary>
    public const string CorrelationId = "X-Correlation-ID";

    /// <summary>The version of the client app, when it sends one. Informational: a client can write anything.</summary>
    public const string ClientVersion = "X-Client-Version";
}
