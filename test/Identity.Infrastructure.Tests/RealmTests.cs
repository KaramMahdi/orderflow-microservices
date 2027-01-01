using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Domain.Shared.Layer.Constants;
using Identity.Infrastructure.Tests.TestSupport;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace Identity.Infrastructure.Tests;

/// <summary>What the realm file gives: the claims of a token, and the ways to sign in that stay closed (ADR-0025).</summary>
[Collection(KeycloakGroup.Name)]
public sealed partial class RealmTests(KeycloakFixture keycloak)
{
    [Theory]
    [InlineData("web")]
    [InlineData("mobile")]
    [InlineData("api")]
    public async Task ATokenCarriesTheClientTheUserAndTheRoles(string clientId)
    {
        var user = await keycloak.CreateUserAsync();

        var claims = BrowserLogin.ReadClaims(await BrowserLogin.SignInAsync(keycloak, clientId, user));

        Assert.Equal(clientId, claims.GetProperty(ClaimNames.ClientId).GetString());
        Assert.Equal(user.Id, claims.GetProperty(ClaimNames.Subject).GetGuid());
        Assert.Equal("orderflow-api", claims.GetProperty("aud").GetString());
        Assert.Contains(RoleNames.Customer, claims.GetProperty(ClaimNames.Roles).EnumerateArray().Select(role => role.GetString()));
        Assert.Equal(300, claims.GetProperty("exp").GetInt64() - claims.GetProperty("iat").GetInt64());
    }

    /// <summary>The test users of the realm file, one for each role. Everyone is a customer too.</summary>
    [Theory]
    [InlineData(RoleNames.Admin, "web", new[] { RoleNames.Admin, RoleNames.Customer })]
    [InlineData(RoleNames.Manager, "mobile", new[] { RoleNames.Customer, RoleNames.Manager })]
    [InlineData(RoleNames.Customer, "api", new[] { RoleNames.Customer })]
    public async Task ATestUserSignsInWithTheRoleItIsNamedAfter(string role, string clientId, string[] expected)
    {
        var claims = BrowserLogin.ReadClaims(await BrowserLogin.SignInAsync(keycloak, clientId, keycloak.TestUsers[role]));

        Assert.Equal(clientId, claims.GetProperty(ClaimNames.ClientId).GetString());
        Assert.Equal(expected, claims.GetProperty(ClaimNames.Roles).EnumerateArray().Select(name => name.GetString()!).Where(RoleNames.All.Contains).Order(StringComparer.Ordinal));
    }

    /// <summary>No user enumeration: whoever guesses names learns nothing from the login page.</summary>
    [Fact]
    public async Task AWrongPasswordAnUnknownUserAndADisabledUserGetTheSameAnswer()
    {
        var user = await keycloak.CreateUserAsync();
        var disabled = await keycloak.CreateUserAsync();
        using var request = new HttpRequestMessage(HttpMethod.Put, $"admin/realms/orderflow/users/{disabled.Id}") { Content = JsonContent.Create(new { enabled = false }) };
        using var changed = await keycloak.SendAsAdminAsync(request);
        changed.EnsureSuccessStatusCode();

        var wrongPassword = await TryToSignInAsync(user with { Password = "Wrong-password-1" });
        var unknownUser = await TryToSignInAsync(user with { Name = $"user-{Guid.NewGuid():N}" });
        var disabledUser = await TryToSignInAsync(disabled with { Password = "Wrong-password-1" });

        Assert.Equal(HttpStatusCode.OK, wrongPassword.Status);
        Assert.Contains("Invalid username or password.", wrongPassword.Text, StringComparison.Ordinal);
        Assert.Equal(wrongPassword, unknownUser);
        Assert.Equal(wrongPassword, disabledUser);
    }

    /// <summary>The user stays on the page of Keycloak: the website gets no answer, and so no code that it could use.</summary>
    [Theory]
    [InlineData("en", "Invalid username or password.")]
    [InlineData("ar", "اسم المستخدم أو كلمة مرور غير صالحة.")]
    public async Task AWrongPasswordIsAnsweredInTheLanguageOfTheWebsite(string language, string message)
    {
        var user = await keycloak.CreateUserAsync();
        using var page = await BrowserLogin.OpenLoginPageAsync(keycloak, "web", BrowserLogin.Challenge("verifier"), language);

        using var answer = await BrowserLogin.SendPasswordAsync(keycloak, page, user with { Password = "Wrong-password-1" });

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Null(answer.Headers.Location);
        Assert.Contains(message, BrowserLogin.ReadVisibleText(await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)), StringComparison.Ordinal);
    }

    /// <summary>Keycloak keeps a slow hash of the password, and its Admin API never gives it out.</summary>
    [Fact]
    public async Task APasswordIsStoredAsAHash()
    {
        var user = await keycloak.CreateUserAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"admin/realms/orderflow/users/{user.Id}/credentials");
        using var response = await keycloak.SendAsAdminAsync(request);

        var answer = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var credential = Assert.Single(JsonSerializer.Deserialize<JsonElement>(answer).EnumerateArray());

        Assert.Equal("argon2", JsonSerializer.Deserialize<JsonElement>(credential.GetProperty("credentialData").GetString()!).GetProperty("algorithm").GetString());
        Assert.DoesNotContain(user.Password, answer, StringComparison.Ordinal);
        Assert.DoesNotContain("secretData", answer, StringComparison.Ordinal);
    }

    /// <summary>A token goes through many places, so it names the user by id only.</summary>
    [Fact]
    public async Task ATokenHasNoPersonalData()
    {
        var user = await keycloak.CreateUserAsync();

        var claims = BrowserLogin.ReadClaims(await BrowserLogin.SignInAsync(keycloak, "web", user)).GetRawText();

        Assert.DoesNotContain(user.Name, claims, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("web")]
    [InlineData("mobile")]
    [InlineData("api")]
    public async Task ThePasswordGrantIsClosed(string clientId)
    {
        var user = await keycloak.CreateUserAsync();

        using var response = await BrowserLogin.PostTokenAsync(keycloak, new()
        {
            ["grant_type"] = "password",
            ["client_id"] = clientId,
            ["username"] = user.Name,
            ["password"] = user.Password,
        });

        Assert.Equal((HttpStatusCode.BadRequest, "unauthorized_client"), (response.StatusCode, await ReadErrorAsync(response)));
    }

    [Fact]
    public async Task AnUnknownClientSeesNoLoginPage()
    {
        using var response = await BrowserLogin.OpenLoginPageAsync(keycloak, "unknown-app", BrowserLogin.Challenge("verifier"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("web")]
    [InlineData("mobile")]
    [InlineData("api")]
    public async Task ALoginWithoutPkceIsRefused(string clientId)
    {
        using var response = await BrowserLogin.OpenLoginPageAsync(keycloak, clientId, challenge: null);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("error=invalid_request", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
    }

    /// <summary>The user goes from the website to this page and back, so it speaks the same language (ADR-0025).</summary>
    [Theory]
    [InlineData(null, "en", "ltr", "Sign in to your account")]
    [InlineData("en", "en", "ltr", "Sign in to your account")]
    [InlineData("ar", "ar", "rtl", "تسجيل الدخول إلى حسابك")]
    public async Task TheLoginPageHasTheLanguageOfTheWebsite(string? asked, string language, string direction, string title)
    {
        using var page = await BrowserLogin.OpenLoginPageAsync(keycloak, "web", BrowserLogin.Challenge("verifier"), asked);
        var html = await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Matches($"<html[^>]* lang=\"{language}\" dir=\"{direction}\"", html);
        Assert.Contains(title, BrowserLogin.ReadVisibleText(html), StringComparison.Ordinal);
    }

    /// <summary>The colours are written twice, here and in the theme of the website: Keycloak cannot read that one.</summary>
    [Fact]
    public async Task TheLoginPageHasTheColoursOfTheWebsite()
    {
        using var page = await BrowserLogin.OpenLoginPageAsync(keycloak, "web", BrowserLogin.Challenge("verifier"));
        var address = StylesheetPattern().Match(await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Groups[1].Value;
        Assert.NotEmpty(address);

        var styles = await keycloak.Http.GetStringAsync(address, TestContext.Current.CancellationToken);
        var website = ColourPattern().Matches(string.Concat(RepositoryFiles.ReadLines("defaultColors.ts"))).ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

        Assert.Equal(["accent", "background", "error", "hero", "primary", "success", "surface", "text", "warning"], website.Keys.Order(StringComparer.Ordinal));
        Assert.All(website, colour => Assert.Contains($"--orderflow-{colour.Key}: {colour.Value};", styles, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The realm file is public: every secret and every password in it is a placeholder.</summary>
    [Fact]
    public void TheRealmFileHasNoSecretAndNoPassword()
    {
        using var realm = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "RepositoryFiles", "orderflow-realm.json")));

        var secrets = realm.RootElement.GetProperty("clients").EnumerateArray()
            .Where(client => client.TryGetProperty("secret", out _))
            .Select(client => client.GetProperty("secret").GetString());
        Assert.Equal(["${KEYCLOAK_USER_ADMIN_SECRET}"], secrets);

        var passwords = realm.RootElement.GetProperty("users").EnumerateArray()
            .Where(user => user.TryGetProperty("credentials", out _))
            .SelectMany(user => user.GetProperty("credentials").EnumerateArray())
            .Select(credential => credential.GetProperty("value").GetString());
        Assert.Equal(["${TEST_ADMIN_PASSWORD}", "${TEST_MANAGER_PASSWORD}", "${TEST_CUSTOMER_PASSWORD}"], passwords);
    }

    /// <summary>The status and the visible text of the page that answers a failed login.</summary>
    private async Task<(HttpStatusCode Status, string Text)> TryToSignInAsync(TestUser user)
    {
        using var page = await BrowserLogin.OpenLoginPageAsync(keycloak, "web", BrowserLogin.Challenge("verifier"));
        using var answer = await BrowserLogin.SendPasswordAsync(keycloak, page, user);

        return (answer.StatusCode, BrowserLogin.ReadVisibleText(await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("error").GetString();

    [GeneratedRegex("href=\"([^\"]+/css/orderflow\\.css)\"")]
    private static partial Regex StylesheetPattern();

    [GeneratedRegex("(\\w+): '(#[0-9A-Fa-f]{6})'")]
    private static partial Regex ColourPattern();
}
