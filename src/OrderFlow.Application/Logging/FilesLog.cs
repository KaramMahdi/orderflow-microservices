using Domain.Shared.Layer.Constants;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Application.Logging;

/// <summary>The log messages of Files. Ids, types, sizes and durations: never the content or the name of a file (ADR-0011).</summary>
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

    [LoggerMessage(EventId = LogEventRanges.Files + 7, Level = LogLevel.Information, Message = "Uploading file {FileId} of {SizeBytes} bytes for owner {OwnerId} in {ModuleName}")]
    public static partial void UploadingFile(this ILogger logger, Guid fileId, long sizeBytes, Guid ownerId, string moduleName);

    [LoggerMessage(EventId = LogEventRanges.Files + 8, Level = LogLevel.Information, Message = "File {FileId} written: {SizeBytes} bytes in {ElapsedMs} ms")]
    public static partial void FileWritten(this ILogger logger, Guid fileId, long sizeBytes, double elapsedMs);

    [LoggerMessage(EventId = LogEventRanges.Files + 9, Level = LogLevel.Information, Message = "File {FileId} scanned in {ElapsedMs} ms, clean: {IsClean}")]
    public static partial void FileScanned(this ILogger logger, Guid fileId, double elapsedMs, bool isClean);

    [LoggerMessage(EventId = LogEventRanges.Files + 10, Level = LogLevel.Information, Message = "File {FileId} is Active")]
    public static partial void FileActivated(this ILogger logger, Guid fileId);

    [LoggerMessage(EventId = LogEventRanges.Files + 11, Level = LogLevel.Warning, Message = "File {FileId} rejected: its content is not of the declared type {ContentType}")]
    public static partial void FileContentMismatch(this ILogger logger, Guid fileId, string contentType);

    [LoggerMessage(EventId = LogEventRanges.Files + 12, Level = LogLevel.Warning, Message = "File {FileId} rejected: the scanner found {ThreatName}")]
    public static partial void FileInfected(this ILogger logger, Guid fileId, string? threatName);

    [LoggerMessage(EventId = LogEventRanges.Files + 13, Level = LogLevel.Information, Message = "Opening file {FileId}")]
    public static partial void OpeningFile(this ILogger logger, Guid fileId);

    [LoggerMessage(EventId = LogEventRanges.Files + 14, Level = LogLevel.Information, Message = "File {FileId} opened: {SizeBytes} bytes")]
    public static partial void FileOpened(this ILogger logger, Guid fileId, long sizeBytes);

    [LoggerMessage(EventId = LogEventRanges.Files + 15, Level = LogLevel.Error, Message = "{ModuleName} could not say whether the user can see {EntityName} {OwnerId}, so the access is denied")]
    public static partial void FileOwnerDidNotAnswer(this ILogger logger, Exception exception, string moduleName, string entityName, Guid ownerId);

    [LoggerMessage(EventId = LogEventRanges.Files + 16, Level = LogLevel.Information, Message = "Stale file {FileId} marked as Failed")]
    public static partial void StaleFileMarked(this ILogger logger, Guid fileId);
}
