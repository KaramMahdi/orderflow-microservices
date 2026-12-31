using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Customers;

/// <summary>The names of the fields of the Customers module, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class CustomersFieldKeys
{
    /// <summary>The id of the user.</summary>
    public static readonly MessageKey UserId = new(Modules.Customers, nameof(UserId), MessageLists.Fields);

    /// <summary>The email.</summary>
    public static readonly MessageKey Email = new(Modules.Customers, nameof(Email), MessageLists.Fields);

    /// <summary>The address of a customer.</summary>
    public static readonly MessageKey Address = new(Modules.Customers, nameof(Address), MessageLists.Fields);
}
