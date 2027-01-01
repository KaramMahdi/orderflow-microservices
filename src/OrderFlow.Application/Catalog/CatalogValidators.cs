using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Application.Catalog;

/// <summary>Validates <see cref="CreateCategoryDto"/>.</summary>
public sealed class CreateCategoryValidator : IInputValidator<CreateCategoryDto>
{
    /// <inheritdoc />
    public void Validate(CreateCategoryDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Check.Text(input.Name, CommonFieldKeys.Name, CatalogConstants.CategoryNameMaxLength, CatalogMessageKeys.FieldRequired, CatalogMessageKeys.FieldTooLong);
    }
}

/// <summary>Validates <see cref="CreateProductDto"/>.</summary>
/// <param name="supportedCurrencies">The currencies that a price can have.</param>
public sealed class CreateProductValidator(SupportedCurrencies supportedCurrencies) : IInputValidator<CreateProductDto>
{
    /// <inheritdoc />
    public void Validate(CreateProductDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Sku.Create(input.Sku);
        ProductNameCheck.Validate(input.Name, CommonFieldKeys.Name);
        Check.NotEmpty(input.CategoryId, CatalogFieldKeys.CategoryId, CatalogMessageKeys.FieldRequired);

        var currencies = (input.Prices ?? []).Select(price => supportedCurrencies.Check(InputCheck.ToMoney(price, CatalogFieldKeys.Prices).Currency)).ToList();
        InputCheck.Valid(currencies.Distinct(StringComparer.Ordinal).Count() == currencies.Count, CatalogFieldKeys.Prices);
    }
}

/// <summary>Validates <see cref="RenameProductDto"/>.</summary>
public sealed class RenameProductValidator : IInputValidator<RenameProductDto>
{
    /// <inheritdoc />
    public void Validate(RenameProductDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ProductNameCheck.Validate(input.Name, CommonFieldKeys.Name);
    }
}

/// <summary>Validates <see cref="SetProductImageDto"/>. Whether the file can be the image is checked with its record.</summary>
public sealed class SetProductImageValidator : IInputValidator<SetProductImageDto>
{
    /// <inheritdoc />
    public void Validate(SetProductImageDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Check.NotEmpty(input.FileId, CatalogFieldKeys.FileId, CatalogMessageKeys.FieldRequired);
    }
}

/// <summary>Validates a price.</summary>
/// <param name="supportedCurrencies">The currencies that a price can have.</param>
public sealed class PriceValidator(SupportedCurrencies supportedCurrencies) : IInputValidator<MoneyDto>
{
    /// <inheritdoc />
    public void Validate(MoneyDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        supportedCurrencies.Check(InputCheck.ToMoney(input, CatalogFieldKeys.Price).Currency);
    }
}

/// <summary>Validates <see cref="GetProductsDto"/>.</summary>
public sealed class GetProductsValidator : IInputValidator<GetProductsDto>
{
    /// <inheritdoc />
    public void Validate(GetProductsDto input)
    {
        PagedRequestValidator.ValidatePage(input);
        Check.NotEmpty(input.CategoryId, CatalogFieldKeys.CategoryId, CatalogMessageKeys.FieldRequired);
    }
}

/// <summary>Validates <see cref="SearchProductsDto"/>.</summary>
public sealed class SearchProductsValidator : IInputValidator<SearchProductsDto>
{
    /// <inheritdoc />
    public void Validate(SearchProductsDto input)
    {
        PagedRequestValidator.ValidatePage(input);
        ProductNameCheck.Validate(input.Text, CatalogFieldKeys.Text);

        // A text of tashkeel or tatweel only is empty after the normalization, and an empty prefix matches everything.
        InputCheck.Valid(!string.IsNullOrWhiteSpace(ProductNameNormalizer.Normalize(input.Text!)), CatalogFieldKeys.Text);
    }
}

/// <summary>Validates <see cref="CreateStockItemDto"/>.</summary>
public sealed class CreateStockItemValidator : IInputValidator<CreateStockItemDto>
{
    /// <inheritdoc />
    public void Validate(CreateStockItemDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Check.NotEmpty(input.ProductId, CommonFieldKeys.ProductId, CatalogMessageKeys.FieldRequired);
        InputCheck.Valid(input.OnHand >= 0, CatalogFieldKeys.OnHand);
    }
}

/// <summary>Validates <see cref="AdjustStockDto"/>.</summary>
public sealed class AdjustStockValidator : IInputValidator<AdjustStockDto>
{
    /// <inheritdoc />
    public void Validate(AdjustStockDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        InputCheck.Valid(input.OnHand >= 0, CatalogFieldKeys.OnHand);
    }
}

/// <summary>The rule of a product name, shared by the inputs that carry one.</summary>
internal static class ProductNameCheck
{
    /// <summary>Throws when the name is empty or too long.</summary>
    /// <param name="name">The name.</param>
    /// <param name="field">The field name.</param>
    public static void Validate(string? name, MessageKey field) =>
        Check.Text(name, field, CatalogConstants.ProductNameMaxLength, CatalogMessageKeys.FieldRequired, CatalogMessageKeys.FieldTooLong);
}
