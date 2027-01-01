using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Localization;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Application.Payments;

/// <summary>Validates <see cref="StartPaymentDto"/>.</summary>
public sealed class StartPaymentValidator : IInputValidator<StartPaymentDto>
{
    /// <inheritdoc />
    public void Validate(StartPaymentDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Check.NotEmpty(input.OrderId, CommonFieldKeys.OrderId, PaymentsMessageKeys.FieldRequired);
    }
}

/// <summary>Validates <see cref="GetOrderPaymentsDto"/>.</summary>
public sealed class GetOrderPaymentsValidator : IInputValidator<GetOrderPaymentsDto>
{
    /// <inheritdoc />
    public void Validate(GetOrderPaymentsDto input)
    {
        PagedRequestValidator.ValidatePage(input);
        Check.NotEmpty(input.OrderId, CommonFieldKeys.OrderId, PaymentsMessageKeys.FieldRequired);
    }
}
