using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Catalog;

/// <summary>The names of the fields of the Catalog module, as values of a message: the reader sees them in the language of the message (ADR-0021).</summary>
public static class CatalogFieldKeys
{
    /// <summary>The id of a category.</summary>
    public static readonly MessageKey CategoryId = new(Modules.Catalog, nameof(CategoryId), MessageLists.Fields);

    /// <summary>The prices of a product.</summary>
    public static readonly MessageKey Prices = new(Modules.Catalog, nameof(Prices), MessageLists.Fields);

    /// <summary>One price of a product.</summary>
    public static readonly MessageKey Price = new(Modules.Catalog, nameof(Price), MessageLists.Fields);

    /// <summary>The quantity in the warehouse.</summary>
    public static readonly MessageKey OnHand = new(Modules.Catalog, nameof(OnHand), MessageLists.Fields);

    /// <summary>The id of the file that becomes the image.</summary>
    public static readonly MessageKey FileId = new(Modules.Catalog, nameof(FileId), MessageLists.Fields);

    /// <summary>The id of the file of the image.</summary>
    public static readonly MessageKey ImageFileId = new(Modules.Catalog, nameof(ImageFileId), MessageLists.Fields);

    /// <summary>The text of a search.</summary>
    public static readonly MessageKey Text = new(Modules.Catalog, nameof(Text), MessageLists.Fields);

    /// <summary>The stock keeping unit.</summary>
    public static readonly MessageKey Sku = new(Modules.Catalog, nameof(Sku), MessageLists.Fields);
}
