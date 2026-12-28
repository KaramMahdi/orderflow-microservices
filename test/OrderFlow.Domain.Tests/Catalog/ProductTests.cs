using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Events;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Tests.TestSupport;

namespace OrderFlow.Domain.Tests.Catalog;

/// <summary>Product, Sku, prices and the ADR-0014 normalization.</summary>
public sealed class ProductTests
{
    private static readonly Guid CategoryId = Guid.CreateVersion7();
    private const string Usd = "USD";

    [Theory]
    [InlineData("Green tea", "GREEN TEA")]
    [InlineData("Café شاي", "CAFÉ شاي")]
    [InlineData("أحمد", "احمد")]
    [InlineData("إسلام", "اسلام")]
    [InlineData("آمن", "امن")]
    [InlineData("مدرسة", "مدرسه")]
    [InlineData("مستشفى", "مستشفي")]
    [InlineData("مُحَمَّد", "محمد")]
    [InlineData("كتـــاب", "كتاب")]
    [InlineData("Phone X", "PHONE X")]
    public void NormalizerAppliesTheAdrRules(string text, string expected)
    {
        Assert.Equal(expected, ProductNameNormalizer.Normalize(text));
    }

    [Theory]
    [InlineData("green")]
    [InlineData("GREEN T")]
    public void TheSearchIgnoresTheCaseOfLatinLetters(string text)
    {
        var product = Product.Create(Sku.Create("P-1"), "Green tea", CategoryId);

        Assert.True(new ProductNameStartsWithSpecification(text).IsSatisfiedBy(product));
    }

    [Fact]
    public void ASearchForTheBareFormFindsTheHamzaForm()
    {
        var product = Product.Create(Sku.Create("P-1"), "أحمد شاي", CategoryId);

        Assert.True(new ProductNameStartsWithSpecification("احمد").IsSatisfiedBy(product));
        Assert.False(new ProductNameStartsWithSpecification("شاي").IsSatisfiedBy(product));
    }

    [Fact]
    public void SkuIsTrimmedAndUpperCase()
    {
        Assert.Equal("AB-12_X", Sku.Create(" ab-12_x ").Value);
    }

    [Theory]
    [InlineData("AB 12")]
    [InlineData("AB/12")]
    public void SkuRejectsOtherCharacters(string value)
    {
        ErrorAssert.Throws(ErrorCode.ValidationFailed, CatalogMessageKeys.SkuInvalid, () => Sku.Create(value));
    }

    [Fact]
    public void RenameKeepsTheNormalizedNameInStep()
    {
        var product = Product.Create(Sku.Create("P-1"), "شاي", CategoryId);

        product.Rename("قهوة");

        Assert.Equal("قهوة", product.Name);
        Assert.Equal("قهوه", product.NormalizedName);
    }

    [Fact]
    public void OnePricePerCurrency()
    {
        var product = Product.Create(Sku.Create("P-1"), "Tea", CategoryId);

        product.SetPrice(Money.Create(1m, Usd));
        product.SetPrice(Money.Create(2m, Usd));
        product.SetPrice(Money.Create(3m, "EUR"));

        Assert.Equal(2, product.Prices.Count);
        Assert.Equal(Money.Create(2m, Usd), product.GetPrice("usd"));
        Assert.Null(product.GetPrice("JOD"));
    }

    [Fact]
    public void PriceChangedIsRaisedOnlyForARealChange()
    {
        var product = Product.Create(Sku.Create("P-1"), "Tea", CategoryId);

        product.SetPrice(Money.Create(1m, Usd));
        product.SetPrice(Money.Create(1m, Usd));
        product.SetPrice(Money.Create(2m, Usd));

        Assert.Collection(
            product.DomainEvents,
            domainEvent => Assert.Equal(new ProductPriceChanged(product.Id, Usd, null, 1m), domainEvent),
            domainEvent => Assert.Equal(new ProductPriceChanged(product.Id, Usd, 1m, 2m), domainEvent));
    }

    [Fact]
    public async Task ManagerRejectsAnExistingSku()
    {
        var category = Category.Create("Drinks");
        var existing = Product.Create(Sku.Create("P-1"), "Tea", category.Id);
        var manager = Manager([existing], [category]);

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CatalogMessageKeys.SkuAlreadyExists, () => manager.CreateAsync("p-1", "Other", category.Id, TestContext.Current.CancellationToken));

        var created = await manager.CreateAsync("P-2", "Coffee", category.Id, TestContext.Current.CancellationToken);
        Assert.Equal("P-2", created.Sku.Value);
        Assert.Equal(category.Id, created.CategoryId);
    }

    [Fact]
    public async Task ManagerRejectsAnUnknownCategory()
    {
        var manager = Manager([], []);

        await ErrorAssert.ThrowsAsync(ErrorCode.NotFound, CatalogMessageKeys.CategoryNotFound, () => manager.CreateAsync("P-1", "Tea", CategoryId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void AProductNeedsACategory()
    {
        ErrorAssert.Throws(ErrorCode.ValidationFailed, CatalogMessageKeys.FieldRequired, () => Product.Create(Sku.Create("P-1"), "Tea", Guid.Empty));
    }

    [Fact]
    public void ANewProductIsActiveAndCanBeTakenOutOfTheListing()
    {
        var product = Product.Create(Sku.Create("P-1"), "Tea", CategoryId);
        var listing = new ActiveProductsOfCategorySpecification(CategoryId);

        Assert.True(listing.IsSatisfiedBy(product));

        product.Deactivate();
        Assert.False(listing.IsSatisfiedBy(product));

        product.Activate();
        Assert.True(listing.IsSatisfiedBy(product));
        Assert.False(new ActiveProductsOfCategorySpecification(Guid.CreateVersion7()).IsSatisfiedBy(product));
    }

    [Fact]
    public void TheImageIsOptionalAndNeverAnEmptyId()
    {
        var product = Product.Create(Sku.Create("P-1"), "Tea", CategoryId);
        var imageFileId = Guid.CreateVersion7();
        Assert.Null(product.ImageFileId);

        product.SetImage(imageFileId);

        Assert.Equal(imageFileId, product.ImageFileId);
        ErrorAssert.Throws(ErrorCode.ValidationFailed, CatalogMessageKeys.FieldRequired, () => product.SetImage(Guid.Empty));
    }

    private static ProductManager Manager(List<Product> products, List<Category> categories) =>
        new(new ProductRepository(products), new CategoryRepository(categories), new InMemoryQueryableExecuter());

    private sealed class ProductRepository(List<Product> products) : InMemoryRepository<Product>(products), IProductRepository;

    private sealed class CategoryRepository(List<Category> categories) : InMemoryRepository<Category>(categories), ICategoryRepository;
}
