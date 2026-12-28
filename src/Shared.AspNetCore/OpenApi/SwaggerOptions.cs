using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.OpenApi;

/// <summary>
/// The OpenAPI document and Swagger UI (ADR-0015). They are on in every environment. A missing address stops the start of
/// the host, unless Swagger is off.
/// </summary>
public sealed class SwaggerOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Swagger";

    /// <summary>The decision of ADR-0015 is that this stays on.</summary>
    public bool Enabled { get; init; }

    /// <summary>The name of the API, shown on the page and in the document.</summary>
    [Required]
    public string Title { get; init; } = string.Empty;

    /// <summary>The login page of the realm, at the address of the browser: the Authorize button opens it (ADR-0025).</summary>
    [Url]
    public string? AuthorizationUrl { get; init; }

    /// <summary>Where the page exchanges the code for a token, at the address of the browser too.</summary>
    [Url]
    public string? TokenUrl { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Enabled && (AuthorizationUrl is null || TokenUrl is null))
        {
            yield return new ValidationResult(
                $"{SectionName}:{nameof(AuthorizationUrl)} and {SectionName}:{nameof(TokenUrl)} are required when {SectionName}:{nameof(Enabled)} is true.",
                [nameof(AuthorizationUrl), nameof(TokenUrl)]);
        }
    }
}
