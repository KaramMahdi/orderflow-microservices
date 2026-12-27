using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Files.Dtos;

namespace OrderFlow.Application.Contracts.Files;

/// <summary>The use cases of files: upload, download, their records for the administration, and the cleanup job. Nothing is ever deleted.</summary>
public interface IFileAppService
{
    /// <summary>
    /// Saves a file, checks its content and scans it (ADR-0012). Only a file that passes becomes Active; one that does
    /// not is an error and its record is Rejected.
    /// </summary>
    /// <param name="input">The file and the record it belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<FileDto> UploadAsync(UploadFileDto input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens an Active file. An administrator can open every file, and anyone else, also without signing in, the files of
    /// a record they can see (ADR-0011).
    /// </summary>
    /// <param name="id">The file record id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<FileContentDto> DownloadAsync(Guid id, CancellationToken cancellationToken = default);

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
