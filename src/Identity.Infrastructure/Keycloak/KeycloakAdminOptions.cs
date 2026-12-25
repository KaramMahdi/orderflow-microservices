using System.ComponentModel.DataAnnotations;

namespace Identity.Infrastructure.Keycloak;

/// <summary>
/// The service account that calls the Keycloak Admin API (ADR-0025). A missing value stops the start of the host.
/// </summary>
public sealed class KeycloakAdminOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "KeycloakAdmin";

    /// <summary>The address of Keycloak, at an address this host can reach, with a slash at the end.</summary>
    [Required]
    [Url]
    public string BaseAddress { get; init; } = string.Empty;

    /// <summary>The realm.</summary>
    [Required]
    public string Realm { get; init; } = string.Empty;

    /// <summary>The client of the service account.</summary>
    [Required]
    public string ClientId { get; init; } = string.Empty;

    /// <summary>The secret of the client. Only from an environment variable, never logged.</summary>
    [Required]
    public string ClientSecret { get; init; } = string.Empty;
}
