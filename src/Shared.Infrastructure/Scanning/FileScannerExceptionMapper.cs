using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;

namespace Shared.Infrastructure.Scanning;

/// <summary>A scanner that cannot answer is a 503: ClamAV needs time to load its signatures, and the client can try again (ADR-0012).</summary>
internal sealed class FileScannerExceptionMapper : IExceptionMapper
{
    /// <inheritdoc />
    public ErrorException? Map(Exception exception) =>
        exception is FileScannerException ? new ErrorException(ErrorCode.ServiceUnavailable, CommonMessageKeys.ServiceUnavailable) : null;
}
