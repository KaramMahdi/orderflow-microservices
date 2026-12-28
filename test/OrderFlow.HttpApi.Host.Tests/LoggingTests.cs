using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Identity;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;
using Serilog.Core;
using Serilog.Events;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>What the real host writes to its log, with the settings of its appsettings.json.</summary>
[Collection(SqlServerGroup.Name)]
public sealed partial class LoggingTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    private const string RequestLogger = "Serilog.AspNetCore.RequestLoggingMiddleware";
    private const int RequestFailed = LogEventRanges.Requests + 1;
    private const int TokenRefused = LogEventRanges.Audit + 1;
    private const int ClientRefused = LogEventRanges.Audit + 2;
    private const int PermissionDenied = LogEventRanges.Audit + 3;
    private const int RoleAssigned = LogEventRanges.Identity + 8;
    private const int RoleRemoved = LogEventRanges.Identity + 9;
    private const int RoleAlreadyAssigned = LogEventRanges.Identity + 11;
    private const int RoleNotAssigned = LogEventRanges.Identity + 12;
    private const int UserDisabled = LogEventRanges.Identity + 10;

    private readonly LogEventCollector _logs = new();

    [Fact]
    public async Task EveryLineOfARequestHasItsCorrelationIdUserAndSource()
    {
        await using var host = CreateHost();
        var productId = await host.CreateProductAsync(onHand: 5);
        var userId = Guid.NewGuid();
        var customer = TestTokens.Create(userId, "mobile", RoleNames.Customer);
        await host.CreateAsync("/api/customers", customer, HostActions.NewCustomer());

        using var response = await host.OrderAsync(customer, productId);

        var correlationId = Assert.Single(response.Headers.GetValues(ApiHeaders.CorrelationId));
        var lines = LinesOf(correlationId);

        // The start and the end of the use case, and the request itself. The SQL commands of EF Core come between them.
        Assert.Contains(lines, line => !IsOurs(line));
        Assert.Equal(
            ["OrderFlow.Application.Orders.OrderAppService", "OrderFlow.Application.Orders.OrderAppService", RequestLogger],
            lines.Where(IsOurs).Select(line => line.Category()));
        Assert.All(lines, line => Assert.Equal((userId, RequestSource.Mobile), (line.Value("UserId"), line.Value("Source"))));
    }

    /// <summary>
    /// Every line that is written while the request runs, whoever writes it: our code, EF Core, the authentication, the
    /// rate limiter or the error handler. The lines are found by their time and not by the id, so one without it fails.
    /// ASP.NET Core and EF Core also write a few lines before the first middleware and after the last one, which the
    /// levels of the host leave out: "Request starting", "Request finished" and, at Debug, the end of the connection.
    /// </summary>
    [Fact]
    public async Task NoLineOfARequestIsWithoutTheCorrelationIdOfTheAnswer()
    {
        await using var host = CreateHost(
            ("Serilog:MinimumLevel:Default", "Debug"),
            ("Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore", "Information"),
            ("Serilog:MinimumLevel:Override:Microsoft.AspNetCore.Authentication", "Debug"),
            ("Serilog:MinimumLevel:Override:Microsoft.AspNetCore.Authorization", "Debug"));
        var productId = await host.CreateProductAsync(onHand: 5);
        var customer = await host.RegisterCustomerAsync("web");
        var requests = new (int Status, HttpMethod Method, string Path, string? Token, object? Body)[]
        {
            (201, HttpMethod.Post, "/api/orders", customer, HostActions.NewOrder(productId)),
            (429, HttpMethod.Post, "/api/orders", customer, HostActions.NewOrder(productId)),
            (200, HttpMethod.Get, "/api/products/categories", null, null),
            (401, HttpMethod.Get, "/api/orders", null, null),
            (401, HttpMethod.Get, "/api/orders", "not-a-token", null),
            (403, HttpMethod.Get, "/api/orders", customer, null),
            (404, HttpMethod.Get, "/api/unknown", null, null),
            (422, HttpMethod.Post, "/api/customers", customer, new { }),
            (503, HttpMethod.Get, "/api/users", TestTokens.CreateAdmin(), null),
        };

        foreach (var request in requests)
        {
            var before = _logs.Entries.Count;
            using var response = await host.SendAsync(request.Method, request.Path, request.Token, request.Body);
            var lines = _logs.Entries.Skip(before).ToList();

            Assert.Equal(request.Status, (int)response.StatusCode);
            var correlationId = Assert.Single(response.Headers.GetValues(ApiHeaders.CorrelationId));
            Assert.Contains(lines, line => line.Category() == RequestLogger);
            Assert.All(lines, line => Assert.True(
                line.Properties.ContainsKey("CorrelationId") && Equals(line.Value("CorrelationId"), correlationId),
                $"{request.Status}: {line.Category()}: {line.RenderMessage(CultureInfo.InvariantCulture)}"));
        }
    }

    /// <summary>The next request on the same connection must not see the user of this one, and the other way round.</summary>
    [Fact]
    public async Task RequestsAtTheSameTimeKeepTheirOwnUser()
    {
        await using var host = CreateHost();
        var users = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToList();

        var responses = await Task.WhenAll(users.Select(user => host.SendAsync(HttpMethod.Get, "/api/orders", TestTokens.Create(user, "web", RoleNames.Admin))));

        foreach (var (user, response) in users.Zip(responses))
        {
            var lines = LinesOf(Assert.Single(response.Headers.GetValues(ApiHeaders.CorrelationId)));
            Assert.Equal(3, lines.Count(IsOurs));
            Assert.All(lines, line => Assert.Equal(user, line.Value("UserId")));
            response.Dispose();
        }
    }

    [Fact]
    public async Task AnAnonymousRequestHasNoUserAndTheSourceUnknown()
    {
        await using var host = CreateHost();

        using var response = await host.SendAsync(HttpMethod.Get, "/api/products/categories?pageNumber=1&note=typed-by-a-user");

        var line = Assert.Single(_logs.Entries, entry => entry.Category() == RequestLogger);
        Assert.Equal(LogEventLevel.Information, line.Level);
        Assert.Equal((null, RequestSource.Unknown), (line.Value("UserId"), line.Value("Source")));
        Assert.Equal(("GET", "/api/products/categories", 200), (line.Value("RequestMethod"), line.Value("RequestPath"), line.Value("StatusCode")));
        Assert.True((double)line.Value("Elapsed")! > 0);
        Assert.DoesNotContain("typed-by-a-user", _logs.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// An error that our code threw is a Warning below 500, without a stack trace. A bare 401 or 404 is normal traffic.
    /// The request line has the status that the client got.
    /// </summary>
    [Theory]
    [InlineData("/api/orders/mine", null, 401, LogEventLevel.Information)]
    [InlineData("/api/unknown", null, 404, LogEventLevel.Debug)]
    [InlineData("/api/orders", RoleNames.Customer, 403, LogEventLevel.Warning)]
    [InlineData("/api/products/018f0000-0000-7000-8000-000000000000", null, 404, LogEventLevel.Warning)]
    [InlineData("/api/products?pageNumber=0", null, 422, LogEventLevel.Warning)]
    [InlineData("/api/users", RoleNames.Admin, 503, LogEventLevel.Error)]
    public async Task AFailedRequestIsLoggedOnceWithItsLevel(string path, string? role, int status, LogEventLevel level)
    {
        await using var host = CreateHost(("Serilog:MinimumLevel:Default", "Debug"));
        var token = role is null ? null : TestTokens.Create(Guid.NewGuid(), "web", role);

        using var response = await host.SendAsync(HttpMethod.Get, path, token);

        await ErrorAssert.IsErrorAsync(status, response);
        var line = Assert.Single(_logs.WithEventId(RequestFailed));
        Assert.Equal((level, status), (line.Level, line.Value("StatusCode")));
        Assert.Equal(status >= 500, line.Exception is not null);
        Assert.Equal(status, Assert.Single(_logs.Entries, entry => entry.Category() == RequestLogger).Value("StatusCode"));

        if (status < 500)
        {
            Assert.DoesNotContain(_logs.Entries, entry => entry.Exception is not null || entry.Level >= LogEventLevel.Error);
        }
    }

    /// <summary>The same rule for every code that our code can throw, so also for the ones that no endpoint uses yet.</summary>
    [Fact]
    public async Task OnlyAFailureFrom500HasItsExceptionInTheLog()
    {
        var code = default(ErrorCode);
        await using var host = CreateHost(services => services.AddScoped<ICategoryAppService>(_ => throw new ErrorException(code, CommonMessageKeys.InternalServerError)));

        foreach (var next in Enum.GetValues<ErrorCode>())
        {
            code = next;
            var before = _logs.Entries.Count;
            using var response = await host.SendAsync(HttpMethod.Get, "/api/products/categories");
            var lines = _logs.Entries.Skip(before).ToList();

            await ErrorAssert.IsErrorAsync((int)code, response);
            var failure = Assert.Single(lines.Intersect(_logs.WithEventId(RequestFailed)));

            if ((int)code >= 500)
            {
                Assert.Equal(LogEventLevel.Error, failure.Level);
                Assert.Equal(code, Assert.IsType<ErrorException>(failure.Exception).Code);
                Assert.Contains("   at ", failure.Exception.ToString(), StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal(LogEventLevel.Warning, failure.Level);
                Assert.All(lines, line => Assert.Null(line.Exception));

                // Nor as the text of a property.
                Assert.All(lines, line => Assert.DoesNotContain(line.Properties, property => property.Value.ToString().Contains("   at ", StringComparison.Ordinal)));
            }
        }
    }

    [Fact]
    public async Task ADeniedPermissionIsAnAuditEvent()
    {
        await using var host = CreateHost();
        var userId = Guid.NewGuid();

        using var byPolicy = await host.SendAsync(HttpMethod.Get, "/api/orders", TestTokens.Create(userId, "web", RoleNames.Customer));

        // Our own rule, thrown by the service: administrators cannot disable themselves.
        using var byRule = await host.SendAsync(HttpMethod.Post, $"/api/users/{userId}/disable", TestTokens.Create(userId, "web", RoleNames.Admin));

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (byPolicy.StatusCode, byRule.StatusCode));
        var lines = _logs.WithEventId(PermissionDenied);
        Assert.Equal(["/api/orders", $"/api/users/{userId}/disable"], lines.Select(line => line.Value("RequestPath")));
        Assert.All(lines, line => Assert.Equal((LogCategories.Audit, LogEventLevel.Warning, userId), (line.Category(), line.Level, line.Value("UserId"))));
    }

    /// <summary>Keycloak sees only our service account, so these lines are the only trace of the administrator.</summary>
    [Fact]
    public async Task AChangeOfAUserIsAnAuditEventWithTheAdministrator()
    {
        await using var host = CreateHost(services => services.AddSingleton<IUserDirectory, InMemoryUserDirectory>());
        var (adminId, userId) = (Guid.NewGuid(), Guid.NewGuid());
        var admin = TestTokens.Create(adminId, "web", RoleNames.Admin);

        using var assigned = await host.SendAsync(HttpMethod.Put, $"/api/users/{userId}/roles/{RoleNames.Manager}", admin);
        using var removed = await host.SendAsync(HttpMethod.Delete, $"/api/users/{userId}/roles/{RoleNames.Manager}", admin);
        using var disabled = await host.SendAsync(HttpMethod.Post, $"/api/users/{userId}/disable", admin);

        // Reading is not an audit event.
        using var read = await host.SendAsync(HttpMethod.Get, $"/api/users/{userId}", admin);

        Assert.All([assigned, removed, disabled, read], response => Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}"));
        var lines = _logs.Entries.Where(entry => entry.Category() == LogCategories.Audit).ToList();
        Assert.Equal([RoleAssigned, RoleRemoved, UserDisabled], lines.Select(line => line.EventId()));
        Assert.All(lines, line => Assert.Equal(
            (LogEventLevel.Information, adminId, adminId, userId),
            (line.Level, line.Value("UserId"), line.Value("AdminId"), line.Value("TargetUserId"))));
        Assert.All(lines.Take(2), line => Assert.Equal(RoleNames.Manager, line.Value("Role")));
    }

    /// <summary>The audit log never says that a role was given or taken when nothing changed.</summary>
    [Fact]
    public async Task ARoleThatDoesNotChangeIsNoAuditEvent()
    {
        await using var host = CreateHost(services => services.AddSingleton<IUserDirectory>(new InMemoryUserDirectory { RolesChange = false }));
        var admin = TestTokens.Create(Guid.NewGuid(), "web", RoleNames.Admin);
        var role = $"/api/users/{Guid.NewGuid()}/roles/{RoleNames.Manager}";

        using var assigned = await host.SendAsync(HttpMethod.Put, role, admin);
        using var removed = await host.SendAsync(HttpMethod.Delete, role, admin);

        Assert.All([assigned, removed], response => Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}"));
        Assert.DoesNotContain(_logs.Entries, entry => entry.Category() == LogCategories.Audit);
        Assert.Single(_logs.WithEventId(RoleAlreadyAssigned));
        Assert.Single(_logs.WithEventId(RoleNotAssigned));
    }

    /// <summary>The user of a refused token is not proven, so the line does not name one.</summary>
    [Fact]
    public async Task ARefusedTokenIsAnAuditEventWithoutTheToken()
    {
        await using var host = CreateHost(Verbose);
        var token = TestTokens.CreateAdmin();
        var otherClient = TestTokens.Create(Guid.NewGuid(), "another-client", RoleNames.Admin);

        using var forged = await host.SendAsync(HttpMethod.Get, "/api/orders", $"{token[..^20]}AAAAAAAAAAAAAAAAAAAA");
        using var unknownClient = await host.SendAsync(HttpMethod.Get, "/api/orders", otherClient);
        using var anonymous = await host.SendAsync(HttpMethod.Get, "/api/orders");
        using var accepted = await host.SendAsync(HttpMethod.Get, "/api/orders", token);

        Assert.Equal([401, 401, 401, 200], new[] { forged, unknownClient, anonymous, accepted }.Select(response => (int)response.StatusCode));
        var refused = Assert.Single(_logs.WithEventId(TokenRefused));
        Assert.Contains("Signature", (string)refused.Value("Reason")!, StringComparison.Ordinal);
        var client = Assert.Single(_logs.WithEventId(ClientRefused));
        Assert.Equal("another-client", client.Value("ClientId"));
        Assert.All([refused, client], line => Assert.Equal((LogCategories.Audit, LogEventLevel.Warning, null), (line.Category(), line.Level, line.Value("UserId"))));

        Assert.DoesNotMatch(TokenPattern(), _logs.Text);
        Assert.All([token, otherClient], secret => Assert.DoesNotContain(secret.Split('.')[2], _logs.Text, StringComparison.Ordinal));
    }

    /// <summary>What a customer typed is not in the log, even at the most detailed level: a name, an email and an address are personal data.</summary>
    [Fact]
    public async Task PersonalDataAndSecretsAreNotLogged()
    {
        await using var host = CreateHost(Verbose);
        var token = TestTokens.Create(Guid.NewGuid(), "web", RoleNames.Customer);
        var email = $"{HostActions.Unique()}@example.com";
        var address = new { street = "77 Secret Street", city = "Hiddenville", countryCode = "JO" };

        await host.CreateAsync("/api/customers", token, new { name = "Private Person", email, address });

        Assert.Contains("registered for the signed-in user", _logs.Text, StringComparison.Ordinal);
        string[] secrets = [email, "Private Person", "Secret Street", "Hiddenville", HostFactory.ClientSecret, token];
        Assert.All(secrets, secret => Assert.DoesNotContain(secret, _logs.Text, StringComparison.Ordinal));
    }

    /// <summary>The container asks every few seconds, so its question is not worth a line. A failure is.</summary>
    [Fact]
    public async Task AHealthyAnswerIsNotLogged()
    {
        await using var healthy = CreateHost();
        using var ok = await healthy.SendAsync(HttpMethod.Get, "/health");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.DoesNotContain(_logs.Entries, entry => entry.Category() == RequestLogger);

        await using var broken = CreateHost(("ConnectionStrings:Default", "Server=127.0.0.1,1;User Id=none;Password=none;Connect Timeout=2;TrustServerCertificate=True"));
        using var unavailable = await broken.SendAsync(HttpMethod.Get, "/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        Assert.Equal(LogEventLevel.Error, Assert.Single(_logs.Entries, entry => entry.Category() == RequestLogger).Level);
    }

    /// <summary>The levels are settings: no code changes them.</summary>
    [Fact]
    public async Task ALevelComesFromTheConfiguration()
    {
        await using var host = CreateHost(("Serilog:MinimumLevel:Override:OrderFlow.Application", "Warning"));

        using var response = await host.SendAsync(HttpMethod.Get, "/api/products/categories");

        Assert.Equal(RequestLogger, Assert.Single(LinesOf(Assert.Single(response.Headers.GetValues(ApiHeaders.CorrelationId))), IsOurs).Category());
    }

    /// <summary>One request is one line, whatever the client writes into the path: a line break would forge a second one.</summary>
    [Fact]
    public async Task TheFileHasEveryLineAndNoForgedOne()
    {
        var folder = Directory.CreateTempSubdirectory("orderflow-logs-");

        try
        {
            string correlationId;

            await using (var host = CreateHost((HostFactory.LogPathSetting, Path.Combine(folder.FullName, "orderflow-.log"))))
            {
                using var response = await host.SendAsync(HttpMethod.Get, "/api/unknown%0Aforged%0D%0Aline");
                correlationId = Assert.Single(response.Headers.GetValues(ApiHeaders.CorrelationId));
            }

            var file = Assert.Single(folder.GetFiles());
            Assert.Matches(@"^orderflow-\d{8}\.log$", file.Name);
            var lines = await File.ReadAllLinesAsync(file.FullName, TestContext.Current.CancellationToken);
            var line = Assert.Single(lines, line => line.Contains("forged", StringComparison.Ordinal));
            Assert.Matches($@"^\d{{4}}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{{3}} [+-]\d\d:\d\d \[INF\] \[{correlationId}\] \[null\] \[Unknown\] {Regex.Escape(RequestLogger)}: ", line);
            Assert.All(lines, text => Assert.Matches(@"^\d{4}-", text));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task WithoutAFilePathTheHostDoesNotStart(string path)
    {
        await using var host = CreateHost((HostFactory.LogPathSetting, path));

        Assert.Throws<OptionsValidationException>(() => host.CreateClient());
    }

    /// <summary>Every category at its most detailed level.</summary>
    internal static (string Key, string? Value)[] Verbose { get; } =
    [
        ("Serilog:MinimumLevel:Default", "Verbose"),
        ("Serilog:MinimumLevel:Override:Microsoft", "Verbose"),
        ("Serilog:MinimumLevel:Override:Microsoft.Hosting.Lifetime", "Verbose"),
    ];

    private HostFactory CreateHost(params (string Key, string? Value)[] settings) =>
        new(database.ConnectionString, settings) { ConfigureServices = services => services.AddSingleton<ILogEventSink>(_logs) };

    private HostFactory CreateHost(Action<IServiceCollection> configureServices) =>
        new(database.ConnectionString)
        {
            ConfigureServices = services =>
            {
                services.AddSingleton<ILogEventSink>(_logs);
                configureServices(services);
            },
        };

    // The hosts of these tests run in Development, where EF Core logs its commands.
    private static bool IsOurs(LogEvent entry) => entry.Category()?.StartsWith("Microsoft.", StringComparison.Ordinal) != true;

    private List<LogEvent> LinesOf(string correlationId) =>
        [.. _logs.Entries.Where(entry => entry.Properties.ContainsKey("CorrelationId") && Equals(entry.Value("CorrelationId"), correlationId))];

    /// <summary>The start of any JSON Web Token: a header and a payload.</summary>
    [GeneratedRegex(@"eyJ[\w-]+\.eyJ[\w-]+")]
    private static partial Regex TokenPattern();
}
