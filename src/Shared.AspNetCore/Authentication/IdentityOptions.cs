using System.ComponentModel.DataAnnotations;
using Domain.Shared.Layer.Context;

namespace Shared.AspNetCore.Authentication;

/// <summary>
/// How a host validates the access tokens of Keycloak (ADR-0025). It holds no key and no secret: the public keys
/// and the issuer come from the metadata of the realm. A missing or wrong value stops the start of the host.
/// </summary>
public sealed class IdentityOptions : IValidatableObject
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Identity";

    /// <summary>The OpenID Connect metadata of the realm, at an address this host can reach.</summary>
    [Required]
    [Url]
    public string MetadataAddress { get; init; } = string.Empty;

    /// <summary>False only when the metadata is read over a private network without TLS, as in Docker Compose.</summary>
    public bool RequireHttpsMetadata { get; init; } = true;

    /// <summary>The audience a token must carry: this API.</summary>
    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>The clock difference accepted when the lifetime of a token is checked.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:05:00")]
    public TimeSpan ClockSkew { get; init; }

    /// <summary>The client id of each client app. A token of any other client is rejected (ADR-0013).</summary>
    public IReadOnlyDictionary<RequestSource, string> Clients { get; init; } = new Dictionary<RequestSource, string>();

    /// <summary>Returns the source of a client id, or <see cref="RequestSource.Unknown"/> when the client is not allowed.</summary>
    /// <param name="clientId">The value of the client_id claim.</param>
    public RequestSource GetSource(string? clientId) =>
        Clients.FirstOrDefault(client => string.Equals(client.Value, clientId, StringComparison.Ordinal)).Key;

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var expected = Enum.GetValues<RequestSource>().Where(source => source != RequestSource.Unknown);

        if (!Clients.Keys.Order().SequenceEqual(expected.Order())
            || Clients.Values.Any(string.IsNullOrWhiteSpace)
            || Clients.Values.Distinct(StringComparer.Ordinal).Count() != Clients.Count)
        {
            yield return new ValidationResult(
                $"{SectionName}:{nameof(Clients)} must name one different client id for each of: {string.Join(", ", expected)}.",
                [nameof(Clients)]);
        }
    }
}
