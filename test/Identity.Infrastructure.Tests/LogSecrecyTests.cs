using System.Net;
using System.Text.RegularExpressions;
using Domain.Shared.Layer.Constants;
using Identity.Infrastructure.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Identity;

namespace Identity.Infrastructure.Tests;

/// <summary>No password, secret or token reaches a log, even at the most detailed level (golden rule 9).</summary>
[Collection(KeycloakGroup.Name)]
public sealed partial class LogSecrecyTests(KeycloakFixture keycloak)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TheHostLogsNoTokenAndNoSecret()
    {
        using var logs = new LogCollector();
        await using var host = await TestHost.StartAsync(keycloak, logs);
        await using var strict = await TestHost.StartAsync(keycloak, logs, ("Identity:Audience", "another-api"));
        var user = await keycloak.CreateUserAsync();
        var directory = host.Services.GetRequiredService<IUserDirectory>();

        // The calls of the service account, then a token that is accepted and the ones that are rejected.
        await directory.AssignRoleAsync(user.Id, RoleNames.Manager, Cancellation);
        await directory.DisableAsync((await keycloak.CreateUserAsync()).Id, Cancellation);
        var tokens = await BrowserLogin.SignInAsync(keycloak, "web", user);
        var token = tokens.GetProperty("access_token").GetString()!;
        using var accepted = await TestHost.GetAsync(host, "/me", token);
        using var forbidden = await TestHost.GetAsync(host, $"/{PolicyNames.UsersManage}", token);
        using var wrongAudience = await TestHost.GetAsync(strict, "/me", token);
        using var changed = await TestHost.GetAsync(host, "/me", $"{token[..^20]}AAAAAAAAAAAAAAAAAAAA");
        using var broken = await TestHost.GetAsync(host, "/me", $"{token}.broken");

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized],
            new[] { accepted, forbidden, wrongAudience, changed, broken }.Select(response => response.StatusCode));

        // The log is not empty: it has the rejection, and the headers of the calls to Keycloak.
        Assert.Contains("Bearer was not authenticated", logs.Text, StringComparison.Ordinal);
        Assert.Contains("Authorization", logs.Text, StringComparison.Ordinal);
        Assert.Contains("New access token for the service account", logs.Text, StringComparison.Ordinal);
        AssertNothingSecret(logs.Text, user);
        Assert.DoesNotContain(token.Split('.')[2], logs.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KeycloakLogsNoPasswordAndNoToken()
    {
        var user = await keycloak.CreateUserAsync();
        var wrong = user with { Password = $"Wrong-{Guid.NewGuid():N}" };
        await BrowserLogin.SignInAsync(keycloak, "web", user);
        using var page = await BrowserLogin.OpenLoginPageAsync(keycloak, "web", BrowserLogin.Challenge("verifier"));
        using var refused = await BrowserLogin.SendPasswordAsync(keycloak, page, wrong);

        var log = await keycloak.ReadLogAsync();

        // Both logins are there, with the id of the user (ADR-0025).
        Assert.Matches($"type=\"LOGIN\".*userId=\"{user.Id}\"", log);
        Assert.Matches($"type=\"LOGIN_ERROR\".*userId=\"{user.Id}\"", log);
        AssertNothingSecret(log, user);
        Assert.DoesNotContain(wrong.Password, log, StringComparison.Ordinal);
    }

    private void AssertNothingSecret(string log, TestUser user)
    {
        Assert.All([user.Password, .. keycloak.Secrets], secret => Assert.DoesNotContain(secret, log, StringComparison.Ordinal));
        Assert.DoesNotMatch(TokenPattern(), log);
    }

    /// <summary>The start of any JSON Web Token: a header and a payload.</summary>
    [GeneratedRegex(@"eyJ[\w-]+\.eyJ[\w-]+")]
    private static partial Regex TokenPattern();
}
