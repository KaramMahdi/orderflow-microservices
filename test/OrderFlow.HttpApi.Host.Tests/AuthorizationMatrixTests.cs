using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Storage;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Identity;
using OrderFlow.Application.Payments;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>
/// Every endpoint with every role, with a user who has no role, and without a token. The roles are written here again on
/// purpose, not read from the policies. A refused request is a correct one for an existing record, so nothing but the
/// role can be the reason.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class AuthorizationMatrixTests(AuthorizationMatrixTests.MatrixHost host) : IClassFixture<AuthorizationMatrixTests.MatrixHost>
{
    private const string NoToken = "no token";
    private const string NoRole = "no role";

    private static readonly string[] Callers = [NoToken, NoRole, .. RoleNames.All];

    private static readonly string[] Everyone = Callers;
    private static readonly string[] Customer = [RoleNames.Customer];
    private static readonly string[] Staff = [RoleNames.Admin, RoleNames.Manager];
    private static readonly string[] Admin = [RoleNames.Admin];

    private static readonly Endpoint[] Endpoints =
    [
        new("GET", "/health", Everyone, 200, _ => new("/health")),
        new("GET", "/openapi/{documentName}.json", Everyone, 200, _ => new("/openapi/v1.json")),

        new("GET", "api/products", Everyone, 200, records => new($"/api/products?categoryId={records.CategoryId}")),
        new("GET", "api/products/search", Everyone, 200, _ => new("/api/products/search?text=product")),
        new("GET", "api/products/{id:guid}", Everyone, 200, records => new($"/api/products/{records.ProductId}")),
        new("GET", "api/products/categories", Everyone, 200, _ => new("/api/products/categories")),
        new("GET", "api/products/categories/{id:guid}", Everyone, 200, records => new($"/api/products/categories/{records.CategoryId}")),
        new("GET", "api/products/currencies", Everyone, 200, _ => new("/api/products/currencies")),
        new("GET", "api/products/admin", Staff, 200, _ => new("/api/products/admin")),
        new("GET", "api/products/admin/{id:guid}", Staff, 200, records => new($"/api/products/admin/{records.ProductId}")),
        new("POST", "api/products", Staff, 201, records => new("/api/products", HostActions.NewProduct(records.CategoryId))),
        new("PUT", "api/products/{id:guid}/name", Staff, 200, records => new($"/api/products/{records.ProductId}/name", new { name = "Product" })),
        new("PUT", "api/products/{id:guid}/price", Staff, 200, records => new($"/api/products/{records.ProductId}/price", new { amount = 5m, currency = "USD" })),
        new("PUT", "api/products/{id:guid}/image", Staff, 200, records => new($"/api/products/{records.ProductId}/image", new { fileId = records.FileId })),
        new("POST", "api/products/{id:guid}/activate", Staff, 200, records => new($"/api/products/{records.ProductId}/activate")),
        new("POST", "api/products/{id:guid}/deactivate", Staff, 200, records => new($"/api/products/{records.ProductId}/deactivate")),
        new("POST", "api/products/categories", Staff, 201, _ => new("/api/products/categories", new { name = HostActions.Unique() })),
        new("POST", "api/products/stock", Staff, 201, records => new("/api/products/stock", new { productId = records.ProductWithoutStockId, onHand = 1 })),
        new("GET", "api/products/{productId:guid}/stock", Staff, 200, records => new($"/api/products/{records.ProductId}/stock")),
        new("PUT", "api/products/{productId:guid}/stock", Staff, 200, records => new($"/api/products/{records.ProductId}/stock", new { onHand = 9 })),

        new("POST", "api/customers", Customer, 201, _ => new("/api/customers", HostActions.NewCustomer()), IsNewUser: true),
        new("GET", "api/customers/me", Customer, 200, _ => new("/api/customers/me")),
        new("PUT", "api/customers/me", Customer, 200, _ => new("/api/customers/me", HostActions.NewCustomer())),
        new("GET", "api/customers/{id:guid}", Staff, 200, records => new($"/api/customers/{records.CustomerId}")),
        new("GET", "api/customers", Staff, 200, _ => new("/api/customers")),

        new("POST", "api/orders", Customer, 201, records => new("/api/orders", HostActions.NewOrder(records.ProductId))),
        new("GET", "api/orders/mine", Customer, 200, _ => new("/api/orders/mine")),
        new("GET", "api/orders/mine/{id:guid}", Customer, 200, records => new($"/api/orders/mine/{records.OrderId}")),
        new("GET", "api/orders", Staff, 200, _ => new("/api/orders")),
        new("GET", "api/orders/{id:guid}", Staff, 200, records => new($"/api/orders/{records.OrderId}")),
        new("GET", "api/orders/by-number/{orderNumber}", Staff, 200, records => new($"/api/orders/by-number/{records.OrderNumber}")),

        new("POST", "api/payments", Customer, 201, records => new("/api/payments", new { orderId = records.UnpaidOrderId })),
        new("POST", "api/payments/{id:guid}/attempts", Customer, 200, records => new($"/api/payments/{records.PaymentId}/attempts")),
        new("GET", "api/payments/mine", Customer, 200, records => new($"/api/payments/mine?orderId={records.OrderId}")),
        new("GET", "api/payments", Staff, 200, records => new($"/api/payments?orderId={records.OrderId}")),
        new("GET", "api/payments/{id:guid}", Staff, 200, records => new($"/api/payments/{records.PaymentId}")),

        // The file of a product. Who can open the file of an order is in FilesTests.
        new("POST", "api/files", Staff, 201, records => new("/api/files", HostActions.NewFile(records.ProductId))),
        new("GET", "api/files", Staff, 200, records => new($"/api/files?moduleName=Catalog&entityName=Product&entityId={records.ProductId}")),
        new("GET", "api/files/{id:guid}", Staff, 200, records => new($"/api/files/{records.FileId}")),
        new("GET", "api/files/{id:guid}/content", Everyone, 200, records => new($"/api/files/{records.FileId}/content")),

        new("GET", "api/users", Admin, 200, _ => new("/api/users")),
        new("GET", "api/users/{id:guid}", Admin, 200, _ => new($"/api/users/{Guid.NewGuid()}")),
        new("PUT", "api/users/{id:guid}/roles/{role}", Admin, 204, _ => new($"/api/users/{Guid.NewGuid()}/roles/{RoleNames.Manager}")),
        new("DELETE", "api/users/{id:guid}/roles/{role}", Admin, 204, _ => new($"/api/users/{Guid.NewGuid()}/roles/{RoleNames.Manager}")),
        new("POST", "api/users/{id:guid}/disable", Admin, 204, _ => new($"/api/users/{Guid.NewGuid()}/disable")),
    ];

    public static TheoryData<string, string, string> Matrix =>
        new(from endpoint in Endpoints from caller in Callers select (endpoint.Method, endpoint.Route, caller));

    /// <summary>The status of a successful call, proven by the matrix, for the test of the OpenAPI document.</summary>
    internal static IEnumerable<(string Method, string Route, int Status)> Successes =>
        Endpoints.Select(endpoint => (endpoint.Method, endpoint.Route, endpoint.Success));

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task OnlyTheRolesOfAnEndpointCanCallIt(string method, string route, string caller)
    {
        var endpoint = Endpoints.Single(candidate => candidate.Method == method && candidate.Route == route);
        var records = await Records.CreateAsync(host.Factory);
        var (path, body) = endpoint.Request(records);

        using var response = await host.Factory.SendAsync(new HttpMethod(method), path, TokenOf(caller, endpoint, records), body);

        if (endpoint.Allowed.Contains(caller))
        {
            Assert.Equal(endpoint.Success, (int)response.StatusCode);
        }
        else
        {
            await ErrorAssert.IsErrorAsync(caller == NoToken ? 401 : 403, response);
        }
    }

    /// <summary>A new endpoint fails here until it has its line in the matrix.</summary>
    [Fact]
    public void TheMatrixHasEveryEndpointOfTheHost()
    {
        var routes = host.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => $"{method} {endpoint.RoutePattern.RawText}"));

        Assert.Equal(routes.Order(), Endpoints.Select(endpoint => $"{endpoint.Method} {endpoint.Route}").Order());
    }

    private static string? TokenOf(string caller, Endpoint endpoint, Records records) => caller switch
    {
        NoToken => null,
        NoRole => TestTokens.Create(Guid.NewGuid(), "web"),
        RoleNames.Customer when !endpoint.IsNewUser => records.CustomerToken,
        _ => TestTokens.Create(Guid.NewGuid(), "web", caller),
    };

    private sealed record Endpoint(string Method, string Route, string[] Allowed, int Success, Func<Records, Request> Request, bool IsNewUser = false);

    private sealed record Request(string Path, object? Body = null);

    /// <summary>The records that the requests of one case use: a customer with an order whose payment was declined, and one that has none.</summary>
    private sealed record Records(
        Guid CategoryId,
        Guid ProductId,
        Guid ProductWithoutStockId,
        string CustomerToken,
        Guid CustomerId,
        Guid OrderId,
        string OrderNumber,
        Guid PaymentId,
        Guid UnpaidOrderId,
        Guid FileId)
    {
        public static async Task<Records> CreateAsync(HostFactory host)
        {
            var productId = await host.CreateProductAsync(onHand: 100);
            var customer = await host.RegisterCustomerAsync("web");
            var orderId = await host.CreateOrderAsync(customer, productId);
            using var profile = await host.SendAsync(HttpMethod.Get, "/api/customers/me", customer);
            using var order = await host.SendAsync(HttpMethod.Get, $"/api/orders/mine/{orderId}", customer);

            return new Records(
                await host.CreateCategoryAsync(),
                productId,
                await host.CreateProductAsync(),
                customer,
                (await HostActions.ReadAsync(profile)).GetProperty("id").GetGuid(),
                orderId,
                (await HostActions.ReadAsync(order)).GetProperty("orderNumber").GetString()!,
                await host.CreateAsync("/api/payments", customer, new { orderId }),
                await host.CreateOrderAsync(customer, productId),
                await host.UploadAsync(HostActions.NewFile(productId)));
        }
    }

    /// <summary>One host for all cases. A customer can order often here, and Keycloak is replaced.</summary>
    public sealed class MatrixHost(SqlServerFixture sqlServer) : IAsyncLifetime
    {
        private readonly SeededDatabase _database = new(sqlServer);
        private HostFactory? _factory;

        internal HostFactory Factory => _factory ?? throw new InvalidOperationException("The host is not started yet.");

        public async ValueTask InitializeAsync()
        {
            await _database.InitializeAsync();
            _factory = new HostFactory(_database.ConnectionString, ("RateLimiting:CreateOrderPermitLimit", "1000"))
            {
                ConfigureServices = services =>
                {
                    services.AddSingleton<IUserDirectory, InMemoryUserDirectory>();
                    services.AddSingleton<IFileScanner, CleanFileScanner>();
                    services.AddSingleton<IPaymentGateway, SecondAttemptGateway>();
                },
            };
        }

        public async ValueTask DisposeAsync()
        {
            await Factory.DisposeAsync();
            await _database.DisposeAsync();
        }
    }
}
