using System.Net.Http.Json;
using Identity.Infrastructure.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Keycloak;

/// <summary>
/// Gets the access token of the service account (client credentials) and keeps it until shortly before it
/// expires. A singleton, so all requests share one token.
/// </summary>
/// <param name="httpClientFactory">Creates the client of the token endpoint.</param>
/// <param name="options">The service account.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
internal sealed class KeycloakAdminTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<KeycloakAdminOptions> options,
    TimeProvider timeProvider,
    ILogger<KeycloakAdminTokenProvider> logger) : IDisposable
{
    /// <summary>The name of the HTTP client that has no token yet.</summary>
    public const string HttpClientName = "KeycloakToken";

    // A token this close to its end could expire on the way.
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _refreshLock = new(initialCount: 1, maxCount: 1);
    private volatile CachedToken? _token;

    /// <summary>Returns a valid access token.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<string> GetAsync(CancellationToken cancellationToken)
    {
        if (_token is { } cached && IsValid(cached))
        {
            return cached.Value;
        }

        await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            // Another request may have refreshed it while this one waited.
            if (_token is not { } current || !IsValid(current))
            {
                current = await RequestAsync(cancellationToken).ConfigureAwait(false);
                _token = current;
            }

            return current.Value;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public void Dispose() => _refreshLock.Dispose();

    private bool IsValid(CachedToken token) => timeProvider.GetUtcNow() < token.RefreshAt;

    private async Task<CachedToken> RequestAsync(CancellationToken cancellationToken)
    {
        var account = options.Value;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            [OAuthParameters.GrantType] = OAuthParameters.ClientCredentials,
            [OAuthParameters.ClientId] = account.ClientId,
            [OAuthParameters.ClientSecret] = account.ClientSecret,
        });

        using var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.PostAsync(KeycloakPaths.Token(account.Realm), content, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<KeycloakToken>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Keycloak answered the token request without a token.");
        logger.ServiceAccountTokenReceived(token.ExpiresInSeconds);

        return new CachedToken(token.AccessToken, timeProvider.GetUtcNow().AddSeconds(token.ExpiresInSeconds) - ExpiryMargin);
    }

    private sealed record CachedToken(string Value, DateTimeOffset RefreshAt);
}
