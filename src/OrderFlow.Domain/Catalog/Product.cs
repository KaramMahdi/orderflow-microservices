using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Catalog.Events;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// Something that can be sold: the aggregate root for names and prices (glossary).
/// Invariants: one price per currency; a price is never negative (<see cref="Money"/>);
/// <see cref="NormalizedName"/> always follows <see cref="Name"/> (ADR-0014).
/// a product always has a category. SKU uniqueness and the existence of the category span aggregates
/// and are checked by <see cref="ProductManager"/>.
/// </summary>
public sealed class Product : AggregateRoot
{
    private readonly List<ProductPrice> _prices = [];

    private Product(Guid id, Sku sku, string name, Guid categoryId)
        : base(id)
    {
        Sku = sku;
        Name = name;
        NormalizedName = ProductNameNormalizer.Normalize(name);
        CategoryId = categoryId;
        IsActive = true;
    }

    /// <summary>The unique business code.</summary>
    public Sku Sku { get; private set; }

    /// <summary>The name as written.</summary>
    public string Name { get; private set; }

    /// <summary>The name normalized for prefix search (ADR-0014).</summary>
    public string NormalizedName { get; private set; }

    /// <summary>The category (a Category id).</summary>
    public Guid CategoryId { get; private set; }

    /// <summary>True while the product is listed; a new product is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>The image (a FileRecord id of the Files context), null until one is set.</summary>
    public Guid? ImageFileId { get; private set; }

    /// <summary>The prices, one per currency.</summary>
    public IReadOnlyList<ProductPrice> Prices => _prices.AsReadOnly();

    /// <summary>Creates a product. Prefer <see cref="ProductManager.CreateAsync"/>, which checks the SKU and the category.</summary>
    /// <param name="sku">The SKU.</param>
    /// <param name="name">The name.</param>
    /// <param name="categoryId">The category.</param>
    public static Product Create(Sku sku, string? name, Guid categoryId)
    {
        ArgumentNullException.ThrowIfNull(sku);
        var validName = ValidName(name);
        Check.NotEmpty(categoryId, CatalogFieldKeys.CategoryId, CatalogMessageKeys.FieldRequired);

        return new Product(Guid.CreateVersion7(), sku, validName, categoryId);
    }

    /// <summary>Lists the product again. Does nothing when it is already active.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Takes the product out of the listing. Does nothing when it is already inactive.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Sets or replaces the image.</summary>
    /// <param name="imageFileId">The file record of the image.</param>
    public void SetImage(Guid imageFileId) =>
        ImageFileId = Check.NotEmpty(imageFileId, CatalogFieldKeys.ImageFileId, CatalogMessageKeys.FieldRequired);

    /// <summary>Changes the name and its normalized form.</summary>
    /// <param name="name">The new name.</param>
    public void Rename(string? name)
    {
        Name = ValidName(name);
        NormalizedName = ProductNameNormalizer.Normalize(Name);
    }

    /// <summary>
    /// Sets the price in its currency: adds it, or changes the existing one. Raises
    /// <see cref="ProductPriceChanged"/> when the amount really changes.
    /// </summary>
    /// <param name="price">The price.</param>
    public void SetPrice(Money price)
    {
        ArgumentNullException.ThrowIfNull(price);

        var existing = _prices.Find(item => item.Price.HasSameCurrency(price));
        var previous = existing?.Price;

        if (previous == price)
        {
            return;
        }

        if (existing is null)
        {
            _prices.Add(new ProductPrice(Guid.CreateVersion7(), price.Amount, price.Currency));
        }
        else
        {
            existing.ChangeTo(price);
        }

        AddDomainEvent(new ProductPriceChanged(Id, price.Currency, previous?.Amount, price.Amount));
    }

    /// <summary>Returns the price in a currency, or null when the product has none.</summary>
    /// <param name="currency">The currency code.</param>
    public Money? GetPrice(string? currency)
    {
        var code = Money.NormalizeCurrency(currency);

        return _prices.Find(item => string.Equals(item.Price.Currency, code, StringComparison.Ordinal))?.Price;
    }

    private static string ValidName(string? name) =>
        Check.Text(name, CommonFieldKeys.Name, CatalogConstants.ProductNameMaxLength, CatalogMessageKeys.FieldRequired, CatalogMessageKeys.FieldTooLong);
}
