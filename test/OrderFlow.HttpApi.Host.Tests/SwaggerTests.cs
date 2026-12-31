using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Domain.Shared.Layer.Errors;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.HttpApi.Host.Tests.TestSupport;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>The OpenAPI document and Swagger UI of the real host (ADR-0015). Neither needs a database.</summary>
[Collection(AloneGroup.Name)]
public sealed partial class SwaggerTests : IAsyncDisposable
{
    private const string Document = "/openapi/v1.json";
    private const string Page = "/swagger/index.html";
    private const string PageScript = "/swagger/index.js";
    private const string DatabasePassword = "Database-Password-1";
    private const string ConnectionString = $"Server=127.0.0.1,1;User Id=none;Password={DatabasePassword}";

    // Written here again on purpose: every other endpoint must ask for a token.
    private static readonly string[] PublicEndpoints =
    [
        "GET /api/files/{id}/content",
        "GET /api/products",
        "GET /api/products/categories",
        "GET /api/products/categories/{id}",
        "GET /api/products/currencies",
        "GET /api/products/search",
        "GET /api/products/{id}",
    ];

    /// <summary>
    /// The names of the functions of the generated client (ADR-0036), written here again on purpose: a change of one breaks the
    /// code of the website, so it must be meant.
    /// </summary>
    private static readonly Dictionary<string, string> OperationIds = new()
    {
        ["DELETE /api/users/{id}/roles/{role}"] = "removeUserRole",
        ["GET /api/customers"] = "getCustomers",
        ["GET /api/customers/me"] = "getMyCustomer",
        ["GET /api/customers/{id}"] = "getCustomer",
        ["GET /api/files"] = "getFiles",
        ["GET /api/files/{id}"] = "getFile",
        ["GET /api/files/{id}/content"] = "downloadFile",
        ["GET /api/orders"] = "getOrders",
        ["GET /api/orders/by-number/{orderNumber}"] = "getOrderByNumber",
        ["GET /api/orders/mine"] = "getMyOrders",
        ["GET /api/orders/mine/{id}"] = "getMyOrder",
        ["GET /api/orders/{id}"] = "getOrder",
        ["GET /api/payments"] = "getPayments",
        ["GET /api/payments/mine"] = "getMyPayments",
        ["GET /api/payments/{id}"] = "getPayment",
        ["GET /api/products"] = "getProducts",
        ["GET /api/products/admin"] = "getProductsForAdmin",
        ["GET /api/products/admin/{id}"] = "getProductForAdmin",
        ["GET /api/products/categories"] = "getCategories",
        ["GET /api/products/categories/{id}"] = "getCategory",
        ["GET /api/products/currencies"] = "getCurrencies",
        ["GET /api/products/search"] = "searchProducts",
        ["GET /api/products/{id}"] = "getProduct",
        ["GET /api/products/{productId}/stock"] = "getStock",
        ["GET /api/users"] = "getUsers",
        ["GET /api/users/{id}"] = "getUser",
        ["POST /api/customers"] = "registerCustomer",
        ["POST /api/files"] = "uploadFile",
        ["POST /api/orders"] = "createOrder",
        ["POST /api/payments"] = "startPayment",
        ["POST /api/payments/{id}/attempts"] = "retryPayment",
        ["POST /api/products"] = "createProduct",
        ["POST /api/products/categories"] = "createCategory",
        ["POST /api/products/stock"] = "createStock",
        ["POST /api/products/{id}/activate"] = "activateProduct",
        ["POST /api/products/{id}/deactivate"] = "deactivateProduct",
        ["POST /api/users/{id}/disable"] = "disableUser",
        ["PUT /api/customers/me"] = "updateMyCustomer",
        ["PUT /api/products/{id}/image"] = "setProductImage",
        ["PUT /api/products/{id}/name"] = "renameProduct",
        ["PUT /api/products/{id}/price"] = "setProductPrice",
        ["PUT /api/products/{productId}/stock"] = "adjustStock",
        ["PUT /api/users/{id}/roles/{role}"] = "assignUserRole",
    };

    private static readonly string[] ErrorsOfEveryEndpoint = ["400", "401", "403", "404", "422", "429", "500", "503"];

    private readonly HostFactory _host = new(ConnectionString);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task TheDocumentHasEveryEndpointOfTheControllers()
    {
        var operations = await ReadOperationsAsync();
        var endpoints = _host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods.Select(method => NameOf(method, endpoint.RoutePattern.RawText!)));

        Assert.NotEmpty(operations);
        Assert.Equal(endpoints.Order(StringComparer.Ordinal), operations.Keys.Order(StringComparer.Ordinal));
        Assert.All(operations, operation => Assert.False(string.IsNullOrWhiteSpace(operation.Value.GetProperty("summary").GetString()), operation.Key));
    }

    [Fact]
    public async Task EverySecuredEndpointNeedsTheBearerToken()
    {
        var operations = await ReadOperationsAsync();

        var open = operations.Where(operation => !operation.Value.TryGetProperty("security", out _)).Select(operation => operation.Key);
        Assert.Equal(PublicEndpoints, open.Order(StringComparer.Ordinal));

        Assert.All(operations.Where(operation => !PublicEndpoints.Contains(operation.Key)), operation =>
        {
            var requirement = Assert.Single(operation.Value.GetProperty("security").EnumerateArray());
            Assert.Equal("Bearer", Assert.Single(requirement.EnumerateObject()).Name);
        });
    }

    /// <summary>The Authorize button signs in on the page of Keycloak with a code. No flow that sees the password is offered (ADR-0025).</summary>
    [Fact]
    public async Task TheBearerSchemeSignsInThroughKeycloak()
    {
        var scheme = Assert.Single((await ReadDocumentAsync()).GetProperty("components").GetProperty("securitySchemes").EnumerateObject());
        var flow = Assert.Single(scheme.Value.GetProperty("flows").EnumerateObject());

        Assert.Equal(("Bearer", "oauth2", "authorizationCode"), (scheme.Name, scheme.Value.GetProperty("type").GetString(), flow.Name));
        Assert.Equal("https://keycloak.test/auth", flow.Value.GetProperty("authorizationUrl").GetString());
        Assert.Equal("https://keycloak.test/token", flow.Value.GetProperty("tokenUrl").GetString());

        var script = await ReadTextAsync(PageScript);
        Assert.Contains("\"clientId\":\"api\"", script, StringComparison.Ordinal);
        Assert.Contains("\"usePkceWithAuthorizationCodeGrant\":true", script, StringComparison.Ordinal);
        Assert.Contains("\"persistAuthorization\":false", script, StringComparison.Ordinal);
    }

    /// <summary>The successes are those that the authorization matrix sees in the real answers.</summary>
    [Fact]
    public async Task EveryEndpointHasItsRealSuccessStatus()
    {
        var operations = await ReadOperationsAsync();
        var expected = AuthorizationMatrixTests.Successes.ToDictionary(success => NameOf(success.Method, success.Route), success => success.Status.ToString(CultureInfo.InvariantCulture));

        Assert.All(operations, operation => Assert.Equal(expected[operation.Key], Assert.Single(StatusesOf(operation.Value), status => status[0] == '2')));
    }

    /// <summary>A conflict needs a change, and a wrong format needs a body. 405 belongs to no endpoint: it is the answer to a method that has none.</summary>
    [Fact]
    public async Task EveryEndpointHasItsErrorsWithTheErrorDto()
    {
        Assert.All(await ReadOperationsAsync(), operation =>
        {
            string[] ofAChange = operation.Key.StartsWith("GET ", StringComparison.Ordinal) ? [] : ["409"];
            string[] ofABody = operation.Value.TryGetProperty("requestBody", out _) ? ["415"] : [];
            string[] expected = [.. ErrorsOfEveryEndpoint, .. ofAChange, .. ofABody];

            Assert.Equal(expected.Order(StringComparer.Ordinal), StatusesOf(operation.Value).Where(status => status[0] != '2').Order(StringComparer.Ordinal));
            Assert.All(expected, status =>
            {
                var content = Assert.Single(operation.Value.GetProperty("responses").GetProperty(status).GetProperty("content").EnumerateObject());
                Assert.Equal(("application/json", "#/components/schemas/ErrorDto"), (content.Name, content.Value.GetProperty("schema").GetProperty("$ref").GetString()));
            });
        });
    }

    [Fact]
    public async Task TheErrorHasACodeFromTheEnumAndAMessage()
    {
        var schemas = (await ReadDocumentAsync()).GetProperty("components").GetProperty("schemas");
        var error = schemas.GetProperty("ErrorDto").GetProperty("properties");
        var code = schemas.GetProperty("ErrorCode");

        Assert.Equal(["code", "message"], error.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal("#/components/schemas/ErrorCode", error.GetProperty("code").GetProperty("$ref").GetString());
        Assert.Equal("string", error.GetProperty("message").GetProperty("type").GetString());

        Assert.Equal("integer", code.GetProperty("type").GetString());
        Assert.Equal(
            Enum.GetValues<ErrorCode>().Select(value => ((int)value, value.ToString())),
            code.GetProperty("enum").EnumerateArray().Zip(code.GetProperty("x-enum-varnames").EnumerateArray(), (value, name) => (value.GetInt32(), name.GetString()!)));
    }

    /// <summary>What Microsoft.AspNetCore.OpenApi gets wrong without our settings: numbers that may be texts, and the comment of the wrong parameter.</summary>
    [Fact]
    public async Task TheDocumentDescribesTheInputsCorrectly()
    {
        var document = await ReadDocumentAsync();

        Assert.Equal("number", document.GetProperty("components").GetProperty("schemas").GetProperty("MoneyDto").GetProperty("properties").GetProperty("amount").GetProperty("type").GetString());
        Assert.DoesNotContain("cancellation token", document.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EveryEndpointHasItsOperationId() => Assert.Equal(
        OperationIds.OrderBy(operation => operation.Key, StringComparer.Ordinal),
        (await ReadOperationsAsync())
            .Select(operation => KeyValuePair.Create(operation.Key, operation.Value.TryGetProperty("operationId", out var id) ? id.GetString()! : string.Empty))
            .OrderBy(operation => operation.Key, StringComparer.Ordinal));

    /// <summary>A bare file, not an object of .NET: a generated client then returns a Blob.</summary>
    [Fact]
    public async Task TheDownloadIsAFile()
    {
        var document = await ReadDocumentAsync();
        var response = document.GetProperty("paths").GetProperty("/api/files/{id}/content").GetProperty("get").GetProperty("responses").GetProperty("200");
        var content = Assert.Single(response.GetProperty("content").EnumerateObject());
        var name = content.Value.GetProperty("schema").GetProperty("$ref").GetString()!.Split('/')[^1];
        var schema = document.GetProperty("components").GetProperty("schemas").GetProperty(name);

        Assert.Equal(("application/octet-stream", "string", "binary"), (content.Name, schema.GetProperty("type").GetString(), schema.GetProperty("format").GetString()));
    }

    /// <summary>The check in CI compares the document (ADR-0036), so the address that asked for it must not be in it.</summary>
    [Fact]
    public async Task TheDocumentIsTheSameOnEveryAddress()
    {
        using var client = _host.CreateClient();
        var texts = new List<string>();

        foreach (var address in new[] { "http://localhost:8080", "https://api.example.com" })
        {
            texts.Add(await client.GetStringAsync(new Uri(address + Document), TestContext.Current.CancellationToken));
        }

        Assert.Equal(texts[0], texts[1]);
    }

    /// <summary>
    /// The client of the website is generated from the file web/openapi.json (ADR-0036). When the API changed and the file did not, this fails:
    /// write the file again with the test below, and generate the client again. Both commands are in docs/commands.md.
    /// </summary>
    [Fact]
    public async Task TheWebsiteHasTheSameDocument() =>
        Assert.Equal(await ReadWebsiteDocumentAsync(), (await File.ReadAllTextAsync(FindWebsiteDocument(), TestContext.Current.CancellationToken)).ReplaceLineEndings("\n"));

    /// <summary>No test, but a command that needs no database: it writes the file of the test above. It never runs with the others.</summary>
    [Fact(Explicit = true)]
    public async Task WriteTheDocumentOfTheWebsite() =>
        await File.WriteAllTextAsync(FindWebsiteDocument(), await ReadWebsiteDocumentAsync(), TestContext.Current.CancellationToken);

    /// <summary>The form asks for the file and its record. The name and the type are parts of the file, not fields of their own.</summary>
    [Fact]
    public async Task TheUploadIsAFormWithAFile()
    {
        var content = (await ReadOperationsAsync())["POST /api/files"].GetProperty("requestBody").GetProperty("content");
        var form = Assert.Single(content.EnumerateObject());

        Assert.Equal("multipart/form-data", form.Name);
        Assert.Equal(["EntityId", "EntityName", "File", "ModuleName"], form.Value.GetProperty("schema").GetProperty("properties").EnumerateObject().Select(property => property.Name).Order());
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task SwaggerIsOnInEveryEnvironment(string environment)
    {
        await using var host = new HostFactory(ConnectionString, ("environment", environment));

        using var document = await host.SendAsync(HttpMethod.Get, Document);
        using var page = await host.SendAsync(HttpMethod.Get, Page);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (document.StatusCode, page.StatusCode));
    }

    [Fact]
    public async Task TheFlagTurnsSwaggerOff()
    {
        await using var host = new HostFactory(ConnectionString, ("Swagger:Enabled", "false"));

        using var document = await host.SendAsync(HttpMethod.Get, Document);
        using var page = await host.SendAsync(HttpMethod.Get, Page);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (document.StatusCode, page.StatusCode));
    }

    /// <summary>Everyone can read these files, so they hold nothing from the secret settings.</summary>
    [Theory]
    [InlineData(Document)]
    [InlineData(Page)]
    [InlineData(PageScript)]
    public async Task NothingSecretIsPublished(string path)
    {
        var text = await ReadTextAsync(path);

        Assert.All([DatabasePassword, HostFactory.ClientSecret, "clientSecret"], secret => Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The same text on every machine. The comments of the code are in it, and Git gives them other line endings on Windows than on Linux.
    /// </summary>
    private async Task<string> ReadWebsiteDocumentAsync() =>
        (await ReadTextAsync(Document)).ReplaceLineEndings("\n").Replace("\\r\\n", "\\n", StringComparison.Ordinal) + "\n";

    private static string FindWebsiteDocument()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(folder.FullName, "OrderFlow.sln")))
        {
            folder = folder.Parent ?? throw new InvalidOperationException("The folder of the repository was not found.");
        }

        return Path.Combine(folder.FullName, "web", "openapi.json");
    }

    private static IEnumerable<string> StatusesOf(JsonElement operation) => operation.GetProperty("responses").EnumerateObject().Select(response => response.Name);

    /// <summary>The document has no route constraints: {id:guid} is {id}.</summary>
    private static string NameOf(string method, string route) => $"{method} /{ConstraintPattern().Replace(route, "}")}";

    private async Task<Dictionary<string, JsonElement>> ReadOperationsAsync() =>
        (await ReadDocumentAsync()).GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(operation => ($"{operation.Name.ToUpperInvariant()} {path.Name}", operation.Value)))
            .ToDictionary();

    private async Task<JsonElement> ReadDocumentAsync() => JsonSerializer.Deserialize<JsonElement>(await ReadTextAsync(Document));

    private async Task<string> ReadTextAsync(string path)
    {
        using var response = await _host.SendAsync(HttpMethod.Get, path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    [GeneratedRegex(":[a-z]+}")]
    private static partial Regex ConstraintPattern();
}
