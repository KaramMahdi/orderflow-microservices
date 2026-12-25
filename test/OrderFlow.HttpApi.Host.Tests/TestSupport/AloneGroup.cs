namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>
/// For tests that start a host but need no database. They do not run beside the others: the logger of Hangfire is static,
/// so the lines of one host would appear in the log of another one, which the logging tests read.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AloneGroup
{
    public const string Name = "Alone";
}
