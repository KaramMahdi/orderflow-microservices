using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Orders;

/// <summary>
/// Validates <see cref="CreateOrderDto"/>. The Order checks the same rules again; here they stop a wrong
/// order before the catalog is read and an order number is used.
/// </summary>
public sealed class CreateOrderValidator : IInputValidator<CreateOrderDto>
{
    /// <inheritdoc />
    public void Validate(CreateOrderDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Money.NormalizeCurrency(input.Currency);
        InputCheck.ToAddress(input.DeliveryAddress, nameof(input.DeliveryAddress));

        if (input.Items is null or { Count: 0 })
        {
            throw new ErrorException(ErrorCode.ValidationFailed, OrdersMessageKeys.OrderHasNoItems);
        }

        var productIds = new HashSet<Guid>();

        foreach (var item in input.Items)
        {
            InputCheck.Required(item, nameof(input.Items));
            Check.NotEmpty(item.ProductId, nameof(item.ProductId), OrdersMessageKeys.FieldRequired);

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
        InputCheck.Valid(Enum.IsDefined(input.SortBy), nameof(input.SortBy));
    }
}

/// <summary>Validates <see cref="GetOrdersDto"/>.</summary>
public sealed class GetOrdersValidator : IInputValidator<GetOrdersDto>
{
    /// <inheritdoc />
    public void Validate(GetOrdersDto input)
    {
        GetMyOrdersValidator.ValidateList(input);
        InputCheck.Valid(input.Status is not { } status || Enum.IsDefined(status), nameof(input.Status));
    }
}
