using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Domain.Shared.Layer.Constants;
using Identity.Infrastructure.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using OrderFlow.Application.Identity;
using Shared.AspNetCore.Authentication;

namespace Identity.Infrastructure.Tests;

/// <summary>A host with the registration of the real one accepts or rejects tokens that a real Keycloak issued.</summary>
[Collection(KeycloakGroup.Name)]
public sealed class HostAuthenticationTests(KeycloakFixture keycloak)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TheUserAndTheRolesComeFromTheToken()
    {
        await using var host = await TestHost.StartAsync(keycloak);
        var user = await keycloak.CreateUserAsync();
        var token = await SignInAsync("mobile", user);

        using var response = await TestHost.GetAsync(host, "/me", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal(user.Id, me.GetProperty("id").GetGuid());
        Assert.Equal("mobile", me.GetProperty("client").GetString());
    }

    /// <summary>The access matrix: what a customer, a manager and an administrator may do.</summary>
    [Theory]
    [InlineData(null, new[] { PolicyNames.CustomersOwn, PolicyNames.OrdersOwn, PolicyNames.PaymentsOwn, PolicyNames.NotificationsOwn })]
    [InlineData(RoleNames.Manager, new[] { PolicyNames.CustomersOwn, PolicyNames.OrdersOwn, PolicyNames.PaymentsOwn, PolicyNames.NotificationsOwn, PolicyNames.ProductsManage, PolicyNames.CustomersRead, PolicyNames.OrdersManage, PolicyNames.PaymentsRead, PolicyNames.FilesUpload, PolicyNames.FilesRead })]
    [InlineData(RoleNames.Admin, new[] { PolicyNames.CustomersOwn, PolicyNames.OrdersOwn, PolicyNames.PaymentsOwn, PolicyNames.NotificationsOwn, PolicyNames.ProductsManage, PolicyNames.CustomersRead, PolicyNames.OrdersManage, PolicyNames.PaymentsRead, PolicyNames.FilesUpload, PolicyNames.FilesRead, PolicyNames.UsersManage })]
    public async Task ARoleOpensItsPoliciesOnly(string? role, string[] expected)
    {
        await using var host = await TestHost.StartAsync(keycloak);
        var user = await keycloak.CreateUserAsync();

        if (role is not null)
        {
            await host.Services.GetRequiredService<IUserDirectory>().AssignRoleAsync(user.Id, role, Cancellation);
        }

        var token = await SignInAsync("web", user);
        var open = new List<string>();

        foreach (var policy in AuthorizationPolicies.Roles.Keys)
        {
            using var response = await TestHost.GetAsync(host, $"/{policy}", token);
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Forbidden });

            if (response.StatusCode == HttpStatusCode.OK)
            {
                open.Add(policy);
            }
        }

        Assert.Equal(expected.Order(), open.Order());
    }

    [Fact]
    public async Task ACallWithoutATokenIsRejected()
    {
        await using var host = await TestHost.StartAsync(keycloak);

        using var response = await TestHost.GetAsync(host, "/me", token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>An endpoint whose attribute was forgotten is closed, and any signed-in user may call it. An unknown address stays a 404.</summary>
    [Fact]
    public async Task AnEndpointWithoutAnAttributeNeedsAToken()
    {
        await using var host = await TestHost.StartAsync(keycloak);

        using var anonymous = await TestHost.GetAsync(host, "/without-attribute", token: null);
        using var signedIn = await TestHost.GetAsync(host, "/without-attribute", await SignInAsync("web", keycloak.TestUsers[RoleNames.Customer]));
        using var unknown = await TestHost.GetAsync(host, "/nothing-here", token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }
    /// <summary>A customer who writes the role Admin into the own token gains nothing.</summary>
    [Fact]
    public async Task ATamperedTokenIsRejected()
    {
        await using var host = await TestHost.StartAsync(keycloak);
        var parts = (await SignInAsync("web", keycloak.TestUsers[RoleNames.Customer])).Split('.');
        var claims = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!;
        claims[ClaimNames.Roles] = new JsonArray(RoleNames.Admin);
        var payload = Base64UrlEncoder.Encode(claims.ToJsonString());
        var unsignedHeader = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");

        using var changedClaims = await TestHost.GetAsync(host, "/me", $"{parts[0]}.{payload}.{parts[2]}");
        using var changedSignature = await TestHost.GetAsync(host, "/me", $"{parts[0]}.{parts[1]}.{new string([.. parts[2].Reverse()])}");
        using var unsigned = await TestHost.GetAsync(host, "/me", $"{unsignedHeader}.{payload}.");
        using var untouched = await TestHost.GetAsync(host, "/me", string.Join('.', parts));

        AssertRejected(changedClaims, "signature");
        AssertRejected(changedSignature, "signature");
        AssertRejected(unsigned, "signature");
        Assert.Equal(HttpStatusCode.OK, untouched.StatusCode);
    }

    /// <summary>The second host accepts the same token, because it allows five minutes of clock difference: only the time is wrong.</summary>
    [Fact]
    public async Task AnExpiredTokenIsRejected()
    {
        await using var strict = await TestHost.StartAsync(keycloak, ("Identity:ClockSkew", "00:00:00"));
        await using var tolerant = await TestHost.StartAsync(keycloak, ("Identity:ClockSkew", "00:05:00"));
        await keycloak.SetTokenLifetimeAsync(2);
        string token;

        try
        {
            token = await SignInAsync("web", keycloak.TestUsers[RoleNames.Customer]);
        }
        finally
        {
            await keycloak.SetTokenLifetimeAsync(300);
        }

        await Task.Delay(TimeSpan.FromSeconds(4), Cancellation);
        using var rejected = await TestHost.GetAsync(strict, "/me", token);
        using var accepted = await TestHost.GetAsync(tolerant, "/me", token);

        AssertRejected(rejected, "The token expired");
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    /// <summary>
    /// The test container names itself after the address it is called at. This host reads the same keys at the other
    /// name of this machine, so the issuer is the only thing that is wrong.
    /// </summary>
    [Fact]
    public async Task ATokenOfAnotherIssuerIsRejected()
    {
        var otherName = keycloak.Address.Host == "localhost" ? "127.0.0.1" : "localhost";
        var metadata = new UriBuilder(keycloak.Address) { Host = otherName, Path = "realms/orderflow/.well-known/openid-configuration" }.Uri;
        await using var host = await TestHost.StartAsync(keycloak, ("Identity:MetadataAddress", metadata.ToString()));

        using var response = await TestHost.GetAsync(host, "/me", await SignInAsync("web", keycloak.TestUsers[RoleNames.Customer]));

        AssertRejected(response, "The issuer");
    }

    /// <summary>The token is valid and the client is not in the options any more.</summary>
    [Fact]
    public async Task ATokenOfAClientThatIsNotAllowedIsRejected()
    {
        await using var host = await TestHost.StartAsync(keycloak, ("Identity:Clients:Web", "another-app"));
        var user = await keycloak.CreateUserAsync();

        using var refused = await TestHost.GetAsync(host, "/me", await SignInAsync("web", user));
        using var allowed = await TestHost.GetAsync(host, "/me", await SignInAsync("mobile", user));

        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task ATokenForAnotherApiIsRejected()
    {
        await using var host = await TestHost.StartAsync(keycloak, ("Identity:Audience", "another-api"));

        using var response = await TestHost.GetAsync(host, "/me", await SignInAsync("web", await keycloak.CreateUserAsync()));

        AssertRejected(response, "The audience");
    }

    /// <summary>Checks the reason too: a token refused for another reason would prove nothing.</summary>
    private static void AssertRejected(HttpResponseMessage response, string reason)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(reason, response.Headers.WwwAuthenticate.ToString(), StringComparison.Ordinal);
    }

    private async Task<string> SignInAsync(string clientId, TestUser user) =>
        (await BrowserLogin.SignInAsync(keycloak, clientId, user)).GetProperty("access_token").GetString()!;
}
