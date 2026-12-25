using System.Text.RegularExpressions;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Identity.Infrastructure.Tests.TestSupport;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;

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
        using var logs = new LogCollector();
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
        Assert.Matches("failed with 403 .* source Api", logs.Text);
        Assert.DoesNotMatch(TokenPattern(), logs.Text);
        string[] secrets = [new SqlConnectionStringBuilder(database.ConnectionString).Password, HostFactory.ClientSecret, admin.Split('.')[2], customer.Split('.')[2], .. keycloak.Secrets];
        Assert.All(secrets, secret => Assert.DoesNotContain(secret, logs.Text, StringComparison.Ordinal));
    }

    /// <summary>The host of these tests asks the real Keycloak for its keys, as in Docker Compose.</summary>
    private HostFactory CreateHost(LogCollector? logs = null) =>
        new(
            database.ConnectionString,
            ("Identity:MetadataAddress", new Uri(keycloak.Address, "realms/orderflow/.well-known/openid-configuration").ToString()),
            ("Identity:RequireHttpsMetadata", "false"))
        {
            ConfigureServices = services =>
            {
                services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Configuration = null);

                if (logs is not null)
                {
                    services.AddLogging(logging => logging.AddProvider(logs).AddFilter<LogCollector>(category: null, LogLevel.Trace));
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
