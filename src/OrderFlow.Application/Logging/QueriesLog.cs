using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of the shared readers of pages and exports.</summary>
internal static partial class QueriesLog
{
    [LoggerMessage(EventId = LogEventRanges.Queries + 1, Level = LogLevel.Debug, Message = "Read {ItemType}: page {PageNumber} of size {PageSize} has {ItemCount} of {TotalCount} rows")]
    public static partial void PageRead(this ILogger logger, string itemType, int pageNumber, int pageSize, int itemCount, int totalCount);

    [LoggerMessage(EventId = LogEventRanges.Queries + 2, Level = LogLevel.Debug, Message = "Read an export batch of {ItemCount} {ItemType}")]
    public static partial void ExportBatchRead(this ILogger logger, string itemType, int itemCount);
}
