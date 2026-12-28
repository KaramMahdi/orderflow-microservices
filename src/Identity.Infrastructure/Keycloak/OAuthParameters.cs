namespace Identity.Infrastructure.Keycloak;

/// <summary>The form fields of a token request with client credentials (RFC 6749, section 4.4).</summary>
internal static class OAuthParameters
{
    public const string GrantType = "grant_type";

    public const string ClientCredentials = "client_credentials";

    public const string ClientId = "client_id";

    public const string ClientSecret = "client_secret";
}
