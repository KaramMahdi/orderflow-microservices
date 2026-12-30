using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.ValueObjects;
using Microsoft.Extensions.Options;

namespace OrderFlow.Application.Catalog;

/// <summary>
/// The rule that a price and an order have a currency of the settings (ADR-0003). The domain only knows the format of a code.
/// What was stored before the settings changed stays as it is.
/// </summary>
/// <param name="options">The currencies.</param>
public sealed class SupportedCurrencies(IOptions<CurrencyOptions> options)
{
    /// <summary>The currency codes.</summary>
    public IReadOnlyList<string> All => options.Value.Supported;

    /// <summary>Returns the code in upper case, or throws when it is not valid or not supported.</summary>
    /// <param name="currency">The currency code, in any case.</param>
    public string Check(string? currency)
    {
        var code = Money.NormalizeCurrency(currency);

        return options.Value.Supported.Contains(code, StringComparer.Ordinal)
            ? code
            : throw new ErrorException(ErrorCode.ValidationFailed, CommonMessageKeys.CurrencyNotSupported, code, string.Join(", ", options.Value.Supported));
    }
}
