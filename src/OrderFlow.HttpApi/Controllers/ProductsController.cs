using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.HttpApi.Constants;

namespace OrderFlow.HttpApi.Controllers;

/// <summary>Products with their categories and stock. Reading the catalog is public.</summary>
/// <param name="productAppService">The products.</param>
/// <param name="categoryAppService">The categories.</param>
/// <param name="stockAppService">The stock.</param>
[ApiController]
[Route(ApiRoutes.Products.Root)]
public sealed class ProductsController(
    IProductAppService productAppService,
    ICategoryAppService categoryAppService,
    IStockAppService stockAppService) : ControllerBase
{
    /// <summary>Returns a page of the active products of a category.</summary>
    /// <param name="input">The category and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResultDto<ProductListItemDto>>> GetListAsync([FromQuery] GetProductsDto input, CancellationToken cancellationToken) =>
        await productAppService.GetListAsync(input, cancellationToken);

    /// <summary>Returns a page of the active products whose name starts with a text.</summary>
    /// <param name="input">The text and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.Search)]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResultDto<ProductListItemDto>>> SearchAsync([FromQuery] SearchProductsDto input, CancellationToken cancellationToken) =>
        await productAppService.SearchAsync(input, cancellationToken);

    /// <summary>Returns a product.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.Item)]
    [AllowAnonymous]
    public async Task<ActionResult<ProductDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await productAppService.GetAsync(id, cancellationToken);

    /// <summary>Returns a page of all products, inactive ones included.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.AdminList)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<PagedResultDto<ProductAdminDto>>> GetListForAdminAsync([FromQuery] PagedRequestDto input, CancellationToken cancellationToken) =>
        await productAppService.GetListForAdminAsync(input, cancellationToken);

    /// <summary>Returns a product with its audit columns.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.AdminItem)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<ProductAdminDto>> GetForAdminAsync(Guid id, CancellationToken cancellationToken) =>
        await productAppService.GetForAdminAsync(id, cancellationToken);

    /// <summary>Creates a product.</summary>
    /// <param name="input">The product.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost]
    [Authorize(PolicyNames.ProductsManage)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<ProductAdminDto>> CreateAsync(CreateProductDto input, CancellationToken cancellationToken)
    {
        var result = await productAppService.CreateAsync(input, cancellationToken);

        return CreatedAtAction(nameof(GetForAdminAsync), new { id = result.Id }, result);
    }

    /// <summary>Changes the name of a product.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="input">The new name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPut(ApiRoutes.Products.Name)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<ProductAdminDto>> RenameAsync(Guid id, RenameProductDto input, CancellationToken cancellationToken) =>
        await productAppService.RenameAsync(id, input, cancellationToken);

    /// <summary>Sets the price of a product in one currency.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="input">The price.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPut(ApiRoutes.Products.Price)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<ProductAdminDto>> SetPriceAsync(Guid id, MoneyDto input, CancellationToken cancellationToken) =>
        await productAppService.SetPriceAsync(id, input, cancellationToken);

    /// <summary>Sets or replaces the image of a product. The image is uploaded for the product before.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="input">The uploaded file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPut(ApiRoutes.Products.Image)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<ProductAdminDto>> SetImageAsync(Guid id, SetProductImageDto input, CancellationToken cancellationToken) =>
        await productAppService.SetImageAsync(id, input, cancellationToken);

    /// <summary>Lists a product again.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost(ApiRoutes.Products.Activate)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<ProductAdminDto>> ActivateAsync(Guid id, CancellationToken cancellationToken) =>
        await productAppService.ActivateAsync(id, cancellationToken);

    /// <summary>Takes a product out of the lists.</summary>
    /// <param name="id">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost(ApiRoutes.Products.Deactivate)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<ProductAdminDto>> DeactivateAsync(Guid id, CancellationToken cancellationToken) =>
        await productAppService.DeactivateAsync(id, cancellationToken);

    /// <summary>Returns a page of the categories.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.Categories)]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResultDto<CategoryDto>>> GetCategoriesAsync([FromQuery] PagedRequestDto input, CancellationToken cancellationToken) =>
        await categoryAppService.GetListAsync(input, cancellationToken);

    /// <summary>Returns a category.</summary>
    /// <param name="id">The category id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.Category)]
    [AllowAnonymous]
    public async Task<ActionResult<CategoryDto>> GetCategoryAsync(Guid id, CancellationToken cancellationToken) =>
        await categoryAppService.GetAsync(id, cancellationToken);

    /// <summary>Creates a category.</summary>
    /// <param name="input">The category.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost(ApiRoutes.Products.Categories)]
    [Authorize(PolicyNames.ProductsManage)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryAdminDto>> CreateCategoryAsync(CreateCategoryDto input, CancellationToken cancellationToken)
    {
        var result = await categoryAppService.CreateAsync(input, cancellationToken);

        return CreatedAtAction(nameof(GetCategoryAsync), new { id = result.Id }, result);
    }

    /// <summary>Creates the stock record of a product.</summary>
    /// <param name="input">The product and its quantity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost(ApiRoutes.Products.Stock)]
    [Authorize(PolicyNames.ProductsManage)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<StockItemAdminDto>> CreateStockAsync(CreateStockItemDto input, CancellationToken cancellationToken)
    {
        var result = await stockAppService.CreateAsync(input, cancellationToken);

        return CreatedAtAction(nameof(GetStockAsync), new { productId = result.ProductId }, result);
    }

    /// <summary>Returns the stock of a product.</summary>
    /// <param name="productId">The product id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Products.StockOfProduct)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<StockItemAdminDto>> GetStockAsync(Guid productId, CancellationToken cancellationToken) =>
        await stockAppService.GetByProductAsync(productId, cancellationToken);

    /// <summary>Sets the quantity on hand of a product.</summary>
    /// <param name="productId">The product id.</param>
    /// <param name="input">The new quantity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPut(ApiRoutes.Products.StockOfProduct)]
    [Authorize(PolicyNames.ProductsManage)]
    public async Task<ActionResult<StockItemAdminDto>> AdjustStockAsync(Guid productId, AdjustStockDto input, CancellationToken cancellationToken) =>
        await stockAppService.AdjustOnHandAsync(productId, input, cancellationToken);
}
