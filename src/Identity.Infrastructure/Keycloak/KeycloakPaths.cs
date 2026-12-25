using System.Globalization;

namespace Identity.Infrastructure.Keycloak;

/// <summary>The paths of the Keycloak API, relative to <see cref="KeycloakAdminOptions.BaseAddress"/>.</summary>
internal static class KeycloakPaths
{
    public static string Token(string realm) => $"realms/{Uri.EscapeDataString(realm)}/protocol/openid-connect/token";

    public static string UserCount(string realm) => $"{Users(realm)}/count";

    public static string UserPage(string realm, int first, int max) =>
        string.Create(CultureInfo.InvariantCulture, $"{Users(realm)}?briefRepresentation=true&first={first}&max={max}");

    public static string User(string realm, Guid id) => $"{Users(realm)}/{id}";

    /// <summary>The realm roles given to the user directly.</summary>
    public static string UserRoles(string realm, Guid id) => $"{User(realm, id)}/role-mappings/realm";

    /// <summary>The same with the roles that come inside another role, as the default role of the realm.</summary>
    public static string EffectiveUserRoles(string realm, Guid id) => $"{UserRoles(realm, id)}/composite";

    /// <summary>The realm roles the user does not have directly and that may be assigned.</summary>
    public static string AvailableUserRoles(string realm, Guid id) => $"{UserRoles(realm, id)}/available";

    private static string Users(string realm) => $"admin/realms/{Uri.EscapeDataString(realm)}/users";
}
