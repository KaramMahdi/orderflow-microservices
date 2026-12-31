using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Payments;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;
using Serilog.Core;
using Serilog.Events;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>The real host on a real database, called over HTTP as a client does.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class HostTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    [Fact]
    public async Task TheMessagesComeFromTheTranslationsTable()
    {
        await using var host = new HostFactory(database.ConnectionString);
        var path = $"/api/products/{Guid.NewGuid()}";

        using var english = await host.SendAsync(HttpMethod.Get, path);
        using var arabic = await host.SendAsync(HttpMethod.Get, path, language: "ar-JO,ar;q=0.9,en;q=0.8");

        Assert.Matches("^The product [0-9a-f-]{36} was not found\\.$", await ErrorAssert.IsErrorAsync(404, english));
        Assert.Matches("^المنتج [0-9a-f-]{36} غير موجود\\.$", await ErrorAssert.IsErrorAsync(404, arabic));
    }

    /// <summary>English is the default, and the answer to a language without texts.</summary>
    [Theory]
    [InlineData(null, "Sign in to continue.")]
    [InlineData("en", "Sign in to continue.")]
    [InlineData("ar", "سجّل الدخول للمتابعة.")]
    [InlineData("fr", "Sign in to continue.")]
    [InlineData("fr, de;q=0.5", "Sign in to continue.")]
    public async Task TheMessageIsInTheLanguageOfTheClient(string? language, string message)
    {
        await using var host = new HostFactory(database.ConnectionString);

        using var response = await host.SendAsync(HttpMethod.Get, "/api/orders/mine", language: language);

        Assert.Equal(message, await ErrorAssert.IsErrorAsync(401, response));
    }

    /// <summary>The words inside a message have its language too: the name of a field, and a status.</summary>
    [Fact]
    public async Task AMessageHasNoWordOfAnotherLanguage()
    {
        await using var host = new HostFactory(database.ConnectionString);
        var productId = await host.CreateProductAsync(onHand: 5);
        var customer = await host.RegisterCustomerAsync("web");
        var orderId = await host.CreateOrderAsync(customer, productId);
        await host.CreateAsync("/api/payments", customer, new { orderId });

        using var field = await host.SendAsync(HttpMethod.Get, "/api/products?pageNumber=0", language: "ar");
        using var status = await host.SendAsync(HttpMethod.Post, "/api/payments", customer, new { orderId }, "ar");

        Assert.Equal("قيمة الحقل رقم الصفحة غير صالحة.", await ErrorAssert.IsErrorAsync(422, field));
        Assert.Equal($"الطلب {orderId} لا ينتظر الدفع. حالته: مدفوع.", await ErrorAssert.IsErrorAsync(409, status));
    }

    [Theory]
    [InlineData("/api/orders/mine", null, 401, "Sign in to continue.")]
    [InlineData("/api/orders", RoleNames.Customer, 403, "You are not allowed to do this.")]
    [InlineData("/api/users", RoleNames.Manager, 403, "You are not allowed to do this.")]
    [InlineData("/api/unknown", null, 404, "What you are looking for was not found.")]
    [InlineData("/api/products/not-a-guid", null, 404, "What you are looking for was not found.")]
    [InlineData("/api/products?pageNumber=abc", null, 400, "The request could not be read. Check its format and its values.")]
    [InlineData("/api/products?pageNumber=0", null, 422, "The value of the field Page number is not valid.")]
    [InlineData("/api/orders/mine", RoleNames.Customer, 404, "You are not registered as a customer yet.")]
    [InlineData("/api/users", RoleNames.Admin, 503, "The service is not available right now. Please try again later.")]
    public async Task AnErrorHasItsCodeAndMessage(string path, string? role, int status, string message)
    {
        await using var host = new HostFactory(database.ConnectionString);
        var token = role is null ? null : TestTokens.Create(Guid.NewGuid(), "web", role);

        using var response = await host.SendAsync(HttpMethod.Get, path, token);

        Assert.Equal(message, await ErrorAssert.IsErrorAsync(status, response));
    }

    /// <summary>
    /// The routing refuses a wrong method before any policy is asked. The format of the body is read by the action, so only a
    /// caller who may use the action learns that it is wrong.
    /// </summary>
    [Theory]
    [InlineData("DELETE", null, 405, "This address does not accept the HTTP method of the request.")]
    [InlineData("POST", null, 401, "Sign in to continue.")]
    [InlineData("POST", RoleNames.Customer, 415, "The format of the request body is not supported.")]
    public async Task ARequestThatNoActionReadsHasItsCodeAndMessage(string method, string? role, int status, string message)
    {
        await using var host = new HostFactory(database.ConnectionString);
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/orders") { Content = new StringContent("text") };
        request.Headers.Authorization = role is null ? null : new AuthenticationHeaderValue("Bearer", TestTokens.Create(Guid.NewGuid(), "web", role));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(message, await ErrorAssert.IsErrorAsync(status, response));
    }

    /// <summary>
    /// The client learns nothing about the failure, not even in Development, where ASP.NET Core has a page with the whole
    /// exception. The log has the exception, once.
    /// </summary>
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task AnUnexpectedExceptionStaysOnTheServer(string environment)
    {
        const string Detail = "Server=db;Password=secret";
        var failure = new InvalidOperationException(Detail);
        var logs = new LogEventCollector();
        await using var host = new HostFactory(database.ConnectionString, ("environment", environment))
        {
            ConfigureServices = services => services.AddSingleton<ILogEventSink>(logs).AddScoped<ICategoryAppService>(_ => throw failure),
        };

        using var response = await host.SendAsync(HttpMethod.Get, "/api/products/categories");

        Assert.Equal(environment, host.Services.GetRequiredService<IHostEnvironment>().EnvironmentName);
        Assert.Equal("Something went wrong. Please try again later.", await ErrorAssert.IsErrorAsync(500, response));

        var sent = $"{response.Headers}{response.Content.Headers}{await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)}";
        Assert.DoesNotContain(Detail, sent, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(InvalidOperationException), sent, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", sent, StringComparison.Ordinal);

        var entry = Assert.Single(logs.Entries, entry => entry.Exception is not null);
        Assert.Same(failure, entry.Exception);
        Assert.Equal(LogEventLevel.Error, entry.Level);
        Assert.Equal(Assert.Single(response.Headers.GetValues("X-Correlation-ID")), entry.Value("CorrelationId"));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("""{ "name": 5 }""")]
    public async Task ABodyThatCannotBeReadIsABadRequest(string body)
    {
        await using var host = new HostFactory(database.ConnectionString);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await host.SendAsync(HttpMethod.Post, "/api/products/categories", TestTokens.CreateAdmin(), content);

        await ErrorAssert.IsErrorAsync(400, response);
    }

    /// <summary>Rule 16: the source of an order is the client of the token.</summary>
    [Theory]
    [InlineData("web", RequestSource.Web)]
    [InlineData("mobile", RequestSource.Mobile)]
    [InlineData("api", RequestSource.Api)]
    public async Task AnOrderKnowsItsSource(string clientId, RequestSource source)
    {
        await using var host = new HostFactory(database.ConnectionString);
        var orderId = await host.CreateOrderAsync(await host.RegisterCustomerAsync(clientId), await host.CreateProductAsync(onHand: 5));

        using var order = await host.SendAsync(HttpMethod.Get, $"/api/orders/{orderId}", TestTokens.CreateAdmin());

        Assert.Equal((int)source, (await HostActions.ReadAsync(order)).GetProperty("source").GetInt32());
    }

    /// <summary>So a signed-in request always has a source: Unknown is only for anonymous calls.</summary>
    [Fact]
    public async Task ATokenOfAnotherClientIsRefused()
    {
        await using var host = new HostFactory(database.ConnectionString);

        using var response = await host.SendAsync(HttpMethod.Get, "/api/orders", TestTokens.Create(Guid.NewGuid(), "another-client", RoleNames.Admin));

        await ErrorAssert.IsErrorAsync(401, response);
    }

    /// <summary>The whole way: an administrator fills the catalog, a customer registers, orders and pays, and nobody else sees it.</summary>
    [Fact]
    public async Task ACustomerOrdersAProduct()
    {
        await using var host = new HostFactory(database.ConnectionString);
        var productId = await host.CreateProductAsync(onHand: 5);
        var customer = await host.RegisterCustomerAsync("mobile");

        using var created = await host.OrderAsync(customer, productId);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var orderId = (await HostActions.ReadAsync(created)).GetProperty("id").GetGuid();
        Assert.Equal($"/api/orders/mine/{orderId}", created.Headers.Location!.AbsolutePath);

        using var mine = await host.SendAsync(HttpMethod.Get, created.Headers.Location.PathAndQuery, customer);
        Assert.Equal(20m, (await HostActions.ReadAsync(mine)).GetProperty("totalAmount").GetDecimal());

        using var payment = await host.SendAsync(HttpMethod.Post, "/api/payments", customer, new { orderId });
        Assert.Equal(HttpStatusCode.Created, payment.StatusCode);
        Assert.Equal((int)PaymentStatus.Completed, (await HostActions.ReadAsync(payment)).GetProperty("status").GetInt32());
        using var paid = await host.SendAsync(HttpMethod.Get, created.Headers.Location.PathAndQuery, customer);
        Assert.Equal((int)OrderStatus.Paid, (await HostActions.ReadAsync(paid)).GetProperty("status").GetInt32());
        using var payments = await host.SendAsync(HttpMethod.Get, payment.Headers.Location!.PathAndQuery, customer);
        Assert.Equal(1, (await HostActions.ReadAsync(payments)).GetProperty("totalCount").GetInt32());

        using var stranger = await host.SendAsync(HttpMethod.Get, $"/api/orders/mine/{orderId}", await host.RegisterCustomerAsync("web"));
        await ErrorAssert.IsErrorAsync(404, stranger);
    }

    /// <summary>
    /// The real adapter with each outcome of its settings. The client of a provider without an answer gets a 503 and can go
    /// on with the payment, and the log has the exception of the provider.
    /// </summary>
    [Fact]
    public async Task ThePaymentFollowsTheConfiguredProvider()
    {
        await using var declining = new HostFactory(database.ConnectionString, ("Payments:SimulatedProvider:Outcome", "Failure"));
        var productId = await declining.CreateProductAsync(onHand: 5);
        var customer = await declining.RegisterCustomerAsync("web");
        var orderId = await declining.CreateOrderAsync(customer, productId);
        using var declined = await declining.SendAsync(HttpMethod.Post, "/api/payments", customer, new { orderId });
        var payment = await HostActions.ReadAsync(declined);
        Assert.Equal((HttpStatusCode.Created, (int)PaymentStatus.Failed), (declined.StatusCode, payment.GetProperty("status").GetInt32()));
        var attempts = $"/api/payments/{payment.GetProperty("id").GetGuid()}/attempts";

        var logs = new LogEventCollector();
        await using var silent = new HostFactory(
            database.ConnectionString, ("Payments:SimulatedProvider:Outcome", "Timeout"), ("Payments:SimulatedProvider:Timeout", "00:00:00.2"))
        {
            ConfigureServices = services => services.AddSingleton<ILogEventSink>(logs),
        };
        using var unanswered = await silent.SendAsync(HttpMethod.Post, attempts, customer);
        Assert.Equal("The payment service did not answer. Try the same payment again: you will not be charged twice.", await ErrorAssert.IsErrorAsync(503, unanswered));
        var logged = Assert.IsType<ErrorException>(Assert.Single(logs.Entries, entry => entry.Exception is not null).Exception);
        Assert.Equal((ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable), (logged.Code, logged.Key));
        Assert.IsAssignableFrom<OperationCanceledException>(logged.InnerException);

        await using var working = new HostFactory(database.ConnectionString);
        using var completed = await working.SendAsync(HttpMethod.Post, attempts, customer);
        Assert.Equal((HttpStatusCode.OK, (int)PaymentStatus.Completed), (completed.StatusCode, (await HostActions.ReadAsync(completed)).GetProperty("status").GetInt32()));
    }

    /// <summary>
    /// Five attempts to pay in a minute for each user (ADR-0001). The first attempt and the later ones have one count, so
    /// neither endpoint is a way around the other. Reading is not limited, and another user is not affected.
    /// </summary>
    [Fact]
    public async Task TheSixthAttemptToPayOfAUserInAMinuteIsRefused()
    {
        await using var host = new HostFactory(database.ConnectionString, ("Payments:SimulatedProvider:Outcome", "Failure"));
        var productId = await host.CreateProductAsync(onHand: 10);
        var customer = await host.RegisterCustomerAsync("web");
        var orderId = await host.CreateOrderAsync(customer, productId);
        var paymentId = await host.CreateAsync("/api/payments", customer, new { orderId });
        var attempts = $"/api/payments/{paymentId}/attempts";
        var statuses = new List<HttpStatusCode>();

        for (var attempt = 2; attempt <= 5; attempt++)
        {
            using var response = await host.SendAsync(HttpMethod.Post, attempts, customer);
            statuses.Add(response.StatusCode);
        }

        using var sixth = await host.SendAsync(HttpMethod.Post, attempts, customer);
        using var started = await host.SendAsync(HttpMethod.Post, "/api/payments", customer, new { orderId });
        using var read = await host.SendAsync(HttpMethod.Get, $"/api/payments/mine?orderId={orderId}", customer);
        var otherCustomer = await host.RegisterCustomerAsync("web");
        using var other = await host.SendAsync(HttpMethod.Post, "/api/payments", otherCustomer, new { orderId = await host.CreateOrderAsync(otherCustomer, productId) });

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        await ErrorAssert.IsErrorAsync(429, sixth);
        Assert.InRange(sixth.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        await ErrorAssert.IsErrorAsync(429, started);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
    }

    /// <summary>One order per user per minute (ADR-0002). Another user is not affected.</summary>
    [Fact]
    public async Task ASecondOrderInTheWindowIsRefused()
    {
        await using var host = new HostFactory(database.ConnectionString);
        var productId = await host.CreateProductAsync(onHand: 5);
        var customer = await host.RegisterCustomerAsync("web");

        using var first = await host.OrderAsync(customer, productId);
        using var second = await host.OrderAsync(customer, productId, language: "ar");
        using var other = await host.OrderAsync(await host.RegisterCustomerAsync("web"), productId);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal("أرسلت طلبات كثيرة. انتظر قليلًا ثم حاول مرة أخرى.", await ErrorAssert.IsErrorAsync(429, second));
        Assert.InRange(second.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
    }

    /// <summary>The time that is really left, not the whole window (ADR-0040): the website counts it down.</summary>
    [Fact]
    public async Task TheRefusedOrderSaysHowLongToWait()
    {
        await using var host = new HostFactory(database.ConnectionString);
        var productId = await host.CreateProductAsync(onHand: 5);
        var customer = await host.RegisterCustomerAsync("web");
        using var first = await host.OrderAsync(customer, productId);
        await Task.Delay(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

        using var refused = await host.OrderAsync(customer, productId);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.TooManyRequests), (first.StatusCode, refused.StatusCode));
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 57);
    }

    [Fact]
    public async Task AnOrderAfterTheWindowIsAccepted()
    {
        await using var host = new HostFactory(database.ConnectionString, ("RateLimiting:CreateOrderWindow", "00:00:02"));
        var productId = await host.CreateProductAsync(onHand: 5);
        var customer = await host.RegisterCustomerAsync("web");

        using var first = await host.OrderAsync(customer, productId);
        using var refused = await host.OrderAsync(customer, productId);
        await Task.Delay(refused.Headers.RetryAfter!.Delta!.Value + TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        using var later = await host.OrderAsync(customer, productId);

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.TooManyRequests, HttpStatusCode.Created],
            new[] { first.StatusCode, refused.StatusCode, later.StatusCode });
    }

    /// <summary>The unique index answers through the mapper of EF Core, or the manager before it: a conflict in both cases.</summary>
    [Fact]
    public async Task ADuplicateIsAConflict()
    {
        var logs = new LogEventCollector();
        await using var host = new HostFactory(database.ConnectionString) { ConfigureServices = services => services.AddSingleton<ILogEventSink>(logs) };
        var category = new { name = $"Category {Guid.NewGuid()}" };

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => host.SendAsync(HttpMethod.Post, "/api/products/categories", TestTokens.CreateAdmin(), category)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);

        // Below 500 there is no stack trace, whichever way the duplicate was found.
        Assert.DoesNotContain(logs.Entries, entry => entry.Exception is not null);

        foreach (var response in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            await ErrorAssert.IsErrorAsync(409, response);
        }
    }

    /// <summary>The text cannot be read either, so the message is empty and the answer still comes quickly (ADR-0021).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ADatabaseThatIsDownIsServiceUnavailable(bool runsJobs)
    {
        // The Hangfire server needs the database too. It tries again, and the API starts anyway.
        await using var host = new HostFactory("Server=127.0.0.1,1;Database=OrderFlow;User Id=none;Password=none;Connect Timeout=2;TrustServerCertificate=True")
        {
            RunsJobs = runsJobs,
        };

        using var response = await host.SendAsync(HttpMethod.Get, "/api/products/categories");

        Assert.Equal(string.Empty, await ErrorAssert.IsErrorAsync(503, response));
    }

    [Theory]
    [InlineData("RateLimiting:CreateOrderPermitLimit", "0")]
    [InlineData("RateLimiting:CreateOrderWindow", "00:00:00")]
    [InlineData("RateLimiting:UploadFilePermitLimit", "0")]
    [InlineData("RateLimiting:UploadFileWindow", "00:00:00")]
    [InlineData("RateLimiting:CollectPaymentPermitLimit", "0")]
    [InlineData("RateLimiting:CollectPaymentWindow", "00:00:00")]
    [InlineData("ErrorHandling:MessageCacheSize", "0")]
    [InlineData("ErrorHandling:MessageLoadTimeout", "00:01:00")]
    [InlineData("Swagger:AuthorizationUrl", null)]
    [InlineData("Swagger:TokenUrl", "not-an-address")]
    [InlineData("Hangfire:SchemaName", "")]
    [InlineData("Hangfire:WorkerCount", "0")]
    [InlineData("Hangfire:StopTimeout", "00:00:50")]
    [InlineData("Hangfire:SlidingInvisibilityTimeout", "00:00:00")]
    [InlineData("Hangfire:RetryAttempts", "-1")]
    [InlineData("Hangfire:RetryDelays:0", "-00:00:01")]
    [InlineData("Hangfire:JobRetention", "00:00:00")]
    [InlineData("Hangfire:DashboardPort", "0")]
    [InlineData("Stock:ReleaseSchedule", "every five minutes")]
    [InlineData("Payments:SimulatedProvider:Outcome", "0")]
    public async Task AWrongSettingStopsTheStart(string key, string? value)
    {
        await using var host = new HostFactory(database.ConnectionString, (key, value));

        Assert.Throws<OptionsValidationException>(() => host.CreateClient());
    }
}
