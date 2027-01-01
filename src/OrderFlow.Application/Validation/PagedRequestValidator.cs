using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Application.Validation;

/// <summary>Validates the page of a list query. A page size above the maximum is not an error: it is lowered (ADR-0006).</summary>
public sealed class PagedRequestValidator : IInputValidator<PagedRequestDto>
{
    /// <inheritdoc />
    public void Validate(PagedRequestDto input) => ValidatePage(input);

    /// <summary>The same check, for the validators of the inputs that derive from <see cref="PagedRequestDto"/>.</summary>
    /// <param name="input">The page.</param>
    internal static void ValidatePage(PagedRequestDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        InputCheck.Valid(input.PageNumber >= PagedRequestDto.FirstPageNumber, CommonFieldKeys.PageNumber);
        InputCheck.Valid(input.PageSize is null or > 0, CommonFieldKeys.PageSize);
    }
}
