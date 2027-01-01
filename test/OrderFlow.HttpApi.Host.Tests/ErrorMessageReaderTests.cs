using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shared.AspNetCore.ErrorHandling;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>The fallback order of ADR-0021, and what happens when the translations cannot be read.</summary>
public sealed class ErrorMessageReaderTests
{
    private static readonly MessageKey OrderNotFound = new(Modules.Orders, nameof(OrderNotFound));
    private static readonly MessageKey Cancelled = new(Modules.Orders, nameof(Cancelled), "OrderStatus");

    private readonly FakeMessageProvider _provider = new();

    [Fact]
    public async Task TheRequestedLanguageComesFirst()
    {
        _provider.Texts[(OrderNotFound, "ar")] = "ar {0}";
        _provider.Texts[(OrderNotFound, "en")] = "en {0}";

        Assert.Equal("ar 7", await ReadAsync(CreateReader(), "ar"));
        Assert.Equal([(OrderNotFound, "ar")], _provider.Reads);
    }

    [Fact]
    public async Task ThenEnglish()
    {
        _provider.Texts[(OrderNotFound, "en")] = "en {0}";
        _provider.Texts[(CommonMessageKeys.NotFound, "ar")] = "common ar";

        Assert.Equal("en 7", await ReadAsync(CreateReader(), "ar"));
    }

    [Fact]
    public async Task ThenTheCommonMessageOfTheCode()
    {
        _provider.Texts[(CommonMessageKeys.NotFound, "en")] = "common en";
        Assert.Equal("common en", await ReadAsync(CreateReader(), "ar"));

        _provider.Texts[(CommonMessageKeys.NotFound, "ar")] = "common ar";
        Assert.Equal("common ar", await ReadAsync(CreateReader(), "ar"));
    }

    [Fact]
    public async Task WithoutAnyTextTheMessageIsEmpty()
    {
        Assert.Equal(string.Empty, await ReadAsync(CreateReader(), "ar"));
    }

    [Theory]
    [InlineData("{0} {1}")]
    [InlineData("{0")]
    public async Task ATextWithWrongPlaceholdersIsSkipped(string text)
    {
        _provider.Texts[(OrderNotFound, "ar")] = text;
        _provider.Texts[(OrderNotFound, "en")] = "en {0}";

        Assert.Equal("en 7", await ReadAsync(CreateReader(), "ar"));
    }

    [Fact]
    public async Task WhenTheTextsCannotBeReadTheLastOneInMemoryIsUsed()
    {
        using var reader = CreateReader();
        _provider.Texts[(OrderNotFound, "ar")] = "old {0}";
        await ReadAsync(reader, "ar");
        _provider.Texts[(OrderNotFound, "ar")] = "new {0}";
        Assert.Equal("new 7", await ReadAsync(reader, "ar"));

        _provider.Reads.Clear();
        _provider.IsDown = true;

        Assert.Equal("new 7", await ReadAsync(reader, "ar"));
        // One failure is enough: the other candidates are not tried on a source that is down.
        Assert.Single(_provider.Reads);
    }

    [Fact]
    public async Task TheMemoryFollowsTheSameOrder()
    {
        using var reader = CreateReader();
        _provider.Texts[(OrderNotFound, "en")] = "en {0}";
        await ReadAsync(reader, "en");
        _provider.IsDown = true;

        Assert.Equal("en 7", await ReadAsync(reader, "ar"));
    }

    [Fact]
    public async Task WithoutAnythingInMemoryTheMessageIsEmpty()
    {
        _provider.IsDown = true;

        Assert.Equal(string.Empty, await ReadAsync(CreateReader(), "ar"));
    }

    [Fact]
    public async Task ASlowSourceIsGivenUp()
    {
        _provider.Delay = Timeout.InfiniteTimeSpan;

        Assert.Equal(string.Empty, await ReadAsync(CreateReader(), "ar").WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheMemoryNeverHoldsMoreThanItsLimit()
    {
        using var reader = CreateReader(cacheSize: 2);
        var keys = Enumerable.Range(0, 20).Select(number => new MessageKey(Modules.Orders, $"Key{number}")).ToList();

        foreach (var key in keys)
        {
            _provider.Texts[(key, "en")] = "text";
            await reader.ReadAsync(ErrorCode.NotFound, key, [], "en", TestContext.Current.CancellationToken);
        }

        _provider.IsDown = true;
        var kept = 0;

        foreach (var key in keys)
        {
            kept += await reader.ReadAsync(ErrorCode.NotFound, key, [], "en", TestContext.Current.CancellationToken) == "text" ? 1 : 0;
        }

        Assert.InRange(kept, 1, 2);
    }

    [Fact]
    public async Task AWordInsideAMessageIsTranslatedToo()
    {
        _provider.Texts[(OrderNotFound, "ar")] = "ar {0} {1}";
        _provider.Texts[(Cancelled, "ar")] = "ملغى";

        Assert.Equal("ar 7 ملغى", await ReadAsync(CreateReader(), "ar", 7, Cancelled));
    }

    /// <summary>A message in one language with a word in another one would be the fault that this translation repairs.</summary>
    [Fact]
    public async Task AWordHasTheLanguageOfTheTextThatIsUsed()
    {
        _provider.Texts[(OrderNotFound, "en")] = "en {0}";
        _provider.Texts[(Cancelled, "ar")] = "ملغى";
        _provider.Texts[(Cancelled, "en")] = "cancelled";

        Assert.Equal("en cancelled", await ReadAsync(CreateReader(), "ar", Cancelled));
    }

    [Fact]
    public async Task AWordWithoutATranslationKeepsItsName()
    {
        _provider.Texts[(OrderNotFound, "ar")] = "ar {0}";

        Assert.Equal("ar Cancelled", await ReadAsync(CreateReader(), "ar", Cancelled));
    }

    /// <summary>What a user typed is a text, never a key, also when it is the name of one.</summary>
    [Fact]
    public async Task AValueOfTheUserIsNeverTranslated()
    {
        _provider.Texts[(OrderNotFound, "ar")] = "ar {0}";
        _provider.Texts[(Cancelled, "ar")] = "ملغى";

        Assert.Equal("ar \u2068Cancelled\u2069", await ReadAsync(CreateReader(), "ar", Cancelled.Name));
    }

    /// <summary>Without the marks, a name in the other language changes the order of the words around it, and its own.</summary>
    [Fact]
    public async Task OnlyATextOfTheUserHasADirectionOfItsOwn()
    {
        _provider.Texts[(OrderNotFound, "en")] = "en {0} {1} {2}";
        _provider.Texts[(Cancelled, "en")] = "cancelled";

        Assert.Equal(
            "en \u206850% خصم على Nescafé!\u2069 9999 cancelled",
            await ReadAsync(CreateReader(), "en", "50% خصم على Nescafé!", 9999, Cancelled));
    }

    [Fact]
    public async Task WhenTheTextsCannotBeReadTheWordInMemoryIsUsed()
    {
        using var reader = CreateReader();
        _provider.Texts[(OrderNotFound, "ar")] = "ar {0}";
        _provider.Texts[(Cancelled, "ar")] = "ملغى";
        await ReadAsync(reader, "ar", Cancelled);
        _provider.IsDown = true;

        Assert.Equal("ar ملغى", await ReadAsync(reader, "ar", Cancelled));
    }

    /// <summary>The source can fail after the text was read, before its word is.</summary>
    [Fact]
    public async Task AWordThatCannotBeReadKeepsItsName()
    {
        _provider.Texts[(OrderNotFound, "ar")] = "ar {0} {1}";
        _provider.Texts[(Cancelled, "ar")] = "ملغى";
        _provider.IsDownAfter = 1;

        Assert.Equal("ar Cancelled Cancelled", await ReadAsync(CreateReader(), "ar", Cancelled, Cancelled));
        // The text, and one try for a word: the second word does not make the client wait again.
        Assert.Equal(2, _provider.Reads.Count);
    }

    private static Task<string> ReadAsync(ErrorMessageReader reader, string language) => ReadAsync(reader, language, 7);

    private static Task<string> ReadAsync(ErrorMessageReader reader, string language, params object?[] args) =>
        reader.ReadAsync(ErrorCode.NotFound, OrderNotFound, args, language, TestContext.Current.CancellationToken);

    private ErrorMessageReader CreateReader(int cacheSize = 100)
    {
        var services = new ServiceCollection().AddSingleton<IMessageProvider>(_provider).BuildServiceProvider();
        var options = Options.Create(new ErrorHandlingOptions { MessageCacheSize = cacheSize, MessageLoadTimeout = TimeSpan.FromMilliseconds(200) });

        return new ErrorMessageReader(services.GetRequiredService<IServiceScopeFactory>(), options, NullLogger<ErrorMessageReader>.Instance);
    }

    private sealed class FakeMessageProvider : IMessageProvider
    {
        public Dictionary<(MessageKey Key, string Language), string> Texts { get; } = [];

        public List<(MessageKey Key, string Language)> Reads { get; } = [];

        public bool IsDown { get; set; }

        /// <summary>The number of reads after which the source is down.</summary>
        public int IsDownAfter { get; set; } = int.MaxValue;

        public TimeSpan Delay { get; set; }

        public async Task<string?> FindAsync(MessageKey key, string language, CancellationToken cancellationToken = default)
        {
            Reads.Add((key, language));
            await Task.Delay(Delay, cancellationToken);

            return IsDown || Reads.Count > IsDownAfter ? throw new InvalidOperationException("The source is down.") : Texts.GetValueOrDefault((key, language));
        }
    }
}
