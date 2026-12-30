using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Shared.Layer.Constants;
using DotNet.Testcontainers.Builders;
using Microsoft.Extensions.Configuration;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using Testcontainers.Keycloak;

namespace Identity.Infrastructure.Tests.TestSupport;

/// <summary>
/// One real Keycloak container with the realm file of the repository, on its own in-memory database. The tests
/// share it, so each one creates its own users.
/// </summary>
public sealed class KeycloakFixture : IAsyncLifetime
{
    private const string AdminUser = "admin";
    private const string RealmFile = "orderflow-realm.json";

    // New secrets for each run.
    private readonly string _adminPassword = NewSecret();
    private readonly string _userAdminSecret = NewSecret();
    private readonly KeycloakContainer _container;
    private HttpClient? _http;

    public KeycloakFixture()
    {
        _container = new KeycloakBuilder(Setting("KEYCLOAK_IMAGE"))
            .WithUsername(AdminUser)
            .WithPassword(_adminPassword)
            .WithEnvironment("KC_SPI_EVENTS_LISTENER__JBOSS_LOGGING__SUCCESS_LEVEL", "info")
            .WithEnvironment("KEYCLOAK_USER_ADMIN_SECRET", _userAdminSecret)
            .WithEnvironment("TEST_ADMIN_PASSWORD", TestUsers[RoleNames.Admin].Password)
            .WithEnvironment("TEST_MANAGER_PASSWORD", TestUsers[RoleNames.Manager].Password)
            .WithEnvironment("TEST_CUSTOMER_PASSWORD", TestUsers[RoleNames.Customer].Password)
            .WithEnvironment("WEB_CLIENT_REDIRECT_URI", RedirectUris["web"])
            .WithEnvironment("MOBILE_CLIENT_REDIRECT_URI", RedirectUris["mobile"])
            .WithEnvironment("API_CLIENT_REDIRECT_URI", RedirectUris["api"])
            .WithRealm(Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), RealmFile))
            .WithResourceMapping(DirectoryPath.Of(Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), "themes")), DirectoryPath.Of("/opt/keycloak/themes"))
            .Build();
    }

    /// <summary>The redirect address of each client app, by client id.</summary>
    public static IReadOnlyDictionary<string, string> RedirectUris { get; } = new Dictionary<string, string>
    {
        ["web"] = Setting("WEB_CLIENT_REDIRECT_URI"),
        ["mobile"] = Setting("MOBILE_CLIENT_REDIRECT_URI"),
        ["api"] = Setting("API_CLIENT_REDIRECT_URI"),
    };

    /// <summary>The users of the realm file, by role.</summary>
    internal IReadOnlyDictionary<string, TestUser> TestUsers { get; } = new Dictionary<string, TestUser>
    {
        [RoleNames.Admin] = new("test-admin", "test-admin@example.com", NewSecret()),
        [RoleNames.Manager] = new("test-manager", "test-manager@example.com", NewSecret()),
        [RoleNames.Customer] = new("test-customer", "test-customer@example.com", NewSecret()),
    };

    /// <summary>The secrets of the container that must never be written to a log.</summary>
    internal IReadOnlyList<string> Secrets => [_adminPassword, _userAdminSecret, .. TestUsers.Values.Select(user => user.Password)];

    /// <summary>The address of Keycloak on this machine.</summary>
    internal Uri Address => new(_container.GetBaseAddress());

    /// <summary>A client that follows no redirect and keeps no cookie: the tests look at both.</summary>
    internal HttpClient Http => _http ?? throw new InvalidOperationException("The container is not started.");

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);
        _http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = new Uri(_container.GetBaseAddress()) };
    }

    public async ValueTask DisposeAsync()
    {
        _http?.Dispose();
        await _container.DisposeAsync();
    }

    /// <summary>The settings of the host: its real file, and what Docker Compose adds from the environment.</summary>
    internal IConfiguration CreateConfiguration(params (string Key, string? Value)[] overrides) =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), "host.appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Identity:MetadataAddress"] = new Uri(new Uri(_container.GetBaseAddress()), "realms/orderflow/.well-known/openid-configuration").ToString(),
                ["Identity:RequireHttpsMetadata"] = "false",
                ["KeycloakAdmin:BaseAddress"] = _container.GetBaseAddress(),
                ["KeycloakAdmin:ClientSecret"] = _userAdminSecret,
            })
            .AddInMemoryCollection(overrides.Select(setting => KeyValuePair.Create(setting.Key, setting.Value)))
            .Build();

    /// <summary>Creates a user as the console does, with the default role of the realm.</summary>
    internal async Task<TestUser> CreateUserAsync()
    {
        var name = $"user-{Guid.NewGuid():N}";
        var user = new TestUser(name, $"{name}@example.com", NewSecret());
        using var request = new HttpRequestMessage(HttpMethod.Post, "admin/realms/orderflow/users")
        {
            Content = JsonContent.Create(new
            {
                username = user.Name,
                email = user.Email,
                firstName = "Test",
                lastName = "User",
                emailVerified = true,
                enabled = true,
                credentials = new[] { new { type = "password", value = user.Password, temporary = false } },
            }),
        };
        using var response = await SendAsAdminAsync(request);
        response.EnsureSuccessStatusCode();

        return user with { Id = Guid.Parse(response.Headers.Location!.Segments[^1]) };
    }

    /// <summary>Calls the Admin API as the administrator of the console, not as our service account.</summary>
    internal async Task<HttpResponseMessage> SendAsAdminAsync(HttpRequestMessage request)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "admin-cli",
            ["username"] = AdminUser,
            ["password"] = _adminPassword,
        });
        using var response = await Http.PostAsync("realms/master/protocol/openid-connect/token", content, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.GetProperty("access_token").GetString());

        return await Http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>Everything Keycloak wrote to its log so far.</summary>
    internal async Task<string> ReadLogAsync()
    {
        var (output, errors) = await _container.GetLogsAsync(ct: TestContext.Current.CancellationToken);

        return output + errors;
    }

    /// <summary>Changes the lifetime of the access tokens that the realm issues from now on.</summary>
    internal async Task SetTokenLifetimeAsync(int seconds)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "admin/realms/orderflow") { Content = JsonContent.Create(new { accessTokenLifespan = seconds }) };
        using var response = await SendAsAdminAsync(request);
        response.EnsureSuccessStatusCode();
    }

    private static string NewSecret() => $"Aa1!{Guid.NewGuid():N}";

    private static string Setting(string name) =>
        RepositoryFiles.ReadLines(".env.example").Single(line => line.StartsWith($"{name}=", StringComparison.Ordinal))[(name.Length + 1)..];
}

/// <summary>A user of one test.</summary>
internal sealed record TestUser(string Name, string Email, string Password)
{
    public Guid Id { get; init; }
}
