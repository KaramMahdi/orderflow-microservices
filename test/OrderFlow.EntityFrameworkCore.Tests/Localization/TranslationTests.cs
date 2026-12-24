using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using OrderFlow.EntityFrameworkCore.Localization;

namespace OrderFlow.EntityFrameworkCore.Tests.Localization;

/// <summary>Translation: one valid text for one message key and one supported language (ADR-0021).</summary>
public sealed class TranslationTests
{
    private static readonly MessageKey Key = new("Orders", "OrderNotFound", "Errors");

    [Fact]
    public void ItKeepsTheKeyTheLanguageAndTheText()
    {
        var translation = Translation.Create(Key, Languages.Arabic, "الطلب غير موجود");

        Assert.Equal(("Orders", "Errors", "OrderNotFound"), (translation.ModuleName, translation.ListName, translation.Name));
        Assert.Equal((Languages.Arabic, "الطلب غير موجود"), (translation.Language, translation.Value));
        Assert.Equal(7, translation.Id.Version);
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("AR")]
    public void TheLanguageIsASupportedCodeAsTheColumnStoresIt(string language)
    {
        Assert.Throws<ArgumentException>(() => Translation.Create(Key, language, "Text"));
    }

    [Fact]
    public void TheTextIsRequiredAndLimited()
    {
        var empty = Assert.Throws<ErrorException>(() => Translation.Create(Key, Languages.English, " "));
        var tooLong = Assert.Throws<ErrorException>(() => Translation.Create(Key, Languages.English, new string('t', TranslationConstants.ValueMaxLength + 1)));

        Assert.Equal(CommonMessageKeys.FieldRequired, empty.Key);
        Assert.Equal(CommonMessageKeys.FieldTooLong, tooLong.Key);
    }
}
