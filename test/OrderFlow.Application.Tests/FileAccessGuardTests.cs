using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using OrderFlow.Application.Files;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Domain.Files;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace OrderFlow.Application.Tests;

/// <summary>What a failure of the owning module means for the access to a file (ADR-0011).</summary>
public sealed class FileAccessGuardTests
{
    private static readonly FileRecord File =
        FileRecord.CreatePending("a.pdf", "application/pdf", ".pdf", Modules.Orders, "Order", Guid.CreateVersion7(), TimeProvider.System);

    [Fact]
    public async Task AModuleThatFailsMeansNoAccess()
    {
        var guard = GuardWith(new FailingChecker(new InvalidOperationException()));

        await ErrorAssert.ThrowsAsync(ErrorCode.Forbidden, CommonMessageKeys.Forbidden, () => guard.EnsureCanOpenAsync(File, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ACancelledRequestIsNotADenial()
    {
        var guard = GuardWith(new FailingChecker(new OperationCanceledException()));

        await Assert.ThrowsAsync<OperationCanceledException>(() => guard.EnsureCanOpenAsync(File, new CancellationToken(canceled: true)));
    }

    private static FileAccessGuard GuardWith(IFileOwnerAccessChecker checker) =>
        new([checker], new FakeRequestContext(Guid.CreateVersion7()), NullLogger<FileAccessGuard>.Instance);

    private sealed class FailingChecker(Exception exception) : IFileOwnerAccessChecker
    {
        public string ModuleName => Modules.Orders;

        public Task<bool> CanSeeAsync(string entityName, Guid entityId, CancellationToken cancellationToken = default) => throw exception;
    }
}
