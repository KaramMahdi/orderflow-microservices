namespace Shared.AspNetCore.OpenApi;

/// <summary>Names inside the OpenAPI document.</summary>
public static class OpenApiNames
{
    /// <summary>The security scheme of the access tokens.</summary>
    public const string BearerScheme = "Bearer";

    /// <summary>The names of the values of an enum, in the same order. Client generators read this extension.</summary>
    public const string EnumNamesExtension = "x-enum-varnames";
}
