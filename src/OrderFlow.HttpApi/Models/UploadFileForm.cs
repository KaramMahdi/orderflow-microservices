using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using OrderFlow.Application.Contracts.Files.Dtos;

namespace OrderFlow.HttpApi.Models;

/// <summary>
/// The multipart form of an upload. It gives the file of the form to the application as the plain values of
/// <see cref="UploadFileDto"/>. ASP.NET Core keeps a large file of a form in a temporary file, not in memory, and
/// closes its stream at the end of the request.
/// </summary>
public sealed class UploadFileForm : UploadFileDto
{
    private Stream? _content;

    /// <summary>The file.</summary>
    public IFormFile? File { get; init; }

    /// <inheritdoc />
    [NotInRequest]
    public override string? OriginalName => File?.FileName;

    /// <inheritdoc />
    [NotInRequest]
    public override string? ContentType => File?.ContentType;

    /// <inheritdoc />
    [NotInRequest]
    [ValidateNever]
    public override Stream? Content => _content ??= File?.OpenReadStream();
}
