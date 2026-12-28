using OrderFlow.Application.Identity;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>A user directory in memory. It records the changes, so a test sees what reached the identity server.</summary>
internal sealed class FakeUserDirectory : IUserDirectory
{
    public List<DirectoryUser> Users { get; } = [];

    public Dictionary<Guid, List<string>> Roles { get; } = [];

    public List<string> Changes { get; } = [];

    public (int Skip, int Take)? LastRange { get; private set; }

    public DirectoryUser Add(string userName, params string[] roles) => Add(Guid.CreateVersion7(), userName, roles);

    public DirectoryUser Add(Guid id, string userName, params string[] roles)
    {
        var user = new DirectoryUser(id, userName, $"{userName}@example.com", IsEnabled: true);
        Users.Add(user);
        Roles[user.Id] = [.. roles];

        return user;
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default) => Task.FromResult(Users.Count);

    public Task<IReadOnlyList<DirectoryUser>> GetListAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        LastRange = (skip, take);

        return Task.FromResult<IReadOnlyList<DirectoryUser>>([.. Users.OrderBy(user => user.UserName, StringComparer.Ordinal).Skip(skip).Take(take)]);
    }

    public Task<DirectoryUser?> FindAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Users.Find(user => user.Id == id));

    public Task<IReadOnlyList<string>> GetRolesAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<string>>(Roles[id]);

    public Task<bool> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        if (Roles[id].Contains(role))
        {
            return Task.FromResult(false);
        }

        Roles[id].Add(role);
        Changes.Add($"assign {role} {id}");

        return Task.FromResult(true);
    }

    public Task<bool> RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        if (!Roles[id].Remove(role))
        {
            return Task.FromResult(false);
        }

        Changes.Add($"remove {role} {id}");

        return Task.FromResult(true);
    }

    public Task DisableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Changes.Add($"disable {id}");

        return Task.CompletedTask;
    }
}
