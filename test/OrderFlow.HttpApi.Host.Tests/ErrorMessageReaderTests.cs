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

    private static Task<string> ReadAsync(ErrorMessageReader reader, string language) =>
        reader.ReadAsync(ErrorCode.NotFound, OrderNotFound, [7], language, TestContext.Current.CancellationToken);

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

        public TimeSpan Delay { get; set; }

        public async Task<string?> FindAsync(MessageKey key, string language, CancellationToken cancellationToken = default)
        {
            Reads.Add((key, language));
            await Task.Delay(Delay, cancellationToken);

            return IsDown ? throw new InvalidOperationException("The source is down.") : Texts.GetValueOrDefault((key, language));
        }
    }
}
