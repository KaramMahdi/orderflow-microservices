using System.Security.Cryptography;
using System.Text;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Files;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests.Integration;

/// <summary>Upload and download on SQL Server and a real folder (ADR-0011, ADR-0012). Only ClamAV is replaced.</summary>
[Collection(SqlServerGroup.Name)]
public sealed class FileServiceTests(SqlServerFixture sqlServer) : IAsyncDisposable
{
    private const string Pdf = "application/pdf";
    private const string Png = "image/png";
    private const string Product = "Product";
    private const string Order = "Order";

    private static readonly byte[] PdfContent = Encoding.ASCII.GetBytes("%PDF-1.7 a small document");

    private readonly ApplicationHost _host = new(sqlServer, Guid.CreateVersion7()) { Roles = [RoleNames.Admin] };

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task ACleanFileBecomesActiveAndIsServedUnchanged()
    {
        const string name = "../عقد التوريد.pdf";
        var productId = await CreateProductAsync();

        var file = await UploadAsync(productId, name: name);

        var record = await FindRecordAsync(file.Id);
        var hash = Convert.ToHexStringLower(SHA256.HashData(PdfContent));
        Assert.Equal((name, Pdf, (long)PdfContent.Length, hash), (file.OriginalName, file.ContentType, file.SizeBytes, file.Sha256));
        Assert.Equal((FileStatus.Active, name, (long)PdfContent.Length, hash), (record.Status, record.OriginalName, record.SizeBytes, record.Sha256));
        Assert.Equal((_host.UserId, $"{file.Id}.pdf"), (record.LastModifierId, record.StorageName));
        Assert.Matches("^Catalog/[0-9]{4}/[0-9]{2}$", record.StoragePath);
        Assert.Equal(PdfContent.Length, _host.Scanner.ScannedBytes);
        Assert.Equal(PdfContent, await File.ReadAllBytesAsync(PathOf(record), CancellationToken));

        var download = await DownloadAsync(_host, file.Id);
        Assert.Equal((name, Pdf), (download.OriginalName, download.ContentType));
        Assert.Equal(PdfContent, download.Content);
    }

    [Fact]
    public async Task AContentThatIsNotOfItsDeclaredTypeIsRejected()
    {
        var productId = await CreateProductAsync();

        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.ContentTypeMismatch, () => UploadAsync(productId, contentType: Png));

        // Shorter than the signature.
        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.ContentTypeMismatch, () => UploadAsync(productId, content: PdfContent[..3]));

        Assert.All(await ReadRecordsOfAsync(productId), record => Assert.Equal(FileStatus.Rejected, record.Status));
        Assert.Equal(0, _host.Scanner.ScannedBytes);
    }

    [Fact]
    public async Task AnInfectedFileIsRejectedNeverServedAndNotDeleted()
    {
        var productId = await CreateProductAsync();
        _host.Scanner.FindThreatAsync = () => Task.FromResult<string?>("Eicar-Test-Signature");

        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.FileInfected, () => UploadAsync(productId));

        var record = Assert.Single(await ReadRecordsOfAsync(productId));
        Assert.Equal((FileStatus.Rejected, (long)PdfContent.Length, Convert.ToHexStringLower(SHA256.HashData(PdfContent))), (record.Status, record.SizeBytes, record.Sha256));
        Assert.True(File.Exists(PathOf(await FindRecordAsync(record.Id))));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, () => DownloadAsync(_host, record.Id));
    }

    /// <summary>No scan, no Active file. The record stays Pending, and the cleanup job marks it as Failed later.</summary>
    [Fact]
    public async Task WithoutTheScannerTheFileStaysPendingAndIsNotServed()
    {
        var productId = await CreateProductAsync();
        _host.Scanner.FindThreatAsync = () => throw new TimeoutException();

        await Assert.ThrowsAsync<TimeoutException>(() => UploadAsync(productId));

        var record = Assert.Single(await ReadRecordsOfAsync(productId));
        Assert.Equal(FileStatus.Pending, record.Status);
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, () => DownloadAsync(_host, record.Id));
    }

    [Fact]
    public async Task ARefusedInputLeavesNoRecord()
    {
        await using var host = new ApplicationHost(sqlServer, _host.UserId, ("FileStorage:MaxUploadBytes", "10")) { Roles = _host.Roles };
        var productId = await CreateProductAsync();

        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.FileTooLarge, () => UploadAsync(host, Modules.Catalog, Product, productId, content: PdfContent[..11]));
        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.SizeNotPositive, () => UploadAsync(productId, content: []));
        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.ContentTypeNotAllowed, () => UploadAsync(productId, contentType: "text/html"));
        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.FieldRequired, () => UploadAsync(productId, name: " "));
        Assert.Empty(await ReadRecordsOfAsync(productId));

        // Exactly the limit is allowed.
        await UploadAsync(host, Modules.Catalog, Product, productId, content: PdfContent[..10]);
    }

    /// <summary>The module name is a folder of the path, so only a known one gets so far.</summary>
    [Theory]
    [InlineData(Modules.Catalog, Product)]
    [InlineData(Modules.Catalog, Order)]
    [InlineData(Modules.Orders, Order)]
    [InlineData(Modules.Payments, "Payment")]
    [InlineData("../..", Product)]
    [InlineData("catalog", Product)]
    public async Task AFileNeedsAnExistingRecord(string moduleName, string entityName)
    {
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, FilesMessageKeys.OwnerNotFound, () => UploadAsync(_host, moduleName, entityName, Guid.CreateVersion7()));
    }

    [Fact]
    public async Task EveryoneOpensTheFileOfAProduct()
    {
        var file = await UploadAsync(await CreateProductAsync());
        await using var anonymous = new ApplicationHost(sqlServer, userId: null);

        Assert.Equal(PdfContent, (await DownloadAsync(anonymous, file.Id)).Content);
    }

    [Fact]
    public async Task AProductShowsTheImageThatWasUploadedForIt()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
        var productId = await CreateProductAsync();
        var (first, second) = (await UploadAsync(productId, Png, png), await UploadAsync(productId, Png, png));

        await SetImageAsync(productId, first.Id);
        await SetImageAsync(productId, second.Id);

        Assert.Equal(second.Id, (await _host.CallAsync((IProductAppService service) => service.GetAsync(productId, CancellationToken))).ImageFileId);

        // Nothing is deleted: the old image is still there.
        Assert.Equal(png, (await DownloadAsync(_host, first.Id)).Content);
    }

    [Fact]
    public async Task AFileThatIsNoImageOfTheProductIsRefused()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
        var productId = await CreateProductAsync();
        var ofAnother = await UploadAsync(await CreateProductAsync(), Png, png);
        var pdf = await UploadAsync(productId);
        _host.Scanner.FindThreatAsync = () => Task.FromResult<string?>("Eicar-Test-Signature");
        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, FilesMessageKeys.FileInfected, () => UploadAsync(productId, Png, png));
        var infected = (await ReadRecordsOfAsync(productId)).Single(record => record.Status == FileStatus.Rejected);

        foreach (var fileId in new[] { ofAnother.Id, pdf.Id, infected.Id })
        {
            await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, CatalogMessageKeys.ImageNotUsable, () => SetImageAsync(productId, fileId));
        }

        await ErrorAssert.ThrowsAsync(ErrorCode.ValidationFailed, CatalogMessageKeys.FieldRequired, () => SetImageAsync(productId, Guid.Empty));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, () => SetImageAsync(productId, Guid.CreateVersion7()));
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, () => SetImageAsync(Guid.CreateVersion7(), ofAnother.Id));
        Assert.Null((await _host.CallAsync((IProductAppService service) => service.GetAsync(productId, CancellationToken))).ImageFileId);
    }

    [Fact]
    public async Task OnlyTheStaffAndTheOwnerOpenTheFileOfAnOrder()
    {
        await using var owner = new ApplicationHost(sqlServer, Guid.CreateVersion7()) { Roles = [RoleNames.Customer] };
        await using var otherCustomer = new ApplicationHost(sqlServer, Guid.CreateVersion7()) { Roles = [RoleNames.Customer] };
        await using var notRegistered = new ApplicationHost(sqlServer, Guid.CreateVersion7()) { Roles = [RoleNames.Customer] };
        await using var manager = new ApplicationHost(sqlServer, Guid.CreateVersion7()) { Roles = [RoleNames.Manager] };
        await using var anonymous = new ApplicationHost(sqlServer, userId: null);
        await owner.RegisterCustomerAsync();
        await otherCustomer.RegisterCustomerAsync();
        var order = await owner.PlaceOrderAsync((await _host.CreateProductForSaleAsync(onHand: 5), 1));

        var file = await UploadAsync(_host, Modules.Orders, Order, order.Id);

        Assert.Equal(PdfContent, (await DownloadAsync(_host, file.Id)).Content);
        Assert.Equal(PdfContent, (await DownloadAsync(manager, file.Id)).Content);
        Assert.Equal(PdfContent, (await DownloadAsync(owner, file.Id)).Content);
        await ErrorAssert.ThrowsAsync(ErrorCode.Forbidden, CommonMessageKeys.Forbidden, () => DownloadAsync(otherCustomer, file.Id));
        await ErrorAssert.ThrowsAsync(ErrorCode.Forbidden, CommonMessageKeys.Forbidden, () => DownloadAsync(notRegistered, file.Id));
        await ErrorAssert.ThrowsAsync(ErrorCode.Unauthorized, CommonMessageKeys.Unauthorized, () => DownloadAsync(anonymous, file.Id));
    }

    /// <summary>A module without a checker cannot answer: nobody but an administrator gets the file.</summary>
    [Fact]
    public async Task AnOwnerThatCannotAnswerMeansNoAccess()
    {
        await using var manager = new ApplicationHost(sqlServer, Guid.CreateVersion7()) { Roles = [RoleNames.Manager] };
        var record = FileRecord.CreatePending("a.pdf", Pdf, ".pdf", Modules.Payments, "Payment", Guid.CreateVersion7(), _host.Clock);
        record.MarkActive(PdfContent.Length, Convert.ToHexStringLower(SHA256.HashData(PdfContent)));
        await _host.InsertAsync(record);
        var path = PathOf(record);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, PdfContent, CancellationToken);

        await ErrorAssert.ThrowsAsync(ErrorCode.Forbidden, CommonMessageKeys.Forbidden, () => DownloadAsync(manager, record.Id));
        Assert.Equal(PdfContent, (await DownloadAsync(_host, record.Id)).Content);
        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, () => DownloadAsync(_host, Guid.CreateVersion7()));
    }

    /// <summary>The cleanup job was faster: the record stays Failed, and the upload says so.</summary>
    [Fact]
    public async Task AnUploadThatTookTooLongLosesAgainstTheJob()
    {
        var productId = await CreateProductAsync();
        _host.Scanner.FindThreatAsync = async () =>
        {
            _host.Clock.Shift = TimeSpan.FromMinutes(61);
            await MarkStaleAsync();

            return null;
        };

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, FilesMessageKeys.FileNotPending, () => UploadAsync(productId));

        Assert.Equal(FileStatus.Failed, Assert.Single(await ReadRecordsOfAsync(productId)).Status);
    }

    /// <summary>The upload finishes after the job read the record and before the job changes it: the file stays Active.</summary>
    [Fact]
    public async Task TheJobLosesAgainstAnUploadThatFinishes()
    {
        var file = FileRecord.CreatePending("a.pdf", Pdf, ".pdf", Modules.Catalog, Product, Guid.CreateVersion7(), _host.Clock);
        _host.Clock.Shift = TimeSpan.FromMinutes(-61);
        await _host.InsertAsync(file);
        _host.Clock.Shift = TimeSpan.Zero;
        file.MarkActive(PdfContent.Length, Convert.ToHexStringLower(SHA256.HashData(PdfContent)));
        var finished = false;
        _host.Gate.BeforeNext(
            statement => statement.Contains("FROM [FileRecords]", StringComparison.Ordinal),
            async () => finished = await _host.CallAsync((IFileRecordRepository repository) => repository.TryLeavePendingAsync(file, CancellationToken)));

        await MarkStaleAsync();

        Assert.True(finished);
        var record = await FindRecordAsync(file.Id);
        Assert.Equal((FileStatus.Active, (long)PdfContent.Length), (record.Status, record.SizeBytes));
    }

    private static string PathOf(FileRecord record) => Path.Combine(ApplicationHost.FilesRoot, record.RelativePath);

    private static async Task<FileDto> UploadAsync(
        ApplicationHost host, string moduleName, string entityName, Guid entityId, string contentType = Pdf, byte[]? content = null, string name = "a.pdf")
    {
        using var stream = new MemoryStream(content ?? PdfContent);
        var input = new UploadFileDto { ModuleName = moduleName, EntityName = entityName, EntityId = entityId, OriginalName = name, ContentType = contentType, Content = stream };

        return await host.CallAsync((IFileAppService service) => service.UploadAsync(input, CancellationToken));
    }

    private static async Task<(string OriginalName, string ContentType, byte[] Content)> DownloadAsync(ApplicationHost host, Guid id)
    {
        var file = await host.CallAsync((IFileAppService service) => service.DownloadAsync(id, CancellationToken));
        await using var content = file.Content;
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, CancellationToken);

        return (file.OriginalName, file.ContentType, copy.ToArray());
    }

    private Task<FileDto> UploadAsync(Guid productId, string contentType = Pdf, byte[]? content = null, string name = "a.pdf") =>
        UploadAsync(_host, Modules.Catalog, Product, productId, contentType, content, name);

    private Task<ProductAdminDto> SetImageAsync(Guid productId, Guid fileId) =>
        _host.CallAsync((IProductAppService service) => service.SetImageAsync(productId, new SetProductImageDto { FileId = fileId }, CancellationToken));

    private async Task<Guid> CreateProductAsync() => (await _host.CreateProductAsync()).Id;

    private Task MarkStaleAsync() => _host.CallAsync((IFileAppService service) => service.MarkStalePendingAsync(CancellationToken));

    private async Task<FileRecord> FindRecordAsync(Guid id) =>
        (await _host.CallAsync((IFileRecordRepository repository) => repository.FindAsync(id, CancellationToken)))!;

    private async Task<IReadOnlyList<FileRecordAdminDto>> ReadRecordsOfAsync(Guid productId) =>
        (await _host.CallAsync((IFileAppService service) => service.GetListAsync(
            new GetFilesDto { ModuleName = Modules.Catalog, EntityName = Product, EntityId = productId }, CancellationToken))).Items;
}
