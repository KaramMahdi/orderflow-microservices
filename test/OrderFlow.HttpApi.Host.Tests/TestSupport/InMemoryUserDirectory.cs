using Domain.Shared.Layer.Constants;
using OrderFlow.Application.Identity;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>Stands in for Keycloak: every id is a user. The real one is tested in Identity.Infrastructure.Tests.</summary>
internal sealed class InMemoryUserDirectory : IUserDirectory
{
    /// <summary>False when the user already has the role that is assigned, or does not have the one that is removed.</summary>
    public bool RolesChange { get; init; } = true;

    public Task<int> CountAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

    public Task<IReadOnlyList<DirectoryUser>> GetListAsync(int skip, int take, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DirectoryUser>>([UserOf(Guid.NewGuid())]);

    public Task<DirectoryUser?> FindAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<DirectoryUser?>(UserOf(id));

    public Task<IReadOnlyList<string>> GetRolesAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>([RoleNames.Customer]);

    public Task<bool> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken = default) => Task.FromResult(RolesChange);

    public Task<bool> RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken = default) => Task.FromResult(RolesChange);

    public Task DisableAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;

    private static DirectoryUser UserOf(Guid id) => new(id, "test-user", Email: null, IsEnabled: true);
}
