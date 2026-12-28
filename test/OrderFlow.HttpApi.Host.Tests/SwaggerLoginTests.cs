using System.Text.RegularExpressions;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Identity.Infrastructure.Tests.TestSupport;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;
using Serilog.Core;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>
/// What the Authorize button of Swagger does, on the real host with a real Keycloak and a real database: the login page,
/// the code, the token of the client that the page names, then calls with this token.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed partial class SwaggerLoginTests(SeededDatabase database, KeycloakFixture keycloak) : IClassFixture<SeededDatabase>, IClassFixture<KeycloakFixture>
{
    [Fact]
    public async Task ATokenFromTheLoginOpensASecuredCallAndNoTokenDoesNot()
    {
        await using var host = CreateHost();
        var admin = await SignInAsync(host, RoleNames.Admin);

        using var allowed = await host.SendAsync(HttpMethod.Get, "/api/orders", admin);
        using var refused = await host.SendAsync(HttpMethod.Get, "/api/orders");

        Assert.Equal(200, (int)allowed.StatusCode);
        Assert.Equal("Sign in to continue.", await ErrorAssert.IsErrorAsync(401, refused));
    }

    /// <summary>Golden rule 16: the order and the log know that the request came from the client Api. The log never has the token (rule 9).</summary>
    [Fact]
    public async Task TheRequestsHaveTheSourceApiAndTheLogHasNoSecret()
    {
        var logs = new LogEventCollector();
        await using var host = CreateHost(logs);
        var admin = await SignInAsync(host, RoleNames.Admin);
        var customer = await SignInAsync(host, RoleNames.Customer);

        var categoryId = await host.CreateAsync("/api/products/categories", admin, new { name = HostActions.Unique() });
        var productId = await host.CreateAsync("/api/products", admin, HostActions.NewProduct(categoryId));
        await host.CreateAsync("/api/products/stock", admin, new { productId, onHand = 5 });
        await host.CreateAsync("/api/customers", customer, HostActions.NewCustomer());
        var orderId = await host.CreateAsync("/api/orders", customer, HostActions.NewOrder(productId));
        using var order = await host.SendAsync(HttpMethod.Get, $"/api/orders/{orderId}", admin);
        using var forbidden = await host.SendAsync(HttpMethod.Get, "/api/orders", customer);
        using var broken = await host.SendAsync(HttpMethod.Get, "/api/orders", $"{admin}.broken");

        Assert.Equal((int)RequestSource.Api, (await HostActions.ReadAsync(order)).GetProperty("source").GetInt32());
        await ErrorAssert.IsErrorAsync(403, forbidden);
        await ErrorAssert.IsErrorAsync(401, broken);

        // The refused call is in the log with its source, so the log is not empty.
        Assert.Contains(logs.WithEventId(LogEventRanges.Audit + 3), entry => Equals(entry.Value("Source"), RequestSource.Api));
        Assert.DoesNotMatch(TokenPattern(), logs.Text);
        string[] secrets = [new SqlConnectionStringBuilder(database.ConnectionString).Password, HostFactory.ClientSecret, admin.Split('.')[2], customer.Split('.')[2], .. keycloak.Secrets];
        Assert.All(secrets, secret => Assert.DoesNotContain(secret, logs.Text, StringComparison.Ordinal));
    }

    /// <summary>
    /// A wrong password, the right one, then calls with the tokens. The host never sees a password, and Keycloak sees both,
    /// so both logs are searched. The host logs at its most detailed level.
    /// </summary>
    [Fact]
    public async Task ALoginLeavesNoPasswordAndNoTokenInAnyLog()
    {
        var logs = new LogEventCollector();
        await using var host = CreateHost(logs);
        var user = await keycloak.CreateUserAsync();
        var mistyped = user with { Password = $"Wrong-{Guid.NewGuid():N}" };

        using var page = await BrowserLogin.OpenLoginPageAsync(keycloak, "web", BrowserLogin.Challenge("verifier"));
        using var failed = await BrowserLogin.SendPasswordAsync(keycloak, page, mistyped);
        var answer = await BrowserLogin.SignInAsync(keycloak, "web", user);
        string[] tokens = [answer.GetProperty("access_token").GetString()!, answer.GetProperty("refresh_token").GetString()!, answer.GetProperty("id_token").GetString()!];

        // The refresh token and the id token are no access tokens: a client that sends one by mistake is refused.
        var statuses = new List<int>();
        foreach (var token in tokens)
        {
            using var response = await host.SendAsync(HttpMethod.Get, "/api/customers/me", token);
            statuses.Add((int)response.StatusCode);
        }

        // Signed in, but not registered as a customer.
        Assert.Equal([404, 401, 401], statuses);
        var keycloakLog = await keycloak.ReadLogAsync();

        // The searched logs have the events, so they are not empty.
        Assert.Matches($"type=\"LOGIN_ERROR\".*userId=\"{user.Id}\"", keycloakLog);
        Assert.Matches($"type=\"LOGIN\".*userId=\"{user.Id}\"", keycloakLog);
        Assert.Contains(logs.Entries, entry => entry.Properties.ContainsKey("UserId") && Equals(entry.Value("UserId"), user.Id));
        Assert.Equal(2, logs.WithEventId(LogEventRanges.Audit + 1).Count);

        Assert.All([logs.Text, keycloakLog], log =>
        {
            Assert.DoesNotMatch(TokenPattern(), log);
            Assert.All([user.Password, mistyped.Password, .. tokens.Select(token => token.Split('.')[2])], secret => Assert.DoesNotContain(secret, log, StringComparison.Ordinal));
        });
    }

    /// <summary>The host of these tests asks the real Keycloak for its keys, as in Docker Compose.</summary>
    private HostFactory CreateHost(LogEventCollector? logs = null) =>
        new(
            database.ConnectionString,
            [("Identity:MetadataAddress", new Uri(keycloak.Address, "realms/orderflow/.well-known/openid-configuration").ToString()),
            ("Identity:RequireHttpsMetadata", "false"),
            .. LoggingTests.Verbose])
        {
            ConfigureServices = services =>
            {
                services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Configuration = null);

                if (logs is not null)
                {
                    services.AddSingleton<ILogEventSink>(logs);
                }
            },
        };

    /// <summary>Signs in as the client that the page of Swagger names.</summary>
    private async Task<string> SignInAsync(HostFactory host, string role)
    {
        using var script = await host.SendAsync(HttpMethod.Get, "/swagger/index.js");
        var clientId = ClientPattern().Match(await script.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Groups[1].Value;

        return (await BrowserLogin.SignInAsync(keycloak, clientId, keycloak.TestUsers[role])).GetProperty("access_token").GetString()!;
    }

    [GeneratedRegex("\"clientId\":\"([^\"]+)\"")]
    private static partial Regex ClientPattern();

    /// <summary>The start of any JSON Web Token: a header and a payload.</summary>
    [GeneratedRegex(@"eyJ[\w-]+\.eyJ[\w-]+")]
    private static partial Regex TokenPattern();
}
