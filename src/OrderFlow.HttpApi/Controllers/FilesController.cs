using System.Net.Mime;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.HttpApi.Constants;
using OrderFlow.HttpApi.Filters;
using OrderFlow.HttpApi.Models;

namespace OrderFlow.HttpApi.Controllers;

/// <summary>Files that belong to a record, for example the image of a product.</summary>
/// <param name="fileAppService">The files.</param>
[ApiController]
[Route(ApiRoutes.Files.Root)]
public sealed class FilesController(IFileAppService fileAppService) : ControllerBase
{
    /// <summary>Uploads a file for a record. The file is checked and scanned before the answer.</summary>
    /// <param name="input">The file and the record it belongs to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost]
    [EndpointName(OperationIds.UploadFile)]
    [Authorize(PolicyNames.FilesUpload)]
    [EnableRateLimiting(RateLimitPolicies.UploadFile)]
    [Consumes(MediaTypeNames.Multipart.FormData)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<FileDto>> UploadAsync([FromForm] UploadFileForm input, CancellationToken cancellationToken)
    {
        var result = await fileAppService.UploadAsync(input, cancellationToken);

        return CreatedAtAction(nameof(DownloadAsync), new { id = result.Id }, result);
    }

    /// <summary>Downloads a file. Whoever can see its record can open it, so the files of a product are public.</summary>
    /// <param name="id">The file id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Files.Content)]
    [EndpointName(OperationIds.DownloadFile)]
    [AllowAnonymous]
    [NoSniff]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, MediaTypeNames.Application.Octet)]
    public async Task<FileStreamResult> DownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await fileAppService.DownloadAsync(id, cancellationToken);

        // With a name, the response is an attachment.
        return File(result.Content, result.ContentType, result.OriginalName);
    }

    /// <summary>Returns a page of the files of a record, newest first, whatever their status.</summary>
    /// <param name="input">The record and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet]
    [EndpointName(OperationIds.GetFiles)]
    [Authorize(PolicyNames.FilesRead)]
    public async Task<ActionResult<PagedResultDto<FileRecordAdminDto>>> GetListAsync([FromQuery] GetFilesDto input, CancellationToken cancellationToken) =>
        await fileAppService.GetListAsync(input, cancellationToken);

    /// <summary>Returns the record of a file, whatever its status.</summary>
    /// <param name="id">The file id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Files.Item)]
    [EndpointName(OperationIds.GetFile)]
    [Authorize(PolicyNames.FilesRead)]
    public async Task<ActionResult<FileRecordAdminDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await fileAppService.GetAsync(id, cancellationToken);
}
