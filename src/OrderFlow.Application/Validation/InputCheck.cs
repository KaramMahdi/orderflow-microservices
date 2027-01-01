using System.Diagnostics.CodeAnalysis;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.ValueObjects;

namespace OrderFlow.Application.Validation;

/// <summary>
/// Checks shared by the validators, and the only way from a shared DTO to its value object: through the factory
/// method, never a mapping, so the rules are written once in the domain.
/// </summary>
internal static class InputCheck
{
    /// <summary>Throws when the value is missing.</summary>
    /// <param name="value">The value.</param>
    /// <param name="field">The key of the field name.</param>
    public static void Required([NotNull] object? value, MessageKey field)
    {
        if (value is null)
        {
            throw new ErrorException(ErrorCode.ValidationFailed, CommonMessageKeys.FieldRequired, field);
        }
    }

    /// <summary>Throws when the condition is false.</summary>
    /// <param name="isValid">The condition.</param>
    /// <param name="field">The key of the field name.</param>
    public static void Valid(bool isValid, MessageKey field)
    {
        if (!isValid)
        {
            throw new ErrorException(ErrorCode.ValidationFailed, CommonMessageKeys.FieldInvalid, field);
        }
    }

    /// <summary>Creates the address, or throws when it is missing or not valid.</summary>
    /// <param name="input">The address.</param>
    /// <param name="field">The key of the field name.</param>
    public static Address ToAddress(AddressDto? input, MessageKey field)
    {
        Required(input, field);

        return Address.Create(input.Street, input.City, input.PostalCode, input.CountryCode);
    }

    /// <summary>Creates the amount, or throws when it is missing or not valid.</summary>
    /// <param name="input">The amount.</param>
    /// <param name="field">The key of the field name.</param>
    public static Money ToMoney(MoneyDto? input, MessageKey field)
    {
        Required(input, field);

        return Money.Create(input.Amount, input.Currency);
    }
}
