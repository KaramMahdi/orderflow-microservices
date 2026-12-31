using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>Upload and download over HTTP: the form, the headers of the download, and the errors.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class FilesTests(SeededDatabase database) : IClassFixture<SeededDatabase>, IAsyncDisposable
{
    private readonly HostFactory _host = new(database.ConnectionString)
    {
        ConfigureServices = services => services.AddSingleton<IFileScanner, CleanFileScanner>(),
    };

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>The browser saves the file and does not guess its type: a file of a user is never shown as a page of ours.</summary>
    [Fact]
    public async Task ADownloadIsAnAttachmentWithItsOriginalNameAndNoSniffing()
    {
        const string name = "صورة المنتج.png";
        using var form = HostActions.NewFile(await _host.CreateProductAsync(), name);
        using var upload = await _host.SendAsync(HttpMethod.Post, "/api/files", TestTokens.CreateAdmin(), form);
        var file = await HostActions.ReadAsync(upload);

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        Assert.Equal(["contentType", "id", "originalName", "sha256", "sizeBytes"], file.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal($"/api/files/{file.GetProperty("id").GetGuid()}/content", upload.Headers.Location!.AbsolutePath);

        using var download = await _host.SendAsync(HttpMethod.Get, upload.Headers.Location.AbsolutePath);

        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(("attachment", name), (download.Content.Headers.ContentDisposition!.DispositionType, download.Content.Headers.ContentDisposition.FileNameStar));
        Assert.Equal("nosniff", Assert.Single(download.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("image/png", download.Content.Headers.ContentType!.MediaType);
        Assert.Equal([.. HostActions.PngSignature, 1, 2, 3], await download.Content.ReadAsByteArrayAsync(CancellationToken));
    }

    /// <summary>GIF came later than the other types (ADR-0012). Both versions of the format are used.</summary>
    [Theory]
    [InlineData("GIF87a")]
    [InlineData("GIF89a")]
    public async Task AGifCanBeTheImageOfAProduct(string signature)
    {
        var productId = await _host.CreateProductAsync();
        using var form = HostActions.NewFile(Modules.Catalog, "Product", productId, "image/gif", Encoding.ASCII.GetBytes(signature), "photo.gif");
        var fileId = await _host.UploadAsync(form);

        using var changed = await _host.SendAsync(HttpMethod.Put, $"/api/products/{productId}/image", TestTokens.CreateAdmin(), new { fileId });

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(fileId, (await HostActions.ReadAsync(changed)).GetProperty("imageFileId").GetGuid());
    }

    [Fact]
    public async Task TheFileOfAnOrderIsForItsCustomer()
    {
        var productId = await _host.CreateProductAsync(onHand: 5);
        var owner = await _host.RegisterCustomerAsync("web");
        var other = await _host.RegisterCustomerAsync("web");
        var orderId = await _host.CreateOrderAsync(owner, productId);
        using var form = HostActions.NewFile(Modules.Orders, "Order", orderId, "application/pdf", "%PDF-1.7"u8.ToArray(), "invoice.pdf");
        var path = $"/api/files/{await _host.UploadAsync(form)}/content";

        using var ofOwner = await _host.SendAsync(HttpMethod.Get, path, owner);
        using var ofOther = await _host.SendAsync(HttpMethod.Get, path, other);
        using var anonymous = await _host.SendAsync(HttpMethod.Get, path);

        Assert.Equal(HttpStatusCode.OK, ofOwner.StatusCode);
        Assert.Equal(("application/pdf", "invoice.pdf"), (ofOwner.Content.Headers.ContentType!.MediaType, ofOwner.Content.Headers.ContentDisposition!.FileNameStar));
        await ErrorAssert.IsErrorAsync(403, ofOther);
        await ErrorAssert.IsErrorAsync(401, anonymous);
    }

    /// <summary>Five uploads in a minute for each user (ADR-0012).</summary>
    [Fact]
    public async Task TheSixthUploadOfAUserInAMinuteIsRefused()
    {
        var productId = await _host.CreateProductAsync();
        var user = TestTokens.CreateAdmin();
        var statuses = new List<HttpStatusCode>();

        for (var upload = 0; upload < 5; upload++)
        {
            using var form = HostActions.NewFile(productId);
            using var response = await _host.SendAsync(HttpMethod.Post, "/api/files", user, form);
            statuses.Add(response.StatusCode);
        }

        using var sixthForm = HostActions.NewFile(productId);
        using var sixth = await _host.SendAsync(HttpMethod.Post, "/api/files", user, sixthForm);
        using var otherForm = HostActions.NewFile(productId);
        using var other = await _host.SendAsync(HttpMethod.Post, "/api/files", TestTokens.CreateAdmin(), otherForm);

        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.Created, status));
        await ErrorAssert.IsErrorAsync(429, sixth);
        Assert.InRange(sixth.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
    }

    [Fact]
    public async Task ARefusedFileSaysWhyInTheLanguageOfTheUser()
    {
        var productId = await _host.CreateProductAsync();
        using var html = HostActions.NewFile(Modules.Catalog, "Product", productId, "text/html", "<html>"u8.ToArray(), "page.html");
        using var falseImage = HostActions.NewFile(Modules.Catalog, "Product", productId, "image/png", "<html>"u8.ToArray(), "photo.png");
        using var tooLarge = HostActions.NewFile(Modules.Catalog, "Product", productId, "image/png", new byte[5_242_881], "photo.png");
        using var withoutFile = new MultipartFormDataContent { { new StringContent(Modules.Catalog), "moduleName" }, { new StringContent("Product"), "entityName" }, { new StringContent(productId.ToString()), "entityId" } };

        Assert.Contains("text/html", await RefusalOfAsync(html, "en"), StringComparison.Ordinal);
        Assert.Contains("image/png", await RefusalOfAsync(falseImage, "ar"), StringComparison.Ordinal);
        Assert.Contains("5242880", await RefusalOfAsync(tooLarge, "en"), StringComparison.Ordinal);
        Assert.Contains("Content", await RefusalOfAsync(withoutFile, "en"), StringComparison.Ordinal);
    }

    /// <summary>Kestrel itself stops a body far above the limit, so this one needs a real port. The answer is still our error.</summary>
    [Fact]
    public async Task ABodyThatTheServerDoesNotReadIsABadRequest()
    {
        await using var host = new HostFactory(database.ConnectionString);
        var port = HostFactory.FreePort();
        host.StartOnPorts(port, HostFactory.FreePort());
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"http://localhost:{port}/api/files")
        {
            Content = HostActions.NewFile(Modules.Catalog, "Product", Guid.NewGuid(), "image/png", new byte[31_000_000], "photo.png"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.CreateAdmin());
        request.Headers.ExpectContinue = true;

        using var response = await client.SendAsync(request, CancellationToken);

        await ErrorAssert.IsErrorAsync(400, response);
    }

    /// <summary>The real adapter with nothing behind it: an upload is refused while ClamAV is not ready, and can be tried again.</summary>
    [Fact]
    public async Task WithoutClamAvTheUploadIsUnavailable()
    {
        await using var host = new HostFactory(database.ConnectionString);
        using var form = HostActions.NewFile(await host.CreateProductAsync());

        using var response = await host.SendAsync(HttpMethod.Post, "/api/files", TestTokens.CreateAdmin(), form);

        await ErrorAssert.IsErrorAsync(503, response);
    }

    private async Task<string> RefusalOfAsync(MultipartFormDataContent form, string language)
    {
        using var response = await _host.SendAsync(HttpMethod.Post, "/api/files", TestTokens.CreateAdmin(), form, language);

        return await ErrorAssert.IsErrorAsync(422, response);
    }
}
