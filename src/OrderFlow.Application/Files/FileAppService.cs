using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Files.Specifications;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Files;

/// <summary>The use cases of file records. Read only, so <see cref="PagedQueryReader"/> does the logging.</summary>
public sealed class FileAppService(
    IFileRecordRepository fileRecordRepository,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<GetFilesDto> listValidator) : IFileAppService
{
    /// <inheritdoc />
    public async Task<FileRecordAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = fileRecordRepository.GetQueryable().Where(file => file.Id == id).ProjectToType<FileRecordAdminDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, FilesMessageKeys.FileNotFound, id);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.FileRecords.ByOwner"/>.</remarks>
    public Task<PagedResultDto<FileRecordAdminDto>> GetListAsync(GetFilesDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        var query = fileRecordRepository.GetQueryable()
            .Where(new FilesOfOwnerSpecification(input.ModuleName!.Trim(), input.EntityName!.Trim(), input.EntityId).ToExpression())
            .OrderByDescending(file => file.CreationTime)
            .ThenBy(file => file.Id);

        return pagedQueryReader.ReadAsync<FileRecord, FileRecordAdminDto>(query, input, cancellationToken);
    }
}
