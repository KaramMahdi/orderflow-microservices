using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Files. File ids, sizes and durations only: never the content or the name of a file (ADR-0011).</summary>
internal static partial class FilesLog
{
    [LoggerMessage(EventId = LogEventRanges.Files + 1, Level = LogLevel.Information, Message = "Reading the record of file {FileId}")]
    public static partial void ReadingFileRecord(this ILogger logger, Guid fileId);

    [LoggerMessage(EventId = LogEventRanges.Files + 2, Level = LogLevel.Information, Message = "Record of file {FileId} read")]
    public static partial void FileRecordRead(this ILogger logger, Guid fileId);

    [LoggerMessage(EventId = LogEventRanges.Files + 3, Level = LogLevel.Information, Message = "Listing the files of owner {OwnerId}")]
    public static partial void ListingFileRecords(this ILogger logger, Guid ownerId);

    [LoggerMessage(EventId = LogEventRanges.Files + 4, Level = LogLevel.Information, Message = "{ItemCount} of {TotalCount} files of owner {OwnerId} listed")]
    public static partial void FileRecordsListed(this ILogger logger, Guid ownerId, int itemCount, int totalCount);

    [LoggerMessage(EventId = LogEventRanges.Files + 5, Level = LogLevel.Information, Message = "Marking the files that are Pending since before {CreatedBefore} as Failed")]
    public static partial void MarkingStaleFiles(this ILogger logger, DateTime createdBefore);

    [LoggerMessage(EventId = LogEventRanges.Files + 6, Level = LogLevel.Information, Message = "{FileCount} stale Pending files marked as Failed")]
    public static partial void StaleFilesMarked(this ILogger logger, int fileCount);
}
