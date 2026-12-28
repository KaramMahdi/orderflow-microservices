namespace Domain.Shared.Layer.Constants;

/// <summary>The claims of an access token that the code reads (ADR-0013, ADR-0025).</summary>
public static class ClaimNames
{
    /// <summary>The user id, a Guid.</summary>
    public const string Subject = "sub";

    /// <summary>The client app that asked for the token. The source of a request comes from it.</summary>
    public const string ClientId = "client_id";

    /// <summary>The roles of the user, one claim per role (<see cref="RoleNames"/>).</summary>
    public const string Roles = "roles";
}
