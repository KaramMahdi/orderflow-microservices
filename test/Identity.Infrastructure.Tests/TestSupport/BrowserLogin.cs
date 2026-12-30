using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Identity.Infrastructure.Tests.TestSupport;

/// <summary>Signs a user in as a browser does: the login page of Keycloak, the code, then the tokens (Authorization Code with PKCE).</summary>
internal static partial class BrowserLogin
{
    private const string Realm = "realms/orderflow/protocol/openid-connect";

    /// <summary>Returns the answer of the token endpoint.</summary>
    public static async Task<JsonElement> SignInAsync(KeycloakFixture keycloak, string clientId, TestUser user)
    {
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        using var page = await OpenLoginPageAsync(keycloak, clientId, Challenge(verifier));
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        using var answer = await SendPasswordAsync(keycloak, page, user);
        Assert.Equal(HttpStatusCode.Redirect, answer.StatusCode);
        var location = answer.Headers.Location!.OriginalString;
        Assert.StartsWith(KeycloakFixture.RedirectUris[clientId], location, StringComparison.Ordinal);

        using var tokens = await PostTokenAsync(keycloak, new()
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["redirect_uri"] = KeycloakFixture.RedirectUris[clientId],
            ["code"] = Uri.UnescapeDataString(CodePattern().Match(location).Groups[1].Value),
            ["code_verifier"] = verifier,
        });
        tokens.EnsureSuccessStatusCode();

        return await tokens.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    /// <summary>Opens the login page. Without a challenge the request has no PKCE. The website sends its language along.</summary>
    public static Task<HttpResponseMessage> OpenLoginPageAsync(KeycloakFixture keycloak, string clientId, string? challenge, string? language = null)
    {
        var redirectUri = KeycloakFixture.RedirectUris.GetValueOrDefault(clientId, KeycloakFixture.RedirectUris["web"]);
        var pkce = challenge is null ? string.Empty : $"&code_challenge={challenge}&code_challenge_method=S256";
        var locale = language is null ? string.Empty : $"&ui_locales={language}";

        return keycloak.Http.GetAsync(
            $"{Realm}/auth?client_id={clientId}&response_type=code&scope=openid&redirect_uri={Uri.EscapeDataString(redirectUri)}{pkce}{locale}",
            TestContext.Current.CancellationToken);
    }

    /// <summary>Fills in the form of the login page.</summary>
    public static async Task<HttpResponseMessage> SendPasswordAsync(KeycloakFixture keycloak, HttpResponseMessage page, TestUser user)
    {
        var html = await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, WebUtility.HtmlDecode(FormPattern().Match(html).Groups[1].Value))
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = user.Name, ["password"] = user.Password }),
        };
        request.Headers.Add("Cookie", string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])));

        return await keycloak.Http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<HttpResponseMessage> PostTokenAsync(KeycloakFixture keycloak, Dictionary<string, string> form)
    {
        using var content = new FormUrlEncodedContent(form);

        return await keycloak.Http.PostAsync($"{Realm}/token", content, TestContext.Current.CancellationToken);
    }

    /// <summary>The claims inside an access token, without checking it.</summary>
    public static JsonElement ReadClaims(JsonElement tokens)
    {
        var payload = tokens.GetProperty("access_token").GetString()!.Split('.')[1].Replace('-', '+').Replace('_', '/');

        return JsonSerializer.Deserialize<JsonElement>(Convert.FromBase64String(payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=')));
    }

    /// <summary>The text of a page without its scripts and tags, so without the ids of the login session.</summary>
    public static string ReadVisibleText(string html) =>
        WebUtility.HtmlDecode(SpacePattern().Replace(TagPattern().Replace(ScriptPattern().Replace(html, " "), " "), " ")).Trim();

    public static string Challenge(string verifier) => Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    private static string Base64Url(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    [GeneratedRegex("""<form[^>]*action="([^"]+)""")]
    private static partial Regex FormPattern();

    [GeneratedRegex("<(script|style).*?</\\1\\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex ScriptPattern();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagPattern();

    [GeneratedRegex("\\s+")]
    private static partial Regex SpacePattern();

    [GeneratedRegex("[?&]code=([^&]+)")]
    private static partial Regex CodePattern();
}
