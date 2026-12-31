using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Files;

/// <summary>Validates <see cref="GetFilesDto"/>.</summary>
public sealed class GetFilesValidator : IInputValidator<GetFilesDto>
{
    /// <inheritdoc />
    public void Validate(GetFilesDto input)
    {
        PagedRequestValidator.ValidatePage(input);
        Check.Text(input.ModuleName, CommonFieldKeys.ModuleName, FileConstants.ModuleNameMaxLength, FilesMessageKeys.FieldRequired, FilesMessageKeys.FieldTooLong);
        Check.Text(input.EntityName, FilesFieldKeys.EntityName, FileConstants.EntityNameMaxLength, FilesMessageKeys.FieldRequired, FilesMessageKeys.FieldTooLong);
        Check.NotEmpty(input.EntityId, FilesFieldKeys.EntityId, FilesMessageKeys.FieldRequired);
    }
}
