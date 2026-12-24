using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of products and their prices.</summary>
public sealed partial class ProductAppService(
    ProductManager productManager,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<CreateProductDto> createValidator,
    IInputValidator<RenameProductDto> renameValidator,
    IInputValidator<MoneyDto> priceValidator,
    IInputValidator<GetProductsDto> listValidator,
    IInputValidator<SearchProductsDto> searchValidator,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<ProductAppService> logger) : IProductAppService
{
    /// <inheritdoc />
    public async Task<ProductAdminDto> CreateAsync(CreateProductDto input, CancellationToken cancellationToken = default)
    {
        createValidator.Validate(input);

        var product = await productManager.CreateAsync(input.Sku, input.Name, input.CategoryId, cancellationToken).ConfigureAwait(false);

        foreach (var price in input.Prices ?? [])
        {
            product.SetPrice(InputCheck.ToMoney(price, nameof(input.Prices)));
        }

        await productRepository.InsertAsync(product, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogCreated(logger, product.Id, product.Sku.Value, product.Prices.Count);

        return mapper.Map<ProductAdminDto>(product);
    }

    /// <inheritdoc />
    public Task<ProductAdminDto> RenameAsync(Guid id, RenameProductDto input, CancellationToken cancellationToken = default)
    {
        renameValidator.Validate(input);

        return ChangeAsync(id, product => product.Rename(input.Name), nameof(RenameAsync), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ProductAdminDto> SetPriceAsync(Guid id, MoneyDto input, CancellationToken cancellationToken = default)
    {
        priceValidator.Validate(input);

        return ChangeAsync(id, product => product.SetPrice(InputCheck.ToMoney(input, nameof(ProductPrice.Price))), nameof(SetPriceAsync), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ProductAdminDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, product => product.Activate(), nameof(ActivateAsync), cancellationToken);

    /// <inheritdoc />
    public Task<ProductAdminDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, product => product.Deactivate(), nameof(DeactivateAsync), cancellationToken);

    /// <inheritdoc />
    public Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default) => ReadAsync<ProductDto>(id, cancellationToken);

    /// <inheritdoc />
    public Task<ProductAdminDto> GetForAdminAsync(Guid id, CancellationToken cancellationToken = default) => ReadAsync<ProductAdminDto>(id, cancellationToken);

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Products.ActiveByCategoryName"/>.</remarks>
    public Task<PagedResultDto<ProductListItemDto>> GetListAsync(GetProductsDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        var query = productRepository.GetQueryable()
            .Where(new ActiveProductsOfCategorySpecification(input.CategoryId).ToExpression())
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id);

        return pagedQueryReader.ReadAsync<Product, ProductListItemDto>(query, input, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Products.ByNormalizedName"/>.</remarks>
    public Task<PagedResultDto<ProductListItemDto>> SearchAsync(SearchProductsDto input, CancellationToken cancellationToken = default)
    {
        searchValidator.Validate(input);

        var query = productRepository.GetQueryable()
            .Where(new ProductNameStartsWithSpecification(input.Text!).ToExpression())
            .Where(product => product.IsActive)
            .OrderBy(product => product.NormalizedName)
            .ThenBy(product => product.Id);

        return pagedQueryReader.ReadAsync<Product, ProductListItemDto>(query, input, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Products.UniqueSku"/>.</remarks>
    public Task<PagedResultDto<ProductAdminDto>> GetListForAdminAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);

        return pagedQueryReader.ReadAsync<Product, ProductAdminDto>(
            productRepository.GetQueryable().OrderBy(product => product.Sku), input, cancellationToken);
    }

    private async Task<TDto> ReadAsync<TDto>(Guid id, CancellationToken cancellationToken)
        where TDto : class
    {
        var query = productRepository.GetQueryable().Where(product => product.Id == id).ProjectToType<TDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);
    }

    private async Task<ProductAdminDto> ChangeAsync(Guid id, Action<Product> change, string useCase, CancellationToken cancellationToken)
    {
        var product = await productRepository.FindAsync(id, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);

        change(product);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogChanged(logger, product.Id, useCase);

        return mapper.Map<ProductAdminDto>(product);
    }

    private static ErrorException NotFound(Guid id) => new(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, id);

    [LoggerMessage(Level = LogLevel.Information, Message = "Product {ProductId} created with the SKU {Sku} and {PriceCount} prices")]
    private static partial void LogCreated(ILogger logger, Guid productId, string sku, int priceCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Product {ProductId} changed by {UseCase}")]
    private static partial void LogChanged(ILogger logger, Guid productId, string useCase);
}
