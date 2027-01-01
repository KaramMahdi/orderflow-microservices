using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Errors;

namespace Domain.Shared.Layer.Localization;

/// <summary>
/// Generic message keys and those of the shared value objects (<see cref="ValueObjects.Money"/>,
/// <see cref="ValueObjects.Address"/>), in the <see cref="Modules.Common"/> module of the Translations table (ADR-0021).
/// </summary>
public static class CommonMessageKeys
{
    /// <summary>The request cannot be read: a wrong body, or a value of the wrong type.</summary>
    public static readonly MessageKey BadRequest = new(Modules.Common, nameof(BadRequest));

    /// <summary>The user is signed in but not allowed.</summary>
    public static readonly MessageKey Forbidden = new(Modules.Common, nameof(Forbidden));

    /// <summary>The address or the record does not exist.</summary>
    public static readonly MessageKey NotFound = new(Modules.Common, nameof(NotFound));

    /// <summary>The address exists, but not with this HTTP method.</summary>
    public static readonly MessageKey MethodNotAllowed = new(Modules.Common, nameof(MethodNotAllowed));

    /// <summary>The body is in a format that the endpoint does not read.</summary>
    public static readonly MessageKey UnsupportedMediaType = new(Modules.Common, nameof(UnsupportedMediaType));

    /// <summary>The input breaks a rule.</summary>
    public static readonly MessageKey ValidationFailed = new(Modules.Common, nameof(ValidationFailed));

    /// <summary>The user sent too many requests (ADR-0002).</summary>
    public static readonly MessageKey TooManyRequests = new(Modules.Common, nameof(TooManyRequests));

    /// <summary>An unexpected error. The details are in the logs only.</summary>
    public static readonly MessageKey InternalServerError = new(Modules.Common, nameof(InternalServerError));

    /// <summary>The database, Keycloak or another dependency does not answer.</summary>
    public static readonly MessageKey ServiceUnavailable = new(Modules.Common, nameof(ServiceUnavailable));

    /// <summary>The change conflicts with the current data: a concurrent change, a duplicate value or a failed constraint.</summary>
    public static readonly MessageKey Conflict = new(Modules.Common, nameof(Conflict));

    /// <summary>A required field is empty. Arguments: the field name.</summary>
    public static readonly MessageKey FieldRequired = new(Modules.Common, nameof(FieldRequired));

    /// <summary>A field is too long. Arguments: the field name, the maximum length.</summary>
    public static readonly MessageKey FieldTooLong = new(Modules.Common, nameof(FieldTooLong));

    /// <summary>A money amount is negative. Arguments: the amount.</summary>
    public static readonly MessageKey MoneyAmountNegative = new(Modules.Common, nameof(MoneyAmountNegative));

    /// <summary>A money amount has more decimal places than allowed. Arguments: the amount, the maximum decimal places.</summary>
    public static readonly MessageKey MoneyAmountTooPrecise = new(Modules.Common, nameof(MoneyAmountTooPrecise));

    /// <summary>A money amount is above the maximum. Arguments: the amount, the maximum.</summary>
    public static readonly MessageKey MoneyAmountTooLarge = new(Modules.Common, nameof(MoneyAmountTooLarge));

    /// <summary>A currency code is not three letters (ISO 4217). Arguments: the code.</summary>
    public static readonly MessageKey CurrencyCodeInvalid = new(Modules.Common, nameof(CurrencyCodeInvalid));

    /// <summary>A currency is not one that the system supports. Arguments: the code, the supported codes.</summary>
    public static readonly MessageKey CurrencyNotSupported = new(Modules.Common, nameof(CurrencyNotSupported));

    /// <summary>Two amounts in different currencies were combined. Arguments: the two currency codes.</summary>
    public static readonly MessageKey CurrencyMismatch = new(Modules.Common, nameof(CurrencyMismatch));

    /// <summary>A country code is not two letters (ISO 3166-1 alpha-2). Arguments: the code.</summary>
    public static readonly MessageKey CountryCodeInvalid = new(Modules.Common, nameof(CountryCodeInvalid));

    /// <summary>A field has a value that is not allowed. Arguments: the field name.</summary>
    public static readonly MessageKey FieldInvalid = new(Modules.Common, nameof(FieldInvalid));

    /// <summary>The use case needs a signed-in user and there is none.</summary>
    public static readonly MessageKey Unauthorized = new(Modules.Common, nameof(Unauthorized));

    /// <summary>Returns the generic message of a code: the last fallback of the shared error handler (ADR-0021).</summary>
    /// <param name="code">The error code.</param>
    public static MessageKey ForCode(ErrorCode code) => code switch
    {
        ErrorCode.BadRequest => BadRequest,
        ErrorCode.Unauthorized => Unauthorized,
        ErrorCode.Forbidden => Forbidden,
        ErrorCode.NotFound => NotFound,
        ErrorCode.MethodNotAllowed => MethodNotAllowed,
        ErrorCode.Conflict => Conflict,
        ErrorCode.UnsupportedMediaType => UnsupportedMediaType,
        ErrorCode.ValidationFailed => ValidationFailed,
        ErrorCode.TooManyRequests => TooManyRequests,
        ErrorCode.ServiceUnavailable => ServiceUnavailable,
        _ => InternalServerError,
    };
}
