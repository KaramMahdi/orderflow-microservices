using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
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
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<GetFilesDto> listValidator,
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
}
