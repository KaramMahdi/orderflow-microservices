using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Orders;

/// <summary>
/// Validates <see cref="CreateOrderDto"/>. The Order checks the same rules again; here they stop a wrong
/// order before the catalog is read and an order number is used.
/// </summary>
/// <param name="supportedCurrencies">The currencies that an order can have.</param>
public sealed class CreateOrderValidator(SupportedCurrencies supportedCurrencies) : IInputValidator<CreateOrderDto>
{
    /// <inheritdoc />
    public void Validate(CreateOrderDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        supportedCurrencies.Check(input.Currency);
        InputCheck.ToAddress(input.DeliveryAddress, OrdersFieldKeys.DeliveryAddress);

        if (input.Items is null or { Count: 0 })
        {
            throw new ErrorException(ErrorCode.ValidationFailed, OrdersMessageKeys.OrderHasNoItems);
        }

        var productIds = new HashSet<Guid>();

        foreach (var item in input.Items)
        {
            InputCheck.Required(item, OrdersFieldKeys.Items);
            Check.NotEmpty(item.ProductId, CommonFieldKeys.ProductId, OrdersMessageKeys.FieldRequired);

            if (item.Quantity <= 0)
            {
                throw new ErrorException(ErrorCode.ValidationFailed, OrdersMessageKeys.QuantityNotPositive, item.ProductId, item.Quantity);
            }

            if (!productIds.Add(item.ProductId))
            {
                throw new ErrorException(ErrorCode.ValidationFailed, OrdersMessageKeys.DuplicateProduct, item.ProductId);
            }
        }
    }
}

/// <summary>Validates <see cref="GetMyOrdersDto"/>.</summary>
public sealed class GetMyOrdersValidator : IInputValidator<GetMyOrdersDto>
{
    /// <inheritdoc />
    public void Validate(GetMyOrdersDto input) => ValidateList(input);

    /// <summary>The page and the sorting, shared with <see cref="GetOrdersValidator"/>.</summary>
    /// <param name="input">The input.</param>
    internal static void ValidateList(GetMyOrdersDto input)
    {
        PagedRequestValidator.ValidatePage(input);
        InputCheck.Valid(Enum.IsDefined(input.SortBy), OrdersFieldKeys.SortBy);
    }
}

/// <summary>Validates <see cref="GetOrdersDto"/>.</summary>
public sealed class GetOrdersValidator : IInputValidator<GetOrdersDto>
{
    /// <inheritdoc />
    public void Validate(GetOrdersDto input)
    {
        GetMyOrdersValidator.ValidateList(input);
        InputCheck.Valid(input.Status is not { } status || Enum.IsDefined(status), OrdersFieldKeys.Status);
    }
}
