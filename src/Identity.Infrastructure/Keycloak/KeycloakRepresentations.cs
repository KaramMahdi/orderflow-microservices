using System.Text.Json.Serialization;

namespace Identity.Infrastructure.Keycloak;

/// <summary>The part of a Keycloak user that we read.</summary>
internal sealed record KeycloakUser(Guid Id, string Username, string? Email, bool Enabled);

/// <summary>The only change we make to a user. Keycloak leaves the fields that are not sent as they are.</summary>
internal sealed record KeycloakUserState(bool Enabled);

/// <summary>A realm role. Keycloak wants both values when a role is assigned or removed.</summary>
internal sealed record KeycloakRole(Guid Id, string Name);

/// <summary>The answer of the token endpoint.</summary>
internal sealed record KeycloakToken(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("expires_in")] int ExpiresInSeconds);
