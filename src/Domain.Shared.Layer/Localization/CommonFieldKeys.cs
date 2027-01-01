using Domain.Shared.Layer.Constants;

namespace Domain.Shared.Layer.Localization;

/// <summary>The names of the fields that belong to no module or to more than one, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class CommonFieldKeys
{
    /// <summary>The name of a category, a product, a customer or a text.</summary>
    public static readonly MessageKey Name = new(Modules.Common, nameof(Name), MessageLists.Fields);

    /// <summary>The street and the building of an address.</summary>
    public static readonly MessageKey Street = new(Modules.Common, nameof(Street), MessageLists.Fields);

    /// <summary>The city of an address.</summary>
    public static readonly MessageKey City = new(Modules.Common, nameof(City), MessageLists.Fields);

    /// <summary>The postal code of an address.</summary>
    public static readonly MessageKey PostalCode = new(Modules.Common, nameof(PostalCode), MessageLists.Fields);

    /// <summary>The number of a page.</summary>
    public static readonly MessageKey PageNumber = new(Modules.Common, nameof(PageNumber), MessageLists.Fields);

    /// <summary>The number of rows of a page.</summary>
    public static readonly MessageKey PageSize = new(Modules.Common, nameof(PageSize), MessageLists.Fields);

    /// <summary>The id of an order.</summary>
    public static readonly MessageKey OrderId = new(Modules.Common, nameof(OrderId), MessageLists.Fields);

    /// <summary>The id of a product.</summary>
    public static readonly MessageKey ProductId = new(Modules.Common, nameof(ProductId), MessageLists.Fields);

    /// <summary>The module that owns a file or a text.</summary>
    public static readonly MessageKey ModuleName = new(Modules.Common, nameof(ModuleName), MessageLists.Fields);

    /// <summary>The list of a text.</summary>
    public static readonly MessageKey ListName = new(Modules.Common, nameof(ListName), MessageLists.Fields);

    /// <summary>The value of a text.</summary>
    public static readonly MessageKey Value = new(Modules.Common, nameof(Value), MessageLists.Fields);
}
