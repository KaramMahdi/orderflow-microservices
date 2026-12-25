namespace OrderFlow.Application.Contracts.Identity.Dtos;

/// <summary>One row of the user list. The roles are in <see cref="UserDto"/>: reading them costs a call per user.</summary>
public sealed class UserListItemDto
{
    /// <summary>The user id, the same as in the token.</summary>
    public Guid Id { get; init; }

    /// <summary>The user name.</summary>
    public required string UserName { get; init; }

    /// <summary>The email address, null when the user has none.</summary>
    public string? Email { get; init; }

    /// <summary>False when the user cannot sign in.</summary>
    public bool IsEnabled { get; init; }
}
