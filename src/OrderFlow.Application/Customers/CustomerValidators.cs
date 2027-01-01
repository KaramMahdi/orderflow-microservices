using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Localization;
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
        ValidateDetails(input.Name, input.Email, input.Address);
    }

    /// <summary>The details of a customer, shared with <see cref="UpdateCustomerValidator"/>.</summary>
    /// <param name="name">The name.</param>
    /// <param name="email">The email address.</param>
    /// <param name="address">The address.</param>
    internal static void ValidateDetails(string? name, string? email, AddressDto? address)
    {
        Check.Text(name, CommonFieldKeys.Name, CustomerConstants.NameMaxLength, CustomersMessageKeys.FieldRequired, CustomersMessageKeys.FieldTooLong);
        Email.Create(email);
        InputCheck.ToAddress(address, CustomersFieldKeys.Address);
    }
}

/// <summary>Validates <see cref="UpdateCustomerDto"/>.</summary>
public sealed class UpdateCustomerValidator : IInputValidator<UpdateCustomerDto>
{
    /// <inheritdoc />
    public void Validate(UpdateCustomerDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        RegisterCustomerValidator.ValidateDetails(input.Name, input.Email, input.Address);
    }
}
