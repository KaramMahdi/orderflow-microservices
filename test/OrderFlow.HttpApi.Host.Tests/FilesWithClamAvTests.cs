using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderFlow.Application.Jobs;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Shared.Files;
using OrderFlow.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.HttpApi.Host.Tests.TestSupport;
using Serilog.Core;
using Serilog.Events;
using Shared.Infrastructure.Tests.TestSupport;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>
/// The whole way of a file, from the request to the disk and back, with a real SQL Server and a real ClamAV (ADR-0011,
/// ADR-0012). Every test looks at the row and at the folder, not only at the answer.
/// </summary>
[Collection(SqlServerGroup.Name)]
public sealed class FilesWithClamAvTests(SeededDatabase database, ClamAvFixture clamAv)
    : IClassFixture<SeededDatabase>, IClassFixture<ClamAvFixture>, IAsyncLifetime
{
    private const string Png = "image/png";
    private const string Pdf = "application/pdf";

    private static readonly byte[] PngContent = [.. HostActions.PngSignature, .. RandomNumberGenerator.GetBytes(300_000)];

    // Every test has a folder of its own, so it can say what is in it.
    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "files", Guid.NewGuid().ToString("N"));

    private readonly List<HostFactory> _hosts = [];
    private HostFactory _host = null!;
    private Guid _productId;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private string[] FilesOnDisk =>
        Directory.Exists(_root) ? [.. Directory.GetFiles(_root, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(_root, file).Replace('\\', '/'))] : [];

    public async ValueTask InitializeAsync()
    {
        _host = StartHost();
        _productId = await _host.CreateProductAsync(onHand: 5);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var host in _hosts)
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task ANormalUploadIsActiveUnderAGuidNameInTheFolderOfItsModuleAndMonth()
    {
        var before = DateTime.Now;

        using var upload = await UploadAsync(_host, Png, PngContent, "photo.png");

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var file = await ReadOnlyRecordAsync();
        var hash = Convert.ToHexStringLower(SHA256.HashData(PngContent));
        Assert.Equal((await HostActions.ReadAsync(upload)).GetProperty("id").GetGuid(), file.Id);
        Assert.Equal((FileStatus.Active, (long)PngContent.Length, hash), (file.Status, file.SizeBytes, file.Sha256));

        var months = new[] { before, DateTime.Now }.Select(time => time.ToString("yyyy/MM", CultureInfo.InvariantCulture));
        var path = Assert.Single(FilesOnDisk);
        Assert.Contains(path, months.Select(month => $"Catalog/{month}/{file.Id:D}.png"));
        Assert.Equal(PngContent, await File.ReadAllBytesAsync(Path.Combine(_root, path), CancellationToken));

        using var download = await DownloadAsync(_host, file.Id);
        Assert.Equal(PngContent, await download.Content.ReadAsByteArrayAsync(CancellationToken));
    }

    /// <summary>The published test file has no signature of an allowed type, so it stops before the scan. Inside a PDF only ClamAV finds it.</summary>
    [Theory]
    [InlineData(false, "not of the type")]
    [InlineData(true, "malware")]
    public async Task TheEicarFileIsRejectedNeverServedAndNotDeleted(bool isInsideAPdf, string reason)
    {
        var host = StartHost(services => services.DecorateFileStorage(storage => new EncodedFileStorage(storage)));

        using var upload = await UploadAsync(host, Pdf, isInsideAPdf ? Eicar.CreatePdf() : Eicar.CreateFile(), "invoice.pdf");

        Assert.Contains(reason, await ErrorAssert.IsErrorAsync(422, upload), StringComparison.Ordinal);
        await AssertRejectedAsync(host);
    }

    /// <summary>The same PDF without the virus passes, so it is the virus that is refused and not the document.</summary>
    [Fact]
    public async Task ACleanPdfPasses()
    {
        using var upload = await UploadAsync(_host, Pdf, "%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< /Root 1 0 R >>\n%%EOF\n"u8.ToArray(), "invoice.pdf");

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        Assert.Equal(FileStatus.Active, (await ReadOnlyRecordAsync()).Status);
    }

    [Theory]
    [InlineData(Pdf)]
    [InlineData("image/jpeg")]
    public async Task AContentThatIsNotOfItsDeclaredTypeIsRejected(string contentType)
    {
        using var upload = await UploadAsync(_host, contentType, PngContent, "photo.png");

        Assert.Contains(contentType, await ErrorAssert.IsErrorAsync(422, upload), StringComparison.Ordinal);
        await AssertRejectedAsync(_host);
    }

    [Fact]
    public async Task AnOversizeFileIsAnErrorAndLeavesNothing()
    {
        const int limit = 5_242_880;
        byte[] content = [.. HostActions.PngSignature, .. new byte[limit - HostActions.PngSignature.Length], 0];

        using var refused = await UploadAsync(_host, Png, content, "photo.png");

        Assert.Contains($"{limit}", await ErrorAssert.IsErrorAsync(422, refused), StringComparison.Ordinal);
        Assert.Empty(await ReadRecordsAsync());
        Assert.Empty(FilesOnDisk);

        // One byte less is the limit itself.
        using var accepted = await UploadAsync(_host, Png, content[..limit], "photo.png");
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
    }

    /// <summary>The name is a text for people: it is stored and shown as it is, and no part of it reaches the path.</summary>
    [Theory]
    [InlineData("../../../../outside.png")]
    [InlineData(@"..\..\..\..\outside.png")]
    [InlineData("/etc/passwd")]
    [InlineData(@"C:\Windows\System32\drivers\etc\hosts")]
    [InlineData("photo.png.exe")]
    [InlineData("عقد التوريد (نسخة ٢).png")]
    public async Task TheOriginalNameIsKeptAndNeverUsedInThePath(string name)
    {
        var around = FilesAroundTheRoot();

        using var upload = await UploadAsync(_host, Png, PngContent, name);

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var file = await ReadOnlyRecordAsync();
        Assert.Equal(name, file.OriginalName);
        Assert.Matches($"^Catalog/[0-9]{{4}}/[0-9]{{2}}/{file.Id:D}\\.png$", Assert.Single(FilesOnDisk));
        Assert.Equal(around, FilesAroundTheRoot());

        using var download = await DownloadAsync(_host, file.Id);
        Assert.Equal(("attachment", name), (download.Content.Headers.ContentDisposition!.DispositionType, download.Content.Headers.ContentDisposition.FileNameStar));
    }

    /// <summary>ADR-0012: the record is there, the file is not or only a part of it. The job closes the record an hour later and deletes nothing.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(1000)]
    public async Task AfterACrashTheRecordStaysPendingUntilTheJobMarksItAsFailed(int? writtenBytes)
    {
        var crashing = StartHost(services => services.DecorateFileStorage(storage => new CrashingFileStorage(storage, writtenBytes)));

        using var upload = await UploadAsync(crashing, Png, PngContent, "photo.png");

        await ErrorAssert.IsErrorAsync(500, upload);
        var pending = await ReadOnlyRecordAsync();
        var files = FilesOnDisk;
        Assert.Equal(FileStatus.Pending, pending.Status);
        Assert.Equal(writtenBytes is null ? 0 : 1, files.Length);

        // Too early: the upload could still be running.
        await RunCleanupAsync(TimeSpan.FromMinutes(59));
        Assert.Equal(FileStatus.Pending, (await ReadOnlyRecordAsync()).Status);

        await RunCleanupAsync(TimeSpan.FromMinutes(61));
        var failed = await ReadOnlyRecordAsync();
        Assert.Equal((pending.Id, FileStatus.Failed, null), (failed.Id, failed.Status, failed.DeletedAt));
        Assert.Equal(files, FilesOnDisk);

        using var download = await DownloadAsync(_host, failed.Id, TestTokens.CreateAdmin());
        await ErrorAssert.IsErrorAsync(404, download);
    }

    [Fact]
    public async Task TheFileOfAnOrderIsForTheStaffAndItsCustomer()
    {
        var (fileId, owner) = await UploadForAnOrderAsync();

        Assert.Equal(HttpStatusCode.OK, await StatusForAsync(_host, fileId, TestTokens.CreateAdmin()));
        Assert.Equal(HttpStatusCode.OK, await StatusForAsync(_host, fileId, owner));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusForAsync(_host, fileId, await _host.RegisterCustomerAsync("web")));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusForAsync(_host, fileId, token: null));
    }

    /// <summary>ADR-0011: no answer means no access, also for the customer of the order. Only an administrator needs no answer.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnOwningModuleThatCannotAnswerMeansNoAccess(bool isRegistered)
    {
        var (fileId, owner) = await UploadForAnOrderAsync();
        var logs = new LogEventCollector();
        var host = StartHost(services =>
        {
            services.RemoveAll<IFileOwnerAccessChecker>();
            services.AddSingleton<ILogEventSink>(logs);

            if (isRegistered)
            {
                services.AddSingleton<IFileOwnerAccessChecker, BrokenOrders>();
            }
        });

        Assert.Equal(HttpStatusCode.Forbidden, await StatusForAsync(host, fileId, owner));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusForAsync(host, fileId, TestTokens.Create(Guid.NewGuid(), "web", RoleNames.Manager)));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusForAsync(host, fileId, token: null));
        Assert.Equal(isRegistered ? 3 : 0, logs.Entries.Count(entry => entry.Level == LogEventLevel.Error));

        Assert.Equal(HttpStatusCode.OK, await StatusForAsync(host, fileId, TestTokens.CreateAdmin()));
    }

    /// <summary>What stands next to the folder of this test, and one level above it.</summary>
    private string[] FilesAroundTheRoot() =>
        [.. Directory.GetFiles(Path.GetDirectoryName(_root)!).Concat(Directory.GetFiles(AppContext.BaseDirectory)).Order(StringComparer.Ordinal)];

    private HostFactory StartHost(Action<IServiceCollection>? configure = null)
    {
        var host = new HostFactory(
            database.ConnectionString,
            ("FileStorage:RootPath", _root),
            ("FileStorage:ClamAv:Host", clamAv.Host),
            ("FileStorage:ClamAv:Port", clamAv.Port.ToString(CultureInfo.InvariantCulture)))
        {
            ConfigureServices = configure,
        };
        _hosts.Add(host);

        return host;
    }

    private async Task<HttpResponseMessage> UploadAsync(HostFactory host, string contentType, byte[] content, string name)
    {
        using var form = HostActions.NewFile(Modules.Catalog, "Product", _productId, contentType, content, name);

        return await host.SendAsync(HttpMethod.Post, "/api/files", TestTokens.CreateAdmin(), form);
    }

    private async Task<(Guid FileId, string Owner)> UploadForAnOrderAsync()
    {
        var owner = await _host.RegisterCustomerAsync("web");
        using var form = HostActions.NewFile(Modules.Orders, "Order", await _host.CreateOrderAsync(owner, _productId), Png, PngContent, "receipt.png");

        return (await _host.UploadAsync(form), owner);
    }

    private static Task<HttpResponseMessage> DownloadAsync(HostFactory host, Guid fileId, string? token = null) =>
        host.SendAsync(HttpMethod.Get, $"/api/files/{fileId}/content", token);

    private static async Task<HttpStatusCode> StatusForAsync(HostFactory host, Guid fileId, string? token)
    {
        using var response = await DownloadAsync(host, fileId, token);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            await ErrorAssert.IsErrorAsync((int)response.StatusCode, response);
        }

        return response.StatusCode;
    }

    /// <summary>Nobody gets it, an administrator included. It is still on the disk, and the record has its size and hash.</summary>
    private async Task AssertRejectedAsync(HostFactory host)
    {
        var file = await ReadOnlyRecordAsync();
        Assert.Equal((FileStatus.Rejected, null), (file.Status, file.DeletedAt));
        var path = Assert.Single(FilesOnDisk);
        Assert.EndsWith(file.StorageName, path, StringComparison.Ordinal);
        var content = await File.ReadAllBytesAsync(Path.Combine(_root, path), CancellationToken);
        Assert.Equal((content.Length, Convert.ToHexStringLower(SHA256.HashData(content))), (file.SizeBytes, file.Sha256));

        foreach (var token in new[] { null, TestTokens.CreateAdmin() })
        {
            using var download = await DownloadAsync(host, file.Id, token);
            await ErrorAssert.IsErrorAsync(404, download);
        }
    }

    /// <summary>The job as Hangfire calls it, on a host whose clock is ahead.</summary>
    private async Task RunCleanupAsync(TimeSpan later)
    {
        var host = StartHost(services => services.AddSingleton<TimeProvider>(new LaterClock(later)));
        await using var scope = host.Services.CreateAsyncScope();
        await ActivatorUtilities.GetServiceOrCreateInstance<FileJobs>(scope.ServiceProvider).MarkStalePendingAsync(CancellationToken);
    }

    private async Task<FileRecord> ReadOnlyRecordAsync() => Assert.Single(await ReadRecordsAsync());

    /// <summary>The rows of the product of this test, deleted ones included.</summary>
    private async Task<List<FileRecord>> ReadRecordsAsync()
    {
        await using var scope = _host.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<OrderFlowDbContext>().Set<FileRecord>()
            .IgnoreQueryFilters().AsNoTracking().Where(file => file.EntityId == _productId).ToListAsync(CancellationToken);
    }

    private sealed class LaterClock(TimeSpan later) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + later;
    }

    private sealed class BrokenOrders : IFileOwnerAccessChecker
    {
        public string ModuleName => Modules.Orders;

        public Task<bool> CanSeeAsync(string entityName, Guid entityId, CancellationToken cancellationToken = default) =>
            throw new TimeoutException("The orders do not answer.");
    }
}
