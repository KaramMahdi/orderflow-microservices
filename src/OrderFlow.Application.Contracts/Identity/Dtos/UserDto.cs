namespace OrderFlow.Application.Contracts.Identity.Dtos;

/// <summary>A user with its roles. Users live in Keycloak, so they have no audit columns (ADR-0025).</summary>
public sealed class UserDto
{
    /// <summary>The user id, the same as in the token.</summary>
    public Guid Id { get; init; }

    /// <summary>The user name.</summary>
    public required string UserName { get; init; }

    /// <summary>The email address, null when the user has none.</summary>
    public string? Email { get; init; }

    /// <summary>False when the user cannot sign in.</summary>
    public bool IsEnabled { get; init; }

    /// <summary>The roles, sorted by name.</summary>
    public required IReadOnlyList<string> Roles { get; init; }
}
