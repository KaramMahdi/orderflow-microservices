using Mono.Cecil;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 10, the part that a program can see: no thread waits for a task, no error of an async method is lost, and no
/// file is read into memory as a whole. "Measure first" is left to the review.
/// </summary>
public sealed class MemoryTests
{
    private const string StateMachineMethod = "MoveNext";

    // The generated code of an await asks a finished task for its result in the same way.
    private static readonly string[] WaitsOutsideAnAwait = ["TaskAwaiter.GetResult", "TaskAwaiter`1.GetResult", "ConfiguredTaskAwaiter.GetResult", "ValueTaskAwaiter.GetResult", "ValueTaskAwaiter`1.GetResult"];

    private static readonly string[] Waits = ["Task.Wait", "Task.WaitAll", "Task.WaitAny", "Task`1.get_Result", "ValueTask`1.get_Result"];

    private static readonly string[] WholeFiles = ["MemoryStream..ctor", "File.ReadAllBytes", "File.ReadAllBytesAsync"];

    [Fact]
    public void NobodyBlocksAThreadOrLosesAnError() => Assert.Empty(OurMethods().SelectMany(FindBlocking));

    /// <summary>The storage and the scanner work on streams (ADR-0011).</summary>
    [Fact]
    public void NobodyHoldsAWholeFileInMemory() => Assert.Empty(OurMethods().SelectMany(method => Find(method, WholeFiles)));

    /// <summary>Proves the first check sees every way to block.</summary>
    [Theory]
    [InlineData(nameof(WrongCaller.ReadsTheResult), "calls Task`1.get_Result")]
    [InlineData(nameof(WrongCaller.Waits), "calls Task.Wait")]
    [InlineData(nameof(WrongCaller.GetsTheResultOfTheAwaiter), "calls TaskAwaiter.GetResult")]
    [InlineData(nameof(WrongCaller.CannotBeAwaited), "is async void")]
    public void EveryWayToBlockIsDetected(string name, string finding)
    {
        using var tests = IntermediateLanguage.Open(typeof(WrongCaller).Assembly);
        var method = tests.GetTypes().Single(type => type.Name == nameof(WrongCaller)).Methods.Single(method => method.Name == name);

        Assert.Contains(FindBlocking(method), found => found.EndsWith(finding, StringComparison.Ordinal));
    }

    /// <summary>An await is not a block, also in the code that the compiler makes of it.</summary>
    [Fact]
    public void AnAwaitIsNoBlock()
    {
        using var tests = IntermediateLanguage.Open(typeof(WrongCaller).Assembly);
        var caller = tests.GetTypes().Single(type => type.Name == nameof(WrongCaller));
        var stateMachine = caller.NestedTypes.Single(type => type.Name.Contains(nameof(WrongCaller.Awaits), StringComparison.Ordinal));

        Assert.Empty(stateMachine.Methods.Where(method => method.HasBody).SelectMany(FindBlocking));
    }

    /// <summary>Without the start of a program, which the compiler writes: it is the one thread that has to wait.</summary>
    private static IEnumerable<MethodDefinition> OurMethods() =>
        SolutionProjects.Instance.All
            .Select(project => IntermediateLanguage.Open(project.Name))
            .SelectMany(module => IntermediateLanguage.MethodsOf(module).Where(method => method != module.EntryPoint));

    private static IEnumerable<string> FindBlocking(MethodDefinition method)
    {
        var waits = Find(method, method.Name == StateMachineMethod ? Waits : [.. Waits, .. WaitsOutsideAnAwait]);

        return IntermediateLanguage.IsAsync(method) && method.ReturnType.FullName == typeof(void).FullName
            ? waits.Append($"{method.FullName} is async void")
            : waits;
    }

    private static IEnumerable<string> Find(MethodDefinition method, string[] calls) =>
        IntermediateLanguage.InvocationsOf(method.Body)
            .Select(call => $"{call.Method.DeclaringType.GetElementType().Name}.{call.Method.Name}")
            .Where(calls.Contains)
            .Select(call => $"{method.FullName} calls {call}");

    /// <summary>Every method but the last one blocks or hides its error in its own way.</summary>
    private static class WrongCaller
    {
#pragma warning disable xUnit1031 // Blocking is the point here, and nothing runs it.
        public static int ReadsTheResult(Task<int> task) => task.Result;

        public static void Waits(Task task) => task.Wait();

        public static void GetsTheResultOfTheAwaiter(Task task) => task.GetAwaiter().GetResult();
#pragma warning restore xUnit1031

        public static async void CannotBeAwaited(Task task) => await task;

        public static async Task Awaits(Task task) => await task;
    }
}
