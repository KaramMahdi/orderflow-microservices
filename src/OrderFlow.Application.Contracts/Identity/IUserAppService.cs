using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Identity.Dtos;

namespace OrderFlow.Application.Contracts.Identity;

/// <summary>
/// The use cases of users and roles. Administration only. Users register and sign in on the Keycloak page, so
/// nothing here creates a user or sees a password (ADR-0025).
/// </summary>
public interface IUserAppService
{
    /// <summary>Returns a page of the users, sorted by user name.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<UserListItemDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns a user with its roles.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<UserDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gives a user the role Admin or Manager. Does nothing when the user has it already.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes the role Admin or Manager from a user. Does nothing when the user does not have it. The callers cannot
    /// take the role Admin from themselves.
    /// </summary>
    /// <param name="id">The user id.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops a user from signing in. An access token the user already has works until it expires. The callers cannot
    /// disable themselves.
    /// </summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task DisableAsync(Guid id, CancellationToken cancellationToken = default);
}
