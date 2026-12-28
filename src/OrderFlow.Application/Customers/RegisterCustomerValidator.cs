using Domain.Shared.Layer.DomainModel;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Shared.Customers;

namespace OrderFlow.Application.Customers;

/// <summary>Validates <see cref="RegisterCustomerDto"/>.</summary>
public sealed class RegisterCustomerValidator : IInputValidator<RegisterCustomerDto>
{
    /// <inheritdoc />
    public void Validate(RegisterCustomerDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Check.Text(input.Name, nameof(input.Name), CustomerConstants.NameMaxLength, CustomersMessageKeys.FieldRequired, CustomersMessageKeys.FieldTooLong);
        Email.Create(input.Email);
        InputCheck.ToAddress(input.Address, nameof(input.Address));
    }
}
