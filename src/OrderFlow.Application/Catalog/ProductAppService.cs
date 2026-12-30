using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.ValueObjects;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Catalog.Specifications;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of products and their prices.</summary>
public sealed class ProductAppService(
    ProductManager productManager,
    IProductRepository productRepository,
    IStockItemRepository stockItemRepository,
    PriceConverterReader priceConverterReader,
    SupportedCurrencies supportedCurrencies,
    IFileAppService fileAppService,
    IUnitOfWork unitOfWork,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<CreateProductDto> createValidator,
    IInputValidator<RenameProductDto> renameValidator,
    IInputValidator<MoneyDto> priceValidator,
    IInputValidator<SetProductImageDto> imageValidator,
    IInputValidator<GetProductsDto> listValidator,
    IInputValidator<SearchProductsDto> searchValidator,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<ProductAppService> logger) : IProductAppService
{
    // What the content type of every image starts with.
    private const string ImagePrefix = "image/";

    /// <inheritdoc />
    public async Task<ProductAdminDto> CreateAsync(CreateProductDto input, CancellationToken cancellationToken = default)
    {
        createValidator.Validate(input);
        logger.CreatingProduct(input.CategoryId);

        var product = await productManager.CreateAsync(input.Sku, input.Name, input.CategoryId, cancellationToken).ConfigureAwait(false);

        foreach (var price in input.Prices ?? [])
        {
            product.SetPrice(InputCheck.ToMoney(price, nameof(input.Prices)));
        }

        await productRepository.InsertAsync(product, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.ProductCreated(product.Id, product.Sku.Value, product.Prices.Count);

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
    /// <remarks>Files is another module: Catalog asks its application service and keeps only the id (ADR-0011).</remarks>
    public async Task<ProductAdminDto> SetImageAsync(Guid id, SetProductImageDto input, CancellationToken cancellationToken = default)
    {
        imageValidator.Validate(input);

        var file = await fileAppService.GetAsync(input.FileId, cancellationToken).ConfigureAwait(false);

        return await ChangeAsync(id, product => product.SetImage(UsableImage(file, product.Id)), nameof(SetImageAsync), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<ProductAdminDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, product => product.Activate(), nameof(ActivateAsync), cancellationToken);

    /// <inheritdoc />
    public Task<ProductAdminDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, product => product.Deactivate(), nameof(DeactivateAsync), cancellationToken);

    /// <inheritdoc />
    public async Task<ProductDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await ReadAsync<ProductDto>(id, nameof(GetAsync), cancellationToken).ConfigureAwait(false);
        var converter = await priceConverterReader.ReadAsync(cancellationToken).ConfigureAwait(false);

        return product with { Prices = WithConverted(product.Prices, converter) };
    }

    /// <inheritdoc />
    public Task<ProductAdminDto> GetForAdminAsync(Guid id, CancellationToken cancellationToken = default) =>
        ReadAsync<ProductAdminDto>(id, nameof(GetForAdminAsync), cancellationToken);

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Products.ActiveByCategoryName"/>.</remarks>
    public Task<PagedResultDto<ProductListItemDto>> GetListAsync(GetProductsDto input, CancellationToken cancellationToken = default)
    {
        listValidator.Validate(input);

        var query = productRepository.GetQueryable()
            .Where(new ActiveProductsOfCategorySpecification(input.CategoryId).ToExpression())
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id);

        return ListForSaleAsync(query, input, nameof(GetListAsync), cancellationToken);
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

        return ListForSaleAsync(query, input, nameof(SearchAsync), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Products.UniqueSku"/>.</remarks>
    public Task<PagedResultDto<ProductAdminDto>> GetListForAdminAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);

        return ListAsync<ProductAdminDto>(
            productRepository.GetQueryable().OrderBy(product => product.Sku), input, nameof(GetListForAdminAsync), cancellationToken);
    }

    private async Task<PagedResultDto<TDto>> ListAsync<TDto>(IOrderedQueryable<Product> query, PagedRequestDto input, string useCase, CancellationToken cancellationToken)
    {
        logger.ListingProducts(useCase);

        var page = await pagedQueryReader.ReadAsync<Product, TDto>(query, input, cancellationToken).ConfigureAwait(false);
        logger.ProductsListed(useCase, page.Items.Count, page.TotalCount);

        return page;
    }

    /// <summary>A page of products with their stock and their converted prices, which are other aggregates: one more query each for the whole page.</summary>
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.StockItems.UniqueProduct"/>.</remarks>
    private async Task<PagedResultDto<ProductListItemDto>> ListForSaleAsync(IOrderedQueryable<Product> query, PagedRequestDto input, string useCase, CancellationToken cancellationToken)
    {
        var page = await ListAsync<ProductListItemDto>(query, input, useCase, cancellationToken).ConfigureAwait(false);

        var stockQuery = stockItemRepository.GetQueryable()
            .Where(new StockItemsOfProductsSpecification([.. page.Items.Select(product => product.Id)]).ToExpression())
            .Select(stockItem => new { stockItem.ProductId, Available = stockItem.OnHand - stockItem.Reserved });
        var stock = (await queryableExecuter.ToListAsync(stockQuery, cancellationToken).ConfigureAwait(false))
            .ToDictionary(stockItem => stockItem.ProductId, stockItem => stockItem.Available);

        var converter = await priceConverterReader.ReadAsync(cancellationToken).ConfigureAwait(false);

        return page with
        {
            Items = [.. page.Items.Select(product => product with
            {
                Available = stock.GetValueOrDefault(product.Id),
                Prices = WithConverted(product.Prices, converter),
            })],
        };
    }

    /// <summary>Adds a price in each supported currency that the product has none in, when there is a rate for it (ADR-0044).</summary>
    private List<ProductPriceDto> WithConverted(IReadOnlyList<ProductPriceDto> prices, PriceConverter converter)
    {
        var own = prices.Select(price => Money.Create(price.Amount, price.Currency)).ToList();
        var converted = supportedCurrencies.All
            .Select(currency => converter.Find(own, currency))
            .Where(quote => quote is { ConvertedFrom: not null })
            .Select(quote => new ProductPriceDto { Amount = quote!.Price.Amount, Currency = quote.Price.Currency, IsConverted = true });

        return [.. prices.Concat(converted).OrderBy(price => price.Currency, StringComparer.Ordinal)];
    }

    private async Task<TDto> ReadAsync<TDto>(Guid id, string useCase, CancellationToken cancellationToken)
        where TDto : class
    {
        logger.ReadingProduct(useCase, id);

        var query = productRepository.GetQueryable().Where(product => product.Id == id).ProjectToType<TDto>(mapper.Config);
        var product = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);
        logger.ProductRead(useCase, id);

        return product;
    }

    private async Task<ProductAdminDto> ChangeAsync(Guid id, Action<Product> change, string useCase, CancellationToken cancellationToken)
    {
        logger.ChangingProduct(useCase, id);

        var product = await productRepository.FindAsync(id, cancellationToken).ConfigureAwait(false) ?? throw NotFound(id);

        change(product);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.ProductChanged(useCase, product.Id);

        return mapper.Map<ProductAdminDto>(product);
    }

    /// <summary>An Active file never changes again, so the check stays true after it.</summary>
    private static Guid UsableImage(FileRecordAdminDto file, Guid productId) =>
        file.Status == FileStatus.Active
        && (file.ModuleName, file.EntityName, file.EntityId) == (Modules.Catalog, nameof(Product), productId)
        && file.ContentType.StartsWith(ImagePrefix, StringComparison.OrdinalIgnoreCase)
            ? file.Id
            : throw new ErrorException(ErrorCode.ValidationFailed, CatalogMessageKeys.ImageNotUsable, file.Id, productId);

    private static ErrorException NotFound(Guid id) => new(ErrorCode.NotFound, CatalogMessageKeys.ProductNotFound, id);
}
