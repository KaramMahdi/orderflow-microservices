using System.Net;
using System.Text;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.HttpApi.Host.Tests.TestSupport;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>What a browser sees when a page of another origin calls the real host (ADR-0035). None of it needs a database.</summary>
[Collection(AloneGroup.Name)]
public sealed class CorsTests : IAsyncDisposable
{
    private const string ConnectionString = "Server=127.0.0.1,1;User Id=none;Password=none;Connect Timeout=1";
    private const string OtherOrigin = "http://localhost:5174";

    // Written here again on purpose: a page reads no other header of an answer.
    private static readonly string[] ExposedHeaders = ["Content-Disposition", "Location", "Retry-After", "X-Correlation-ID"];

    private readonly HostFactory _host = NewHost();

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>The preflight has no token. The authorization would answer 401.</summary>
    [Theory]
    [InlineData("GET", "/api/orders/mine")]
    [InlineData("POST", "/api/orders")]
    [InlineData("PUT", "/api/products/0197a000-0000-7000-8000-000000000000/name")]
    [InlineData("DELETE", "/api/users/0197a000-0000-7000-8000-000000000000/roles/Admin")]
    public async Task ThePreflightOfTheWebsiteIsAnsweredWithoutAToken(string method, string path)
    {
        using var response = await PreflightAsync(HostFactory.WebsiteOrigin, method, path);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([HostFactory.WebsiteOrigin], Header(response, "Access-Control-Allow-Origin"));
        Assert.Contains(method, Header(response, "Access-Control-Allow-Methods"));
        Assert.Equal(
            ["Accept-Language", "Authorization", "Content-Type", "X-Client-Version", "X-Correlation-ID"],
            Header(response, "Access-Control-Allow-Headers").Order(StringComparer.Ordinal));
    }

    /// <summary>The document needs no database, so it is the success of this test.</summary>
    [Fact]
    public async Task ASuccessHasTheHeadersOnlyForTheWebsite()
    {
        using var website = await GetAsync(HostFactory.WebsiteOrigin, "/openapi/v1.json");
        using var other = await GetAsync(OtherOrigin, "/openapi/v1.json");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (website.StatusCode, other.StatusCode));
        Assert.Equal([HostFactory.WebsiteOrigin], Header(website, "Access-Control-Allow-Origin"));
        Assert.Equal(ExposedHeaders, Header(website, "Access-Control-Expose-Headers").Order(StringComparer.Ordinal));
        Assert.Single(Header(website, "X-Correlation-ID"));
        Assert.DoesNotContain(other.Headers, header => header.Key.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The token travels in a header, so no cookie is allowed (ADR-0034).</summary>
    [Fact]
    public async Task CookiesAreNotAllowed()
    {
        using var response = await PreflightAsync(HostFactory.WebsiteOrigin, "GET", "/api/orders/mine");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Theory]
    [InlineData(OtherOrigin)]
    [InlineData("https://localhost:5173")]
    [InlineData("null")]
    public async Task AnotherOriginIsRefused(string origin)
    {
        using var preflight = await PreflightAsync(origin, "GET", "/api/orders/mine");
        using var request = await GetAsync(origin, "/api/orders/mine");

        Assert.False(preflight.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(request.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task TheOriginsComeFromTheSettings()
    {
        await using var host = NewHost(("Cors:AllowedOrigins:0", "https://shop.example"), ("Cors:AllowedOrigins:1", OtherOrigin));

        using var first = await GetAsync("https://shop.example", "/api/orders/mine", host: host);
        using var second = await GetAsync(OtherOrigin, "/api/orders/mine", host: host);
        using var former = await GetAsync(HostFactory.WebsiteOrigin, "/api/orders/mine", host: host);

        Assert.Equal(["https://shop.example"], Header(first, "Access-Control-Allow-Origin"));
        Assert.Equal([OtherOrigin], Header(second, "Access-Control-Allow-Origin"));
        Assert.False(former.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task TheMethodsAndTheHeadersComeFromTheSettings()
    {
        await using var host = NewHost(("Cors:AllowedMethods:0", "PATCH"), ("Cors:AllowedHeaders:0", "X-Other"));

        using var response = await PreflightAsync(HostFactory.WebsiteOrigin, "PATCH", "/api/orders", host);

        Assert.Contains("PATCH", Header(response, "Access-Control-Allow-Methods"));
        Assert.Contains("X-Other", Header(response, "Access-Control-Allow-Headers"));
    }

    /// <summary>Without these headers the page sees a network error instead of our ErrorDto. The error handler clears what was set before it.</summary>
    [Theory]
    [InlineData("/api/orders/mine", null, 401)]
    [InlineData("/api/users", RoleNames.Customer, 403)]
    [InlineData("/api/unknown", null, 404)]
    [InlineData("/api/products?pageNumber=0", null, 422)]
    [InlineData("/api/customers", RoleNames.Admin, 500)]
    public async Task AnErrorHasTheHeadersToo(string path, string? role, int status)
    {
        var token = role is null ? null : TestTokens.Create(Guid.NewGuid(), "web", role);

        using var response = await GetAsync(HostFactory.WebsiteOrigin, path, token);

        await ErrorAssert.IsErrorAsync(status, response);
        Assert.Equal([HostFactory.WebsiteOrigin], Header(response, "Access-Control-Allow-Origin"));
        Assert.Equal(ExposedHeaders, Header(response, "Access-Control-Expose-Headers").Order(StringComparer.Ordinal));
    }

    /// <summary>The limiter counts before the body is read, so no order is needed. Without the header the website could not count down.</summary>
    [Fact]
    public async Task ARefusedOrderHasTheHeadersTooAndThePreflightUsesNoPermit()
    {
        var token = TestTokens.Create(Guid.NewGuid(), "web", RoleNames.Customer);
        using var preflight = await PreflightAsync(HostFactory.WebsiteOrigin, "POST", "/api/orders");

        using var first = await OrderNothingAsync(token);
        using var second = await OrderNothingAsync(token);

        Assert.NotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        await ErrorAssert.IsErrorAsync(429, second);
        Assert.NotNull(second.Headers.RetryAfter);
        Assert.Equal([HostFactory.WebsiteOrigin], Header(second, "Access-Control-Allow-Origin"));
        Assert.Equal(ExposedHeaders, Header(second, "Access-Control-Expose-Headers").Order(StringComparer.Ordinal));
    }

    /// <summary>A browser compares the text of an origin. A value that can never match must stop the start, not every call of the website.</summary>
    [Theory]
    [InlineData("Cors:AllowedOrigins:0", "*")]
    [InlineData("Cors:AllowedOrigins:0", "")]
    [InlineData("Cors:AllowedOrigins:0", "localhost:5173")]
    [InlineData("Cors:AllowedOrigins:0", "http://localhost:5173/")]
    [InlineData("Cors:AllowedOrigins:0", "http://localhost:5173/callback")]
    [InlineData("Cors:AllowedOrigins:0", "https://*.example.com")]
    [InlineData("Cors:AllowedOrigins:0", "ftp://localhost")]
    [InlineData("Cors:AllowedMethods:0", "*")]
    [InlineData("Cors:AllowedHeaders:0", "*")]
    [InlineData("Cors:AllowedHeaders:0", "")]
    public async Task AWrongSettingStopsTheStart(string key, string value)
    {
        await using var host = NewHost((key, value));

        Assert.Throws<OptionsValidationException>(() => host.CreateClient());
    }

    private static HostFactory NewHost(params (string Key, string? Value)[] settings) => new(ConnectionString, settings)
    {
        ConfigureServices = services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IMessageProvider, NoMessages>());
            services.Replace(ServiceDescriptor.Scoped<ICustomerAppService>(_ => throw new InvalidOperationException("Broken on purpose, for the status 500.")));
        },
    };

    private static IEnumerable<string> Header(HttpResponseMessage response, string name) =>
        response.Headers.GetValues(name).SelectMany(value => value.Split(',', StringSplitOptions.TrimEntries));

    private async Task<HttpResponseMessage> PreflightAsync(string origin, string method, string path, HostFactory? host = null)
    {
        using var client = (host ?? _host).CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        return await client.SendAsync(request, CancellationToken);
    }

    private async Task<HttpResponseMessage> GetAsync(string origin, string path, string? token = null, HostFactory? host = null)
    {
        using var client = (host ?? _host).CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Origin", origin);

        if (token is not null)
        {
            request.Headers.Add("Authorization", $"Bearer {token}");
        }

        return await client.SendAsync(request, CancellationToken);
    }

    private async Task<HttpResponseMessage> OrderNothingAsync(string token)
    {
        using var client = _host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders");
        request.Headers.Add("Origin", HostFactory.WebsiteOrigin);
        request.Headers.Add("Authorization", $"Bearer {token}");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        return await client.SendAsync(request, CancellationToken);
    }

    /// <summary>There is no database here, so the errors have an empty text at once.</summary>
    private sealed class NoMessages : IMessageProvider
    {
        public Task<string?> FindAsync(MessageKey key, string language, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }
}
