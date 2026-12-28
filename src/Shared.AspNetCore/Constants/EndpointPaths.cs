namespace Shared.AspNetCore.Constants;

/// <summary>
/// Paths of the technical endpoints every host exposes.
/// </summary>
public static class EndpointPaths
{
    /// <summary>Health endpoint, used by the container healthcheck.</summary>
    public const string Health = "/health";

    /// <summary>The OpenAPI documents, by name.</summary>
    public const string OpenApi = "/openapi/{documentName}.json";

    /// <summary>The OpenAPI document of the API: v1 is the default name of ASP.NET Core.</summary>
    public const string OpenApiV1 = "/openapi/v1.json";

    /// <summary>Swagger UI, without a slash as its package wants it.</summary>
    public const string Swagger = "swagger";

    /// <summary>The Hangfire dashboard. Only its own port has it (ADR-0009).</summary>
    public const string JobDashboard = "/hangfire";
}
