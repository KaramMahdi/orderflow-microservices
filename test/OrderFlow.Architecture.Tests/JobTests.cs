using System.Reflection;
using Domain.Shared.Layer.Constants;
using Hangfire;
using Mono.Cecil;
using OrderFlow.Application.Jobs;
using OrderFlow.Architecture.Tests.Infrastructure;
using OrderFlow.Domain.Shared.Jobs;

namespace OrderFlow.Architecture.Tests;

/// <summary>Golden rule 12: a job is as thin as a controller, and its arguments are ids (ADR-0008).</summary>
public sealed class JobTests
{
    private const string JobClassSuffix = "Jobs";

    private static readonly string[] BackgroundTypes =
        ["IHostedService", "IHostedLifecycleService", "BackgroundService", "IBackgroundProcess", "IBackgroundProcessAsync"];

    private static readonly string[] BackgroundCalls =
        ["Task.Run", "TaskFactory.StartNew", "Timer..ctor", "PeriodicTimer..ctor", "Thread..ctor", "ThreadPool.QueueUserWorkItem", "ThreadPool.UnsafeQueueUserWorkItem"];

    private static readonly Type[] JobClasses =
        [.. typeof(StockJobs).Assembly.GetTypes().Where(type => type.IsPublic && type.Name.EndsWith(JobClassSuffix, StringComparison.Ordinal))];

    private static readonly MethodInfo[] Jobs =
        [.. JobClasses.SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))];

    [Fact]
    public void AJobCallsOneServiceMethodAndDoesNothingElse()
    {
        var application = IntermediateLanguage.Open(ProjectNames.Application);

        Assert.NotEmpty(Jobs);
        Assert.All(Jobs, job =>
        {
            var method = application.GetType(job.DeclaringType!.FullName).Methods.Single(candidate => candidate.Name == job.Name);
            var call = Assert.Single(IntermediateLanguage.CallsOf(method.Body));

            Assert.True(IsService(call.DeclaringType), $"{job.Name} calls {call.FullName}");
            Assert.False(IntermediateLanguage.IsAsync(method));
            Assert.Equal(0, IntermediateLanguage.CountDecisions(method.Body));
            Assert.Empty(method.Body.ExceptionHandlers);
        });
    }

    /// <summary>The arguments are stored in the database, and they are the key of the lock.</summary>
    [Fact]
    public void AJobGetsOnlyIdsAndACancellationToken()
    {
        Assert.All(Jobs, job =>
        {
            var types = job.GetParameters().Select(parameter => parameter.ParameterType).ToList();

            Assert.Equal(typeof(CancellationToken), types[^1]);
            Assert.All(types.SkipLast(1), type => Assert.Equal(typeof(Guid), type));
        });
    }

    /// <summary>The host listens to the queues of the constants only: a job in another queue would never run.</summary>
    [Fact]
    public void AJobNamesAKnownQueue()
    {
        var queues = ConstantsOf(typeof(HangfireQueues));

        Assert.All(Jobs, job => Assert.Contains(job.GetCustomAttribute<QueueAttribute>()?.Queue, queues));
    }

    /// <summary>
    /// All background work is a Hangfire job: no hosted service, timer or thread of our own. The one process that Hangfire
    /// runs for us only writes the schedules.
    /// </summary>
    [Fact]
    public void NothingElseRunsInTheBackground()
    {
        var types = SolutionProjects.Instance.All.SelectMany(project => IntermediateLanguage.Open(project.Name).GetTypes()).ToList();

        var processes = types.Where(type => type.Interfaces.Any(implemented => BackgroundTypes.Contains(implemented.InterfaceType.Name))
            || BackgroundTypes.Contains(type.BaseType?.Name));
        Assert.Equal(["RecurringJobSchedule"], processes.Select(type => type.Name));

        var calls = types.SelectMany(type => type.Methods).Where(method => method.HasBody)
            .SelectMany(method => IntermediateLanguage.CallsOf(method.Body).Select(call => $"{call.DeclaringType.Name}.{call.Name}"));
        Assert.Empty(calls.Intersect(BackgroundCalls));
    }

    [Fact]
    public void TheIdsOfTheRecurringJobsAreUnique()
    {
        var ids = ConstantsOf(typeof(JobIds));

        Assert.NotEmpty(ids);
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    private static List<string> ConstantsOf(Type type) => [.. type.GetFields().Select(field => (string)field.GetRawConstantValue()!)];

    private static bool IsService(TypeReference type) =>
        type.Resolve() is { IsInterface: true } resolved && resolved.Module.Assembly.Name.Name == ProjectNames.ApplicationContracts;
}
