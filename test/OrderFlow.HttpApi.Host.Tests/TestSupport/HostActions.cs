using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Shared.Layer.Constants;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>What a test needs before its own request. Everything goes through the API.</summary>
internal static class HostActions
{
    /// <summary>What every PNG image starts with.</summary>
    public static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static readonly object Address = new { street = "1 Main St", city = "Amman", countryCode = "JO" };

    /// <summary>A name that is not in the database yet.</summary>
    public static string Unique() => Guid.NewGuid().ToString("N");

    public static object NewProduct(Guid categoryId) =>
        new { sku = Unique(), name = $"Product {Unique()}", categoryId, prices = new[] { new { amount = 10m, currency = "USD" } } };

    public static object NewCustomer() => new { name = "Test Customer", email = $"{Unique()}@example.com", address = Address };

    public static object NewOrder(Guid productId) =>
        new { currency = "USD", deliveryAddress = Address, items = new[] { new { productId, quantity = 2 } } };

    /// <summary>The form of an upload: a small PNG image of a product.</summary>
    public static MultipartFormDataContent NewFile(Guid productId, string fileName = "photo.png") =>
        NewFile(Modules.Catalog, "Product", productId, "image/png", [.. PngSignature, 1, 2, 3], fileName);

    public static MultipartFormDataContent NewFile(string moduleName, string entityName, Guid entityId, string contentType, byte[] content, string fileName)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        return new MultipartFormDataContent
        {
            { new StringContent(moduleName), "moduleName" },
            { new StringContent(entityName), "entityName" },
            { new StringContent(entityId.ToString()), "entityId" },
            { file, "file", fileName },
        };
    }

    public static Task<Guid> UploadAsync(this HostFactory host, MultipartFormDataContent form) =>
        host.CreateAsync("/api/files", TestTokens.CreateAdmin(), form);

    public static Task<Guid> CreateCategoryAsync(this HostFactory host) =>
        host.CreateAsync("/api/products/categories", TestTokens.CreateAdmin(), new { name = $"Category {Unique()}" });

    /// <summary>Creates a product without stock.</summary>
    public static async Task<Guid> CreateProductAsync(this HostFactory host) =>
        await host.CreateAsync("/api/products", TestTokens.CreateAdmin(), NewProduct(await host.CreateCategoryAsync()));

    public static async Task<Guid> CreateProductAsync(this HostFactory host, int onHand)
    {
        var productId = await host.CreateProductAsync();
        await host.CreateAsync("/api/products/stock", TestTokens.CreateAdmin(), new { productId, onHand });

        return productId;
    }

    /// <summary>Registers a new customer and returns the token.</summary>
    public static async Task<string> RegisterCustomerAsync(this HostFactory host, string clientId)
    {
        var token = TestTokens.Create(Guid.NewGuid(), clientId, RoleNames.Customer);
        await host.CreateAsync("/api/customers", token, NewCustomer());

        return token;
    }

    public static Task<HttpResponseMessage> OrderAsync(this HostFactory host, string token, Guid productId, string? language = null) =>
        host.SendAsync(HttpMethod.Post, "/api/orders", token, NewOrder(productId), language);

    public static Task<Guid> CreateOrderAsync(this HostFactory host, string token, Guid productId) =>
        host.CreateAsync("/api/orders", token, NewOrder(productId));

    /// <summary>Creates a record and returns its id.</summary>
    public static async Task<Guid> CreateAsync(this HostFactory host, string path, string token, object body)
    {
        using var response = await host.SendAsync(HttpMethod.Post, path, token, body);
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        return (await ReadAsync(response)).GetProperty("id").GetGuid();
    }

    public static Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
