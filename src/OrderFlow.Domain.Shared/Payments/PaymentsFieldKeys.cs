using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Payments;

/// <summary>The names of the fields of the Payments module, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class PaymentsFieldKeys
{
    /// <summary>The reference of the payment provider.</summary>
    public static readonly MessageKey ProviderReference = new(Modules.Payments, nameof(ProviderReference), MessageLists.Fields);
}
