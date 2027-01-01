using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Localization;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Catalog;

/// <summary>
/// A group of products (glossary): a flat list, no parent. A product references it by id.
/// Name uniqueness spans categories and is checked by <see cref="CategoryManager"/>.
/// </summary>
public sealed class Category : AggregateRoot
{
    private Category(Guid id, string name)
        : base(id)
    {
        Name = name;
    }

    /// <summary>The name, unique among categories.</summary>
    public string Name { get; private set; }

    /// <summary>Creates a category. Prefer <see cref="CategoryManager.CreateAsync"/>, which checks the name.</summary>
    /// <param name="name">The name.</param>
    public static Category Create(string? name) =>
        new(Guid.CreateVersion7(), Check.Text(name, CommonFieldKeys.Name, CatalogConstants.CategoryNameMaxLength, CatalogMessageKeys.FieldRequired, CatalogMessageKeys.FieldTooLong));
}
