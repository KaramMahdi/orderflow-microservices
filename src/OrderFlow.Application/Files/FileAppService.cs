using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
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

/// <summary>The use cases of file records.</summary>
public sealed class FileAppService(
    IFileRecordRepository fileRecordRepository,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<GetFilesDto> listValidator,
    IOptions<FileStorageOptions> storageOptions,
    IOptions<PagingOptions> pagingOptions,
    TimeProvider timeProvider,
    ILogger<FileAppService> logger) : IFileAppService
{
    /// <inheritdoc />
    public async Task<FileRecordAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.ReadingFileRecord(id);

        var query = fileRecordRepository.GetQueryable().Where(file => file.Id == id).ProjectToType<FileRecordAdminDto>(mapper.Config);
        var file = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, id);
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
        var createdBefore = timeProvider.GetLocalNow().DateTime - storageOptions.Value.PendingTimeout;
        logger.MarkingStaleFiles(createdBefore);

        var stale = fileRecordRepository.GetQueryable()
            .Where(new StalePendingFilesSpecification(createdBefore).ToExpression())
            .OrderBy(file => file.CreationTime)
            .Select(file => file.Id)
            .Take(pagingOptions.Value.MaxPageSize);

        var marked = 0;

        foreach (var id in await queryableExecuter.ToListAsync(stale, cancellationToken).ConfigureAwait(false))
        {
            // Read again: the upload can have finished since the query.
            if (await fileRecordRepository.FindAsync(id, cancellationToken).ConfigureAwait(false) is not { Status: FileStatus.Pending } file)
            {
                continue;
            }

            file.MarkFailed();
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            marked++;
        }

        logger.StaleFilesMarked(marked);
    }
}
