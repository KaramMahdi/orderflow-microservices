using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of categories.</summary>
public sealed class CategoryAppService(
    CategoryManager categoryManager,
    ICategoryRepository categoryRepository,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<CreateCategoryDto> createValidator,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<CategoryAppService> logger) : ICategoryAppService
{
    /// <inheritdoc />
    public async Task<CategoryAdminDto> CreateAsync(CreateCategoryDto input, CancellationToken cancellationToken = default)
    {
        createValidator.Validate(input);
        logger.CreatingCategory();

        var category = await categoryManager.CreateAsync(input.Name, cancellationToken).ConfigureAwait(false);
        await categoryRepository.InsertAsync(category, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.CategoryCreated(category.Id);

        return mapper.Map<CategoryAdminDto>(category);
    }

    /// <inheritdoc />
    public async Task<CategoryDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.ReadingCategory(id);

        var query = categoryRepository.GetQueryable().Where(category => category.Id == id).ProjectToType<CategoryDto>(mapper.Config);
        var category = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, CatalogMessageKeys.CategoryNotFound, id);
        logger.CategoryRead(id);

        return category;
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Categories.UniqueName"/>.</remarks>
    public async Task<PagedResultDto<CategoryDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);
        logger.ListingCategories();

        var page = await pagedQueryReader.ReadAsync<Category, CategoryDto>(
            categoryRepository.GetQueryable().OrderBy(category => category.Name), input, cancellationToken).ConfigureAwait(false);
        logger.CategoriesListed(page.Items.Count, page.TotalCount);

        return page;
    }
}
