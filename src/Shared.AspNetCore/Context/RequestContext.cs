using System.Security.Claims;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Shared.AspNetCore.Authentication;

namespace Shared.AspNetCore.Context;

/// <summary>
/// The request context of the current scope (ADR-0013). <see cref="RequestContextMiddleware"/> fills it. In a scope
/// without a request there is no user, the source is Unknown and the language is the default.
/// </summary>
/// <param name="identityOptions">The client id of each source.</param>
internal sealed class RequestContext(IOptions<IdentityOptions> identityOptions) : IRequestContext
{
    private HttpContext? _httpContext;
    private ClaimsPrincipal? _lastUser;

    /// <inheritdoc />
    public string CorrelationId { get; private set; } = Guid.CreateVersion7().ToString();

    // Read when asked: the user is known only after the authentication, and this context is filled before it.

    /// <inheritdoc />
    public Guid? UserId => Guid.TryParse(FindClaim(ClaimNames.Subject), out var userId) ? userId : null;

    /// <inheritdoc />
    public RequestSource Source => identityOptions.Value.GetSource(FindClaim(ClaimNames.ClientId));

    /// <inheritdoc />
    public string? ClientVersion { get; private set; }

    /// <inheritdoc />
    public string Language { get; private set; } = Languages.Default;

    /// <inheritdoc />
    public bool IsInRole(string role) => User?.IsInRole(role) == true;

    /// <summary>Fills the context from a request.</summary>
    /// <param name="httpContext">The request.</param>
    public void Fill(HttpContext httpContext)
    {
        var headers = httpContext.Request.Headers;

        _httpContext = httpContext;
        CorrelationId = CorrelationIdReader.Read(headers[ApiHeaders.CorrelationId]) ?? CorrelationId;
        ClientVersion = headers.TryGetValue(ApiHeaders.ClientVersion, out var version) ? version.ToString() : null;
        Language = RequestLanguage.Read(httpContext.Request);
    }

    /// <summary>
    /// Lets go of the request at its end and keeps the user. Work that is still running can write to the log, and ASP.NET
    /// Core gives the same HttpContext to the next request, with another user.
    /// </summary>
    public void Release()
    {
        _lastUser = _httpContext?.User;
        _httpContext = null;
    }

    private ClaimsPrincipal? User => _httpContext?.User ?? _lastUser;

    private string? FindClaim(string name) => User?.FindFirst(name)?.Value;
}
