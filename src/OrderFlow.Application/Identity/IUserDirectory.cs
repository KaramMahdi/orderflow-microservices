namespace OrderFlow.Application.Identity;

/// <summary>
/// The users and their roles in the identity server. Identity.Infrastructure implements it for Keycloak (ADR-0025).
/// Our database keeps no copy.
/// </summary>
public interface IUserDirectory
{
    /// <summary>Counts the users.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<int> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns some users, sorted by user name.</summary>
    /// <param name="skip">The number of users to skip.</param>
    /// <param name="take">The largest number of users to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<IReadOnlyList<DirectoryUser>> GetListAsync(int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Returns a user, or null when there is none.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<DirectoryUser?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns the roles of an existing user, only those in <see cref="Domain.Shared.Layer.Constants.RoleNames"/>.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<IReadOnlyList<string>> GetRolesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gives an existing user a role. Changes nothing when the user has it already.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True when the user did not have the role.</returns>
    Task<bool> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken = default);

    /// <summary>Takes a role from an existing user. Changes nothing when the user does not have it.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True when the user had the role.</returns>
    Task<bool> RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken = default);

    /// <summary>Stops an existing user from signing in.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task DisableAsync(Guid id, CancellationToken cancellationToken = default);
}
