using Domain.Shared.Layer.Errors;

namespace OrderFlow.Application.Validation;

/// <summary>
/// Checks the input of a use case before anything is read or changed. It checks the input alone; rules that need
/// the stored data belong to the domain managers. Registered for every implementation in this assembly.
/// </summary>
/// <typeparam name="T">The input DTO.</typeparam>
public interface IInputValidator<T>
{
    /// <summary>
    /// Returns when the input is valid; otherwise throws an <see cref="ErrorException"/> with
    /// <see cref="ErrorCode.ValidationFailed"/> for the first problem, because an error carries one message (ADR-0021).
    /// </summary>
    /// <param name="input">The input.</param>
    void Validate(T input);
}
