using Domain.Shared.Layer.Errors;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Tests.TestSupport;

namespace OrderFlow.Domain.Tests.Catalog;

/// <summary>Category: a valid name, unique among categories.</summary>
public sealed class CategoryTests
{
    [Fact]
    public void TheNameIsTrimmedRequiredAndLimited()
    {
        Assert.Equal("Drinks", Category.Create(" Drinks ").Name);
        ErrorAssert.Throws(ErrorCode.ValidationFailed, CatalogMessageKeys.FieldRequired, () => Category.Create(" "));
        ErrorAssert.Throws(ErrorCode.ValidationFailed, CatalogMessageKeys.FieldTooLong, () => Category.Create(new string('n', CatalogConstants.CategoryNameMaxLength + 1)));
    }

    [Fact]
    public async Task ManagerRejectsAnExistingName()
    {
        var manager = new CategoryManager(new CategoryRepository([Category.Create("Drinks")]), new InMemoryQueryableExecuter());

        await ErrorAssert.ThrowsAsync(ErrorCode.Conflict, CatalogMessageKeys.CategoryNameAlreadyExists, () => manager.CreateAsync(" Drinks", TestContext.Current.CancellationToken));

        Assert.Equal("Food", (await manager.CreateAsync("Food", TestContext.Current.CancellationToken)).Name);
    }

    private sealed class CategoryRepository(List<Category> categories) : InMemoryRepository<Category>(categories), ICategoryRepository;
}
