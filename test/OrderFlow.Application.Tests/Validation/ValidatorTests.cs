using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Orders.Dtos;
using OrderFlow.Application.Customers;
using OrderFlow.Application.Orders;
using OrderFlow.Application.Tests.TestSupport;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Shared.Catalog;
using OrderFlow.Domain.Shared.Customers;
using OrderFlow.Domain.Shared.Orders;

namespace OrderFlow.Application.Tests.Validation;

/// <summary>The validators stop a wrong input before the database, with a message key.</summary>
public sealed class ValidatorTests
{
    private static readonly Guid ProductId = Guid.CreateVersion7();
    private static readonly SupportedCurrencies Currencies = new(Options.Create(new CurrencyOptions { Supported = ["USD", Shop.Currency], Default = "USD" }));

    [Fact]
    public void ACorrectInputPasses()
    {
        new CreateOrderValidator(Currencies).Validate(Shop.OrderOf((ProductId, 1)));
        new CreateProductValidator(Currencies).Validate(new CreateProductDto { Sku = "P-1", Name = "Tea", CategoryId = ProductId, Prices = [Shop.Money(1m), Shop.Money(2m, "USD")] });
        new RegisterCustomerValidator().Validate(new RegisterCustomerDto { Name = "Karam", Email = "a@example.com", Address = Shop.Address });
        new PagedRequestValidator().Validate(new PagedRequestDto());
        new GetOrdersValidator().Validate(new GetOrdersDto { Status = OrderStatus.Paid });
    }

    [Fact]
    public void AnOrderNeedsItemsWithPositiveQuantitiesAndDifferentProducts()
    {
        var validator = new CreateOrderValidator(Currencies);

        AssertInvalid(OrdersMessageKeys.OrderHasNoItems, () => validator.Validate(Shop.OrderOf()));
        AssertInvalid(OrdersMessageKeys.QuantityNotPositive, () => validator.Validate(Shop.OrderOf((ProductId, 0))));
        AssertInvalid(OrdersMessageKeys.DuplicateProduct, () => validator.Validate(Shop.OrderOf((ProductId, 1), (ProductId, 2))));
        AssertInvalid(OrdersMessageKeys.FieldRequired, () => validator.Validate(Shop.OrderOf((Guid.Empty, 1))));
        AssertInvalid(CommonMessageKeys.FieldRequired, () => validator.Validate(new CreateOrderDto { Currency = Shop.Currency, DeliveryAddress = Shop.Address, Items = [null!] }));
        AssertInvalid(CommonMessageKeys.FieldRequired, () => validator.Validate(new CreateOrderDto { Currency = Shop.Currency }));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void APageStartsAtOneAndHasASize(int pageNumber, int? pageSize)
    {
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new PagedRequestValidator().Validate(new PagedRequestDto { PageNumber = pageNumber, PageSize = pageSize }));
    }

    /// <summary>A number in the request becomes an enum value even when the enum does not have it.</summary>
    [Fact]
    public void AnUnknownEnumValueIsInvalid()
    {
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new GetMyOrdersValidator().Validate(new GetMyOrdersDto { SortBy = (OrderSortField)99 }));
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new GetOrdersValidator().Validate(new GetOrdersDto { Status = (OrderStatus)99 }));
    }

    /// <summary>The second text is only tashkeel: nothing is left of it, and an empty prefix would match every product.</summary>
    [Fact]
    public void ASearchNeedsAText()
    {
        AssertInvalid(CatalogMessageKeys.FieldRequired, () => new SearchProductsValidator().Validate(new SearchProductsDto { Text = " " }));
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new SearchProductsValidator().Validate(new SearchProductsDto { Text = "\u064E\u0651" }));
    }

    [Fact]
    public void AProductHasOnePricePerCurrency()
    {
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new CreateProductValidator(Currencies).Validate(
            new CreateProductDto { Sku = "P-1", Name = "Tea", CategoryId = ProductId, Prices = [Shop.Money(1m, "usd"), Shop.Money(2m, "USD")] }));
    }

    /// <summary>ADR-0003: a price and an order have a currency of the settings. The domain only knows the format of a code.</summary>
    [Fact]
    public void AnotherCurrencyIsRefused()
    {
        var prices = new PriceValidator(Currencies);
        prices.Validate(Shop.Money(1m, "usd"));

        AssertInvalid(CommonMessageKeys.CurrencyNotSupported, () => prices.Validate(Shop.Money(1m, "GBP")));
        AssertInvalid(CommonMessageKeys.CurrencyCodeInvalid, () => prices.Validate(Shop.Money(1m, "POUND")));
        AssertInvalid(CommonMessageKeys.CurrencyNotSupported, () => new CreateProductValidator(Currencies).Validate(
            new CreateProductDto { Sku = "P-1", Name = "Tea", CategoryId = ProductId, Prices = [Shop.Money(1m), Shop.Money(2m, "GBP")] }));
        AssertInvalid(CommonMessageKeys.CurrencyNotSupported, () => new CreateOrderValidator(Currencies).Validate(
            new CreateOrderDto { Currency = "GBP", DeliveryAddress = Shop.Address, Items = [new CreateOrderItemDto { ProductId = ProductId, Quantity = 1 }] }));
    }

    [Fact]
    public void StockIsNeverNegative()
    {
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new CreateStockItemValidator().Validate(new CreateStockItemDto { ProductId = ProductId, OnHand = -1 }));
        AssertInvalid(CommonMessageKeys.FieldInvalid, () => new AdjustStockValidator().Validate(new AdjustStockDto { OnHand = -1 }));
    }

    [Fact]
    public void ACustomerNeedsANameAndAnAddress()
    {
        AssertInvalid(CustomersMessageKeys.FieldRequired, () => new RegisterCustomerValidator().Validate(new RegisterCustomerDto { Email = "a@example.com", Address = Shop.Address }));
        AssertInvalid(CommonMessageKeys.FieldRequired, () => new RegisterCustomerValidator().Validate(new RegisterCustomerDto { Name = "Karam", Email = "a@example.com" }));
        AssertInvalid(CustomersMessageKeys.EmailInvalid, () => new UpdateCustomerValidator().Validate(new UpdateCustomerDto { Name = "Karam", Email = "bad", Address = Shop.Address }));
        AssertInvalid(CommonMessageKeys.FieldRequired, () => new UpdateCustomerValidator().Validate(new UpdateCustomerDto { Name = "Karam", Email = "a@example.com" }));
    }

    private static void AssertInvalid(MessageKey key, Action action) => ErrorAssert.Throws(ErrorCode.ValidationFailed, key, action);
}
