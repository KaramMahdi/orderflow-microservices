using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Files.Dtos;

namespace OrderFlow.Application.Contracts.Files;

/// <summary>
/// The use cases of file records, for the administration and for the cleanup job. Upload, download and the owner access
/// check come with Milestone 13.
/// </summary>
public interface IFileAppService
{
    /// <summary>Returns the metadata of a file.</summary>
    /// <param name="id">The file record id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<FileRecordAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the files of a business record, newest first.</summary>
    /// <param name="input">The record and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<FileRecordAdminDto>> GetListAsync(GetFilesDto input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the uploads that never finished as Failed (ADR-0012). It deletes nothing. For the cleanup job: running it
    /// again changes nothing.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task MarkStalePendingAsync(CancellationToken cancellationToken = default);
}
