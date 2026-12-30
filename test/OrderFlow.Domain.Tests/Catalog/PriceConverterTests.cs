using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Shared.Catalog;

namespace OrderFlow.Domain.Tests.Catalog;

/// <summary>The price of a product in the currency that somebody asked for (ADR-0044).</summary>
public sealed class PriceConverterTests
{
    private static readonly PriceConverter Converter = new(
        ["USD", "EUR", "SAR", "AED"],
        new Dictionary<string, decimal> { ["USD"] = 1, ["EUR"] = 0.9m, ["SAR"] = 3.75m, ["AED"] = 3.6725m });

    /// <summary>Never a conversion when somebody has set the price.</summary>
    [Fact]
    public void APriceOfTheProductItselfWins()
    {
        var quote = Converter.Find([Money.Create(10m, "USD"), Money.Create(40m, "SAR")], "SAR");

        Assert.Equal(new PriceQuote(Money.Create(40m, "SAR")), quote);
    }

    [Theory]
    [InlineData("SAR", 37.5, 3.75)]
    [InlineData("EUR", 9, 0.9)]
    public void AMissingPriceIsConvertedFromTheDefaultCurrency(string currency, decimal amount, decimal rate)
    {
        var dollars = Money.Create(10m, "USD");

        Assert.Equal(new PriceQuote(Money.Create(amount, currency), dollars, rate), Converter.Find([Money.Create(99m, "AED"), dollars], currency));
    }

    /// <summary>Without a price in dollars, the first of the list. The rate between two other currencies goes through the base.</summary>
    [Fact]
    public void WithoutADefaultPriceTheFirstOfTheListIsConverted()
    {
        var euros = Money.Create(9m, "EUR");

        var quote = Converter.Find([Money.Create(99m, "AED"), euros], "SAR");

        Assert.Equal((Money.Create(37.5m, "SAR"), euros, 4.16666667m), (quote!.Price, quote.ConvertedFrom, quote.ExchangeRate));
    }

    /// <summary>To the nearest cent, and half a cent goes up.</summary>
    [Theory]
    [InlineData(1.01, 3.79)]
    [InlineData(1.02, 3.83)]
    [InlineData(1.03, 3.86)]
    public void TheResultIsRoundedToTheNearestCent(decimal dollars, decimal riyals) =>
        Assert.Equal(Money.Create(riyals, "SAR"), Converter.Find([Money.Create(dollars, "USD")], "SAR")!.Price);

    [Fact]
    public void WithoutARateThereIsNoPrice()
    {
        Assert.Null(Converter.Find([Money.Create(10m, "USD")], "JOD"));
        Assert.Null(Converter.Find([Money.Create(10m, "JOD")], "USD"));
        Assert.Null(Converter.Find([], "USD"));
    }

    /// <summary>Karam: a price that the rounding would make free is 1 instead. A price that somebody has set to zero stays zero.</summary>
    [Fact]
    public void APriceThatWouldBecomeFreeIsOne()
    {
        var price = Money.Create(0.01m, "SAR");

        Assert.Equal(new PriceQuote(Money.Create(1m, "USD"), price, 0.26666667m), Converter.Find([price], "USD"));
        Assert.Equal(0.01m, Converter.Find([Money.Create(0.02m, "SAR")], "USD")!.Price.Amount);
        Assert.Equal(0m, Converter.Find([Money.Create(0m, "SAR")], "USD")!.Price.Amount);
    }

    /// <summary>One product must not break the whole list.</summary>
    [Fact]
    public void AnAmountAboveTheLimitIsNoPrice() => Assert.Null(Converter.Find([Money.Create(Money.MaxAmount, "USD")], "SAR"));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.000000001)]
    [InlineData(1000000001)]
    public void ARateMustMakeSense(decimal rate)
    {
        var exchangeRate = ExchangeRate.Create("usd", "eur", 0.9m, DateTime.Today);

        var exception = Assert.Throws<ErrorException>(() => exchangeRate.Update(rate, DateTime.Today));

        Assert.Equal((ErrorCode.ValidationFailed, CatalogMessageKeys.ExchangeRateNotValid), (exception.Code, exception.Key));
        Assert.Equal(("USD", "EUR", 0.9m), (exchangeRate.BaseCurrency, exchangeRate.Currency, exchangeRate.Rate));
        Assert.Throws<ErrorException>(() => ExchangeRate.Create("USD", "EUR", rate, DateTime.Today));
    }
}
