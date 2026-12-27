using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Shared.Layer.Constants;
using Identity.Infrastructure.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Identity;

namespace Identity.Infrastructure.Tests;

/// <summary>The Keycloak adapter against a real Keycloak, with the service account of the realm file.</summary>
[Collection(KeycloakGroup.Name)]
public sealed class UserDirectoryTests : IAsyncDisposable
{
    private readonly KeycloakFixture _keycloak;
    private readonly ServiceProvider _services;
    private readonly IUserDirectory _directory;

    public UserDirectoryTests(KeycloakFixture keycloak)
    {
        _keycloak = keycloak;
        _services = new ServiceCollection().AddLogging().AddIdentityInfrastructure(keycloak.CreateConfiguration()).BuildServiceProvider();
        _directory = _services.GetRequiredService<IUserDirectory>();
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task AUserIsFoundById()
    {
        var user = await _keycloak.CreateUserAsync();

        Assert.Equal(new DirectoryUser(user.Id, user.Name, user.Email, IsEnabled: true), await _directory.FindAsync(user.Id, Cancellation));
        Assert.Null(await _directory.FindAsync(Guid.CreateVersion7(), Cancellation));
    }

    /// <summary>Every user is on exactly one page, and the count agrees with the pages.</summary>
    [Fact]
    public async Task ThePagesHoldEveryUserOnceSortedByName()
    {
        var created = new[] { await _keycloak.CreateUserAsync(), await _keycloak.CreateUserAsync(), await _keycloak.CreateUserAsync() };
        var count = await _directory.CountAsync(Cancellation);
        var users = new List<DirectoryUser>();

        for (var skip = 0; skip < count; skip += 2)
        {
            users.AddRange(await _directory.GetListAsync(skip, 2, Cancellation));
        }

        Assert.Equal(count, users.Count);
        Assert.Equal(users.Select(user => user.UserName).Order(StringComparer.Ordinal), users.Select(user => user.UserName));
        Assert.Equal(count, users.Select(user => user.Id).Distinct().Count());
        Assert.All(created, user => Assert.Contains(users, listed => listed.Id == user.Id));
    }

    /// <summary>The roles of Keycloak itself, such as offline_access, are not shown.</summary>
    [Fact]
    public async Task ANewUserIsACustomer()
    {
        var user = await _keycloak.CreateUserAsync();

        Assert.Equal([RoleNames.Customer], await _directory.GetRolesAsync(user.Id, Cancellation));
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    public async Task ARoleIsAssignedAndRemovedAndASecondCallChangesNothing(string role)
    {
        var user = await _keycloak.CreateUserAsync();

        Assert.True(await _directory.AssignRoleAsync(user.Id, role, Cancellation));
        Assert.False(await _directory.AssignRoleAsync(user.Id, role, Cancellation));
        Assert.Equal([role, RoleNames.Customer], (await _directory.GetRolesAsync(user.Id, Cancellation)).OrderByDescending(name => name == role));
        Assert.Contains(role, await ReadRolesFromTokenAsync(user));

        Assert.True(await _directory.RemoveRoleAsync(user.Id, role, Cancellation));
        Assert.False(await _directory.RemoveRoleAsync(user.Id, role, Cancellation));
        Assert.Equal([RoleNames.Customer], await _directory.GetRolesAsync(user.Id, Cancellation));
        Assert.DoesNotContain(role, await ReadRolesFromTokenAsync(user));
    }

    [Fact]
    public async Task ARoleTheRealmDoesNotHaveIsAnError()
    {
        var user = await _keycloak.CreateUserAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _directory.AssignRoleAsync(user.Id, "Missing", Cancellation));
    }

    [Fact]
    public async Task ADisabledUserKeepsItsDataAndCannotSignInOrRefresh()
    {
        var user = await _keycloak.CreateUserAsync();
        var tokens = await BrowserLogin.SignInAsync(_keycloak, "web", user);

        await _directory.DisableAsync(user.Id, Cancellation);

        Assert.Equal(new DirectoryUser(user.Id, user.Name, user.Email, IsEnabled: false), await _directory.FindAsync(user.Id, Cancellation));
        Assert.Equal([RoleNames.Customer], await _directory.GetRolesAsync(user.Id, Cancellation));

        using var refresh = await BrowserLogin.PostTokenAsync(_keycloak, new()
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = "web",
            ["refresh_token"] = tokens.GetProperty("refresh_token").GetString()!,
        });
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);

        using var page = await BrowserLogin.OpenLoginPageAsync(_keycloak, "web", BrowserLogin.Challenge("verifier"));
        using var login = await BrowserLogin.SendPasswordAsync(_keycloak, page, user);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    /// <summary>The limit of the service account: it manages users, and cannot change the realm or make itself its administrator.</summary>
    [Fact]
    public async Task TheServiceAccountCannotAdministerTheRealm()
    {
        var user = await _keycloak.CreateUserAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "admin/realms/orderflow/clients?clientId=realm-management");
        using var response = await _keycloak.SendAsAdminAsync(request);
        var client = (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation))[0].GetProperty("id").GetString();
        using var rolesRequest = new HttpRequestMessage(HttpMethod.Get, $"admin/realms/orderflow/clients/{client}/roles/realm-admin");
        using var roleResponse = await _keycloak.SendAsAdminAsync(rolesRequest);
        var realmAdmin = await roleResponse.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        using var serviceAccount = _services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(IUserDirectory));

        using var escalation = await serviceAccount.PostAsJsonAsync($"admin/realms/orderflow/users/{user.Id}/role-mappings/clients/{client}", new[] { realmAdmin }, Cancellation);
        using var realmChange = await serviceAccount.PutAsJsonAsync("admin/realms/orderflow", new { registrationAllowed = false }, Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, escalation.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, realmChange.StatusCode);
    }

    private async Task<IEnumerable<string?>> ReadRolesFromTokenAsync(TestUser user) =>
        BrowserLogin.ReadClaims(await BrowserLogin.SignInAsync(_keycloak, "web", user))
            .GetProperty(ClaimNames.Roles).EnumerateArray().Select(role => role.GetString());
}
