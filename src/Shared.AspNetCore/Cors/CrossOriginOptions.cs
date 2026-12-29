using System.ComponentModel.DataAnnotations;

namespace Shared.AspNetCore.Cors;

/// <summary>
/// Which pages of another origin may call the host from a browser, and how (ADR-0035). Everything is written in full: a
/// wildcard stops the start of the host. The headers that a page may read are not a setting, because our code writes them.
/// </summary>
public sealed class CrossOriginOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Cors";

    private const string Wildcard = "*";

    /// <summary>The origins of the website: scheme, host and port, without a slash at the end. A browser compares the text.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];

    /// <summary>The HTTP methods of the API.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> AllowedMethods { get; init; } = [];

    /// <summary>The headers that a page may send.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> AllowedHeaders { get; init; } = [];

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var origin in AllowedOrigins.Where(origin => !IsOrigin(origin)))
        {
            yield return new ValidationResult(
                $"{SectionName}:{nameof(AllowedOrigins)} has the value '{origin}'. An origin is a scheme, a host and a port, with no wildcard and no slash at the end.",
                [nameof(AllowedOrigins)]);
        }

        if (AllowedMethods.Any(IsEmptyOrWildcard))
        {
            yield return new ValidationResult($"{SectionName}:{nameof(AllowedMethods)} has an empty value or a wildcard.", [nameof(AllowedMethods)]);
        }

        if (AllowedHeaders.Any(IsEmptyOrWildcard))
        {
            yield return new ValidationResult($"{SectionName}:{nameof(AllowedHeaders)} has an empty value or a wildcard.", [nameof(AllowedHeaders)]);
        }
    }

    private static bool IsEmptyOrWildcard(string value) => string.IsNullOrWhiteSpace(value) || value.Contains(Wildcard, StringComparison.Ordinal);

    /// <summary>The value must be exactly what a browser sends, so it is compared with the origin of the address that it is.</summary>
    private static bool IsOrigin(string value) =>
        !IsEmptyOrWildcard(value)
        && Uri.TryCreate(value, UriKind.Absolute, out var address)
        && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)
        && address.GetLeftPart(UriPartial.Authority) == value;
}
