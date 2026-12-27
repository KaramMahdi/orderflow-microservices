namespace Domain.Shared.Layer.Constants;

/// <summary>
/// The roles of the system. Keycloak holds them (docker/keycloak/orderflow-realm.json) and puts them in the
/// <see cref="ClaimNames.Roles"/> claim (ADR-0025). The names are the same there and here.
/// </summary>
public static class RoleNames
{
    /// <summary>Full system control, including users and roles.</summary>
    public const string Admin = "Admin";

    /// <summary>Operations staff: manages products, sees all orders and payments.</summary>
    public const string Manager = "Manager";

    /// <summary>The end user. Every user who registers has it.</summary>
    public const string Customer = "Customer";

    /// <summary>Every role. A token or a user can also carry roles of Keycloak itself; those are not ours.</summary>
    public static IReadOnlyList<string> All { get; } = [Admin, Manager, Customer];

    /// <summary>The roles of the people who run the shop. They see the records of every customer.</summary>
    public static IReadOnlyList<string> Staff { get; } = [Admin, Manager];
}
