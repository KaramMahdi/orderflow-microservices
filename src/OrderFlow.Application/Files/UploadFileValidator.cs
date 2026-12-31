using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Files;

/// <summary>
/// Validates <see cref="UploadFileDto"/>. What fails here leaves no record and no file. The real type of the content is
/// checked later, on the saved file.
/// </summary>
/// <param name="options">The limits.</param>
public sealed class UploadFileValidator(IOptions<FileStorageOptions> options) : IInputValidator<UploadFileDto>
{
    /// <inheritdoc />
    public void Validate(UploadFileDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Check.Text(input.ModuleName, CommonFieldKeys.ModuleName, FileConstants.ModuleNameMaxLength, FilesMessageKeys.FieldRequired, FilesMessageKeys.FieldTooLong);
        Check.Text(input.EntityName, FilesFieldKeys.EntityName, FileConstants.EntityNameMaxLength, FilesMessageKeys.FieldRequired, FilesMessageKeys.FieldTooLong);
        Check.NotEmpty(input.EntityId, FilesFieldKeys.EntityId, FilesMessageKeys.FieldRequired);
        InputCheck.Required(input.Content, FilesFieldKeys.Content);
        Check.Text(input.OriginalName, FilesFieldKeys.OriginalName, FileConstants.OriginalNameMaxLength, FilesMessageKeys.FieldRequired, FilesMessageKeys.FieldTooLong);

        if (!options.Value.AllowedContentTypes.Contains(input.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ErrorException(ErrorCode.ValidationFailed, FilesMessageKeys.ContentTypeNotAllowed, input.ContentType);
        }

        if (input.Content.Length == 0)
        {
            throw new ErrorException(ErrorCode.ValidationFailed, FilesMessageKeys.SizeNotPositive, input.Content.Length);
        }

        if (input.Content.Length > options.Value.MaxUploadBytes)
        {
            throw new ErrorException(ErrorCode.ValidationFailed, FilesMessageKeys.FileTooLarge, options.Value.MaxUploadBytes);
        }
    }
}
