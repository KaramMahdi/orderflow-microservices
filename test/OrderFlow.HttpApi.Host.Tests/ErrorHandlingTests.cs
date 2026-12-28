using System.Net;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.HttpApi.Host.Tests.TestSupport;
using Shared.AspNetCore.Authentication;
using Shared.AspNetCore.Context;
using Shared.AspNetCore.ErrorHandling;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>The shared pieces in a small host without a database: every exception and bare status becomes an ErrorDto.</summary>
public sealed class ErrorHandlingTests
{
    private const string Secret = "Server=db;Password=secret";

    public static TheoryData<string, int> Failures => new()
    {
        { nameof(ErrorCode.Conflict), 409 },
        { nameof(ErrorCode.ValidationFailed), 422 },
        { nameof(ErrorCode.ServiceUnavailable), 503 },
        { nameof(InvalidOperationException), 500 },
        { nameof(BadHttpRequestException), 400 },
        { nameof(HttpRequestException), 503 },
        { "KeycloakRefused", 500 },
        { "KeycloakFailed", 503 },
        { nameof(TimeoutException), 503 },
        { "Mapped", 409 },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task EveryExceptionBecomesAnErrorDto(string failure, int status)
    {
        await using var host = await StartAsync();

        using var response = await host.GetTestClient().GetAsync($"/throw/{failure}", TestContext.Current.CancellationToken);

        var message = await ErrorAssert.IsErrorAsync(status, response);
        Assert.Equal($"{(ErrorCode)status}.en", message);
        Assert.DoesNotContain(Secret, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/nothing-here", 404)]
    [InlineData("/signed-in", 401)]
    [InlineData("/without-attribute", 401)]
    [InlineData("/status/403", 403)]
    [InlineData("/status/404", 404)]
    [InlineData("/status/405", 405)]
    [InlineData("/status/415", 415)]
    [InlineData("/status/429", 429)]
    public async Task ABareStatusBecomesAnErrorDto(string path, int status)
    {
        await using var host = await StartAsync();

        using var response = await host.GetTestClient().GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal($"{(ErrorCode)status}.en", await ErrorAssert.IsErrorAsync(status, response));
    }

    /// <summary>The routing answers these before any endpoint runs. The fallback policy must not turn them into a 401.</summary>
    [Fact]
    public async Task AWrongMethodAndAWrongFormatAreErrorsForEverybody()
    {
        await using var host = await StartAsync();
        using var text = new StringContent("text");

        using var method = await host.GetTestClient().PostAsync("/ok", content: null, TestContext.Current.CancellationToken);
        using var format = await host.GetTestClient().PostAsync("/json", text, TestContext.Current.CancellationToken);

        Assert.Equal("MethodNotAllowed.en", await ErrorAssert.IsErrorAsync(405, method));
        Assert.Equal("GET", Assert.Single(method.Content.Headers.Allow));
        Assert.Equal("UnsupportedMediaType.en", await ErrorAssert.IsErrorAsync(415, format));
    }

    /// <summary>ADR-0021 fixes the list of codes.</summary>
    [Fact]
    public async Task AStatusThatIsNoErrorCodeKeepsItsEmptyBody()
    {
        await using var host = await StartAsync();

        using var response = await host.GetTestClient().GetAsync("/status/410", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(null, "en")]
    [InlineData("ar", "ar")]
    [InlineData("AR-jo", "ar")]
    [InlineData("fr", "en")]
    [InlineData("fr, ar;q=0.5", "ar")]
    [InlineData("ar;q=0.3, en;q=0.9", "en")]
    [InlineData("en;q=0, ar;q=0.1", "ar")]
    [InlineData("*", "en")]
    [InlineData(";;;", "en")]
    public async Task TheLanguageComesFromTheHeader(string? header, string expected)
    {
        await using var host = await StartAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/nothing-here");

        if (header is not null)
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", header);
        }

        using var response = await host.GetTestClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal($"NotFound.{expected}", await ErrorAssert.IsErrorAsync(404, response));
    }

    /// <summary>The header is in every response, also in an error, whose handler clears the headers.</summary>
    [Theory]
    [InlineData("/ok")]
    [InlineData("/throw/InvalidOperationException")]
    [InlineData("/nothing-here")]
    public async Task TheCorrelationIdOfTheClientComesBack(string path)
    {
        await using var host = await StartAsync();

        Assert.Equal("mobile-42 / any text", await SendCorrelationIdAsync(host, path, "mobile-42 / any text"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("طلب")]
    public async Task WithoutAUsableCorrelationIdANewOneIsGiven(string? sent)
    {
        await using var host = await StartAsync();

        Assert.True(Guid.TryParse(await SendCorrelationIdAsync(host, "/ok", sent), out _));
        Assert.NotEqual(await SendCorrelationIdAsync(host, "/ok", sent), await SendCorrelationIdAsync(host, "/ok", sent));
    }

    private static async Task<string> SendCorrelationIdAsync(WebApplication host, string path, string? correlationId)
    {
        var context = await host.GetTestServer().SendAsync(
            request =>
            {
                request.Request.Path = path;

                if (correlationId is not null)
                {
                    request.Request.Headers["X-Correlation-ID"] = correlationId;
                }
            },
            TestContext.Current.CancellationToken);

        return Assert.Single(context.Response.Headers["X-Correlation-ID"])!;
    }

    private static async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ErrorHandling:MessageCacheSize"] = "100",
            ["ErrorHandling:MessageLoadTimeout"] = "00:00:02",
            ["Identity:MetadataAddress"] = "https://keycloak.test/metadata",
            ["Identity:Audience"] = "orderflow-api",
            ["Identity:Clients:Web"] = "web",
            ["Identity:Clients:Mobile"] = "mobile",
            ["Identity:Clients:Api"] = "api",
        });
        builder.Services.AddRequestContext();
        builder.Services.AddSharedErrorHandling(builder.Configuration);
        builder.Services.AddOrderFlowAuthentication(builder.Configuration);
        builder.Services.AddSingleton<IMessageProvider, EchoMessageProvider>();
        builder.Services.AddSingleton<IExceptionMapper, FormatExceptionMapper>();

        var app = builder.Build();
        app.UseRequestContext();
        app.UseSharedErrorHandling();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/ok", () => "ok").AllowAnonymous();
        app.MapGet("/without-attribute", () => "ok");
        app.MapPost("/json", () => "ok").Accepts<string>("application/json").AllowAnonymous();
        app.MapGet("/signed-in", [Authorize] () => "ok");
        app.MapGet("/status/{status:int}", (int status) => Results.StatusCode(status)).AllowAnonymous();
        app.MapGet("/throw/{failure}", (string failure) => Throw(failure)).AllowAnonymous();
        await app.StartAsync(TestContext.Current.CancellationToken);

        return app;
    }

    private static string Throw(string failure) => throw (failure switch
    {
        nameof(BadHttpRequestException) => new BadHttpRequestException(Secret),
        nameof(HttpRequestException) => new HttpRequestException(Secret),
        "KeycloakRefused" => new HttpRequestException(Secret, inner: null, HttpStatusCode.Forbidden),
        "KeycloakFailed" => new HttpRequestException(Secret, inner: null, HttpStatusCode.BadGateway),
        nameof(TimeoutException) => new TaskCanceledException(Secret, new TimeoutException()),
        "Mapped" => new FormatException(Secret),
        _ when Enum.TryParse<ErrorCode>(failure, out var code) => new ErrorException(code, CommonMessageKeys.ForCode(code)),
        _ => new InvalidOperationException(Secret),
    });

    /// <summary>Answers with the name of the key and the language, so a test sees which text was asked for.</summary>
    private sealed class EchoMessageProvider : IMessageProvider
    {
        public Task<string?> FindAsync(MessageKey key, string language, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>($"{key.Name}.{language}");
    }

    private sealed class FormatExceptionMapper : IExceptionMapper
    {
        public ErrorException? Map(Exception exception) =>
            exception is FormatException ? new ErrorException(ErrorCode.Conflict, CommonMessageKeys.Conflict) : null;
    }
}
