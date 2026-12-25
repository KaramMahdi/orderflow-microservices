using System.Net.Http.Headers;

namespace Identity.Infrastructure.Keycloak;

/// <summary>Adds the token of the service account to every call of the Admin API.</summary>
/// <param name="tokenProvider">The token.</param>
internal sealed class KeycloakAdminTokenHandler(KeycloakAdminTokenProvider tokenProvider) : DelegatingHandler
{
    private const string Scheme = "Bearer";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue(Scheme, await tokenProvider.GetAsync(cancellationToken).ConfigureAwait(false));

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
