using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.Storage;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Files.Specifications;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Files;

/// <summary>The use cases of files.</summary>
public sealed class FileAppService(
    IFileRecordRepository fileRecordRepository,
    IFileStorage fileStorage,
    IFileScanner fileScanner,
    FileAccessGuard fileAccessGuard,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<UploadFileDto> uploadValidator,
    IInputValidator<GetFilesDto> listValidator,
    IOptions<FileStorageOptions> storageOptions,
    IOptions<PagingOptions> pagingOptions,
    TimeProvider timeProvider,
    ILogger<FileAppService> logger) : IFileAppService
{
    /// <inheritdoc />
    /// <remarks>
    /// When a step fails, for example because ClamAV does not answer, the record stays Pending and the cleanup job marks it
    /// as Failed. The type and the malware are checked on the saved file: what is checked is what will be served.
    /// </remarks>
    public async Task<FileDto> UploadAsync(UploadFileDto input, CancellationToken cancellationToken = default)
    {
        uploadValidator.Validate(input);

        var (moduleName, entityName) = (input.ModuleName!.Trim(), input.EntityName!.Trim());
        await fileAccessGuard.EnsureOwnerExistsAsync(moduleName, entityName, input.EntityId, cancellationToken).ConfigureAwait(false);

        // The names of the path come from the known type and the known module, never from the user.
        var type = FileType.Find(input.ContentType)!;
        var file = FileRecord.CreatePending(input.OriginalName, type.ContentType, type.Extension, moduleName, entityName, input.EntityId, timeProvider);
        await fileRecordRepository.InsertAsync(file, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.UploadingFile(file.Id, input.Content!.Length, file.EntityId, file.ModuleName);

        var startedAt = timeProvider.GetTimestamp();
        var written = await fileStorage.SaveAsync(file.RelativePath, input.Content, cancellationToken).ConfigureAwait(false);
        var elapsed = timeProvider.GetElapsedTime(startedAt);
        logger.FileWritten(file.Id, written.Size, elapsed.TotalMilliseconds);

        if (await FindRefusalAsync(file, type, cancellationToken).ConfigureAwait(false) is { } refusal)
        {
            file.Reject(written.Size, written.Sha256);
            await LeavePendingAsync(file, cancellationToken).ConfigureAwait(false);

            throw refusal;
        }

        file.MarkActive(written.Size, written.Sha256);
        await LeavePendingAsync(file, cancellationToken).ConfigureAwait(false);
        logger.FileActivated(file.Id);

        return mapper.Map<FileDto>(file);
    }

    /// <inheritdoc />
    public async Task<FileContentDto> DownloadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.OpeningFile(id);

        var query = fileRecordRepository.GetQueryable().Where(file => file.Id == id);
        var file = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);
        await fileAccessGuard.EnsureCanOpenAsync(file, cancellationToken).ConfigureAwait(false);

        // Only an Active file is served (ADR-0012).
        if (file.Status != FileStatus.Active)
        {
            throw NotFound(id);
        }

        var content = await fileStorage.OpenReadAsync(file.RelativePath, cancellationToken).ConfigureAwait(false);
        logger.FileOpened(id, file.SizeBytes);

        return new FileContentDto { OriginalName = file.OriginalName, ContentType = file.ContentType, Content = content };
    }

    /// <inheritdoc />
    public async Task<FileRecordAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.ReadingFileRecord(id);

        var query = fileRecordRepository.GetQueryable().Where(file => file.Id == id).ProjectToType<FileRecordAdminDto>(mapper.Config);
        var file = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw NotFound(id);
        logger.FileRecordRead(id);

        return file;
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.FileRecords.ByOwner"/>.</remarks>
    public async Task<PagedResultDto<FileRecordAdminDto>> GetListAsync(GetFilesDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);
        logger.ListingFileRecords(input.EntityId);

        var query = fileRecordRepository.GetQueryable()
            .Where(new FilesOfOwnerSpecification(input.ModuleName!.Trim(), input.EntityName!.Trim(), input.EntityId).ToExpression())
            .OrderByDescending(file => file.CreationTime)
            .ThenBy(file => file.Id);

        var page = await pagedQueryReader.ReadAsync<FileRecord, FileRecordAdminDto>(query, input, cancellationToken).ConfigureAwait(false);
        logger.FileRecordsListed(input.EntityId, page.Items.Count, page.TotalCount);

        return page;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Index: <see cref="Domain.Shared.Persistence.IndexNames.FileRecords.PendingByCreationTime"/>. One run takes the
    /// oldest files, at most as many as the largest page; the next run takes the rest.
    /// </remarks>
    public async Task MarkStalePendingAsync(CancellationToken cancellationToken = default)
    {
        var createdBefore = timeProvider.GetLocalNow().DateTime - TimeSpan.FromMinutes(storageOptions.Value.PendingTimeoutMinutes);
        logger.MarkingStaleFiles(createdBefore);

        var stale = fileRecordRepository.GetQueryable()
            .Where(new StalePendingFilesSpecification(createdBefore).ToExpression())
            .OrderBy(file => file.CreationTime)
            .Take(pagingOptions.Value.MaxPageSize);

        var marked = 0;

        foreach (var file in await queryableExecuter.ToListAsync(stale, cancellationToken).ConfigureAwait(false))
        {
            file.MarkFailed();

            // The upload can have finished since the query. Then its result stays.
            if (await fileRecordRepository.TryLeavePendingAsync(file, cancellationToken).ConfigureAwait(false))
            {
                marked++;
            }
        }

        logger.StaleFilesMarked(marked);
    }

    /// <summary>Returns why the saved content is not allowed, or null when it is.</summary>
    private async Task<ErrorException?> FindRefusalAsync(FileRecord file, FileType type, CancellationToken cancellationToken)
    {
        var content = await fileStorage.OpenReadAsync(file.RelativePath, cancellationToken).ConfigureAwait(false);

        await using (content.ConfigureAwait(false))
        {
            var start = new byte[type.SignatureLength];
            var length = await content.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);

            if (!type.Matches(start.AsSpan(0, length)))
            {
                logger.FileContentMismatch(file.Id, type.ContentType);

                return new ErrorException(ErrorCode.ValidationFailed, FilesMessageKeys.ContentTypeMismatch, type.ContentType);
            }

            content.Position = 0;

            var startedAt = timeProvider.GetTimestamp();
            var scan = await fileScanner.ScanAsync(content, cancellationToken).ConfigureAwait(false);
            var elapsed = timeProvider.GetElapsedTime(startedAt);
            logger.FileScanned(file.Id, elapsed.TotalMilliseconds, scan.IsClean);

            if (!scan.IsClean)
            {
                logger.FileInfected(file.Id, scan.ThreatName);

                return new ErrorException(ErrorCode.ValidationFailed, FilesMessageKeys.FileInfected);
            }
        }

        return null;
    }

    /// <summary>Saves the result of an upload. An upload that took so long that the job marked it as Failed stays Failed.</summary>
    private async Task LeavePendingAsync(FileRecord file, CancellationToken cancellationToken)
    {
        if (!await fileRecordRepository.TryLeavePendingAsync(file, cancellationToken).ConfigureAwait(false))
        {
            throw new ErrorException(ErrorCode.Conflict, FilesMessageKeys.FileNotPending, file.Id, FileStatus.Failed);
        }
    }

    private static ErrorException NotFound(Guid id) => new(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, id);
}
