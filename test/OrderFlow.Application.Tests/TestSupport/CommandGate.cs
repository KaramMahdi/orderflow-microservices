using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>Records the statements, and runs something once just before one of them reaches the server.</summary>
internal sealed class CommandGate : DbCommandInterceptor
{
    private Func<string, bool>? _isExpected;
    private Func<Task>? _action;

    public ConcurrentQueue<string> Statements { get; } = new();

    /// <summary>Two transactions meet between the read of the first one and its statement, every time and without a delay.</summary>
    public void BeforeNext(Func<string, bool> isExpected, Func<Task> action) => (_isExpected, _action) = (isExpected, action);

    public static bool IsUpdateOf(string statement, string table) =>
        statement.StartsWith("UPDATE [s]", StringComparison.Ordinal) && statement.Contains($"FROM [{table}]", StringComparison.Ordinal);

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Statements.Enqueue(command.CommandText);

        // Taken before it runs: the action uses the same host, and its statements pass here too.
        if (_isExpected?.Invoke(command.CommandText) == true && Interlocked.Exchange(ref _action, null) is { } action)
        {
            await action();
        }

        return result;
    }
}
