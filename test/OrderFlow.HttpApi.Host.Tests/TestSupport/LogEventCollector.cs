using System.Collections.Concurrent;
using System.Globalization;
using Serilog.Core;
using Serilog.Events;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>Keeps what the host logs: a sink behind the real settings, so it sees the lines that the console and the file get.</summary>
internal sealed class LogEventCollector : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> _entries = new();

    public IReadOnlyList<LogEvent> Entries => [.. _entries];

    /// <summary>Everything that was logged, as text: the message, every property and the exception.</summary>
    public string Text => string.Join('\n', Entries.Select(entry =>
        $"{entry.Level} {entry.RenderMessage(CultureInfo.InvariantCulture)} {string.Join(' ', entry.Properties.Select(property => $"{property.Key}={property.Value}"))} {entry.Exception}"));

    public void Emit(LogEvent logEvent) => _entries.Enqueue(logEvent);

    /// <summary>The lines with one event id of our own (LogEventRanges).</summary>
    public IReadOnlyList<LogEvent> WithEventId(int id) =>
        [.. Entries.Where(entry => entry.EventId() == id)];
}

/// <summary>Reads the properties of a line.</summary>
internal static class LogEventExtensions
{
    /// <summary>The value of a property that must be there, also when it is null.</summary>
    public static object? Value(this LogEvent entry, string name) => Assert.IsType<ScalarValue>(entry.Properties[name]).Value;

    public static int? EventId(this LogEvent entry) =>
        ((entry.Properties.GetValueOrDefault("EventId") as StructureValue)?.Properties.FirstOrDefault(property => property.Name == "Id")?.Value as ScalarValue)?.Value as int?;

    public static string? Category(this LogEvent entry) => (entry.Properties.GetValueOrDefault("SourceContext") as ScalarValue)?.Value as string;
}
