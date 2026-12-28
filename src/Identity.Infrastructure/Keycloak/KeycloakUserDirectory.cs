using System.Net;
using System.Net.Http.Json;
using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Identity;

namespace Identity.Infrastructure.Keycloak;

/// <summary>
/// The anti-corruption layer to the Keycloak Admin API: it turns the Keycloak users and roles into ours. A failed
/// call throws <see cref="HttpRequestException"/>; the shared error handler answers it.
/// </summary>
/// <param name="httpClient">The client of the Admin API; it carries the token of the service account.</param>
/// <param name="options">The realm.</param>
internal sealed class KeycloakUserDirectory(HttpClient httpClient, IOptions<KeycloakAdminOptions> options) : IUserDirectory
{
    private readonly string _realm = options.Value.Realm;

    /// <inheritdoc />
    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        httpClient.GetFromJsonAsync<int>(KeycloakPaths.UserCount(_realm), cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<DirectoryUser>> GetListAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        var users = await httpClient.GetFromJsonAsync<List<KeycloakUser>>(KeycloakPaths.UserPage(_realm, skip, take), cancellationToken).ConfigureAwait(false);

        return [.. (users ?? []).Select(ToDirectoryUser)];
    }

    /// <inheritdoc />
    public async Task<DirectoryUser?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(KeycloakPaths.User(_realm, id), cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<KeycloakUser>(cancellationToken).ConfigureAwait(false);

        return user is null ? null : ToDirectoryUser(user);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetRolesAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var roles = await GetRolesAsync(KeycloakPaths.EffectiveUserRoles(_realm, id), cancellationToken).ConfigureAwait(false);

        return [.. roles.Select(role => role.Name).Intersect(RoleNames.All, StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }

    /// <inheritdoc />
    public async Task<bool> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        if (await TryMoveRoleAsync(HttpMethod.Post, id, role, KeycloakPaths.AvailableUserRoles(_realm, id), cancellationToken).ConfigureAwait(false))
        {
            return true;
        }

        // Not available means the user has the role, or the realm does not have it: that one must not pass in silence.
        var assigned = await GetRolesAsync(KeycloakPaths.UserRoles(_realm, id), cancellationToken).ConfigureAwait(false);

        if (!assigned.Exists(candidate => string.Equals(candidate.Name, role, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"The realm {_realm} has no role {role} that the service account may assign.");
        }

        return false;
    }

    /// <inheritdoc />
    public Task<bool> RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken = default) =>
        TryMoveRoleAsync(HttpMethod.Delete, id, role, KeycloakPaths.UserRoles(_realm, id), cancellationToken);

    /// <inheritdoc />
    public async Task DisableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync(KeycloakPaths.User(_realm, id), new KeycloakUserState(Enabled: false), cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Assigns or removes a role. Returns false when it is not among the roles the change is possible for.</summary>
    private async Task<bool> TryMoveRoleAsync(HttpMethod method, Guid id, string role, string candidatesPath, CancellationToken cancellationToken)
    {
        var candidates = await GetRolesAsync(candidatesPath, cancellationToken).ConfigureAwait(false);

        if (candidates.Find(candidate => string.Equals(candidate.Name, role, StringComparison.Ordinal)) is not { } match)
        {
            return false;
        }

        using var request = new HttpRequestMessage(method, KeycloakPaths.UserRoles(_realm, id)) { Content = JsonContent.Create<KeycloakRole[]>([match]) };
        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        return true;
    }

    private async Task<List<KeycloakRole>> GetRolesAsync(string path, CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<KeycloakRole>>(path, cancellationToken).ConfigureAwait(false) ?? [];

    private static DirectoryUser ToDirectoryUser(KeycloakUser user) => new(user.Id, user.Username, user.Email, user.Enabled);
}
