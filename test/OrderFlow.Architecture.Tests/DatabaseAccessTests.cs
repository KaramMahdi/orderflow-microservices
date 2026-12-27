using Microsoft.EntityFrameworkCore;
using Mono.Cecil;
using Mono.Cecil.Cil;
using OrderFlow.Architecture.Tests.Infrastructure;
using OrderFlow.EntityFrameworkCore.Orders;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 3 and ADR-0007, beside <see cref="DbContextInjectionTests"/>: nobody goes around the repositories with SQL of
/// their own, and a query runs through IAsyncQueryableExecuter.
/// </summary>
public sealed class DatabaseAccessTests
{
    private const string SqlClientTypePrefix = "Microsoft.Data.SqlClient.Sql";
    private const string QueryableInterface = "IQueryable";

    // SqlConnection and SqlCommand open a way to the database that no repository knows.
    private static readonly string[] ConnectionTypes = ["Connection", "Command", "BulkCopy", "Batch", "DataAdapter"];

    private static readonly string[] RawSqlMethods =
    [
        nameof(RelationalDatabaseFacadeExtensions.ExecuteSql),
        nameof(RelationalDatabaseFacadeExtensions.ExecuteSqlAsync),
        nameof(RelationalDatabaseFacadeExtensions.ExecuteSqlRaw),
        nameof(RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync),
        nameof(RelationalDatabaseFacadeExtensions.ExecuteSqlInterpolated),
        nameof(RelationalDatabaseFacadeExtensions.ExecuteSqlInterpolatedAsync),
        nameof(RelationalDatabaseFacadeExtensions.SqlQuery),
        nameof(RelationalDatabaseFacadeExtensions.SqlQueryRaw),
        nameof(RelationalDatabaseFacadeExtensions.GetDbConnection),
        nameof(RelationalQueryableExtensions.FromSql),
        nameof(RelationalQueryableExtensions.FromSqlRaw),
        nameof(RelationalQueryableExtensions.FromSqlInterpolated),
    ];

    /// <summary>The health check only asks whether the server answers.</summary>
    [Fact]
    public void OnlyTheHealthCheckOpensAConnection()
    {
        var users = FindCallers(call => ConnectionTypes.Any(type => call.DeclaringType.FullName == SqlClientTypePrefix + type));

        Assert.Equal([$"{ProjectNames.HttpApiHost}.HealthChecks.SqlServerHealthCheck"], users);
    }

    /// <summary>
    /// Raw SQL skips the audit interceptor and the soft delete (golden rule 19, ADR-0005). The one statement that we have
    /// sets its audit columns itself, and OrderNumberGeneratorTests checks it.
    /// </summary>
    [Fact]
    public void OnlyTheCounterOfTheOrderNumbersUsesRawSql()
    {
        var users = FindCallers(call => RawSqlMethods.Contains(call.Name) && call.DeclaringType.Namespace == typeof(DbContext).Namespace);

        Assert.Equal([typeof(OrderNumberCounterRepository).FullName], users);
    }

    /// <summary>A query that runs by itself holds a thread until the database answers, and nobody can cancel it.</summary>
    [Fact]
    public void NobodyRunsAQueryWithoutTheExecuter()
    {
        var calls = SolutionProjects.Instance.All.SelectMany(project => FindDirectRuns(IntermediateLanguage.Open(project.Name)));

        Assert.Empty(calls);
    }

    /// <summary>Proves the check above sees every way to run a query.</summary>
    [Theory]
    [InlineData(nameof(WrongReader.Counts))]
    [InlineData(nameof(WrongReader.TakesTheFirst))]
    [InlineData(nameof(WrongReader.MakesAList))]
    [InlineData(nameof(WrongReader.Loops))]
    public void EveryDirectRunIsDetected(string method)
    {
        using var tests = IntermediateLanguage.Open(typeof(WrongReader).Assembly);

        Assert.Contains(FindDirectRuns(tests), call => call.StartsWith($"{nameof(WrongReader)}.{method} ", StringComparison.Ordinal));
    }

    private static IEnumerable<string> FindCallers(Func<MethodReference, bool> isMatch) => SolutionProjects.Instance.All
        .SelectMany(project => IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(project.Name)))
        .Where(method => IntermediateLanguage.InvocationsOf(method.Body).Any(call => isMatch(call.Method)))
        .Select(method => OutermostType(method.DeclaringType).FullName)
        .Distinct();

    private static IEnumerable<string> FindDirectRuns(ModuleDefinition module) =>
        from method in IntermediateLanguage.MethodsOf(module)
        from call in IntermediateLanguage.InvocationsOf(method.Body)
        where RunsAQuery(method, call.Instruction, call.Method)
        select $"{method.DeclaringType.Name}.{method.Name} calls {call.Method.DeclaringType.Name}.{call.Method.Name}";

    /// <summary>
    /// A method of Queryable that gives no new query runs it, for example Count. So does whatever reads the rows of a query
    /// one by one, for example ToList or foreach: there the value just before the call is the query. With a second argument,
    /// as in ToDictionary, that value is another one, and the check does not see the query.
    /// </summary>
    private static bool RunsAQuery(MethodDefinition method, Instruction instruction, MethodReference call) =>
        call.DeclaringType.FullName == typeof(Queryable).FullName
            ? !IsQuery(call.ReturnType)
            : (call.DeclaringType.FullName == typeof(Enumerable).FullName || call.Name == nameof(IEnumerable<int>.GetEnumerator))
                && IsQuery(TypeOfTheValueBefore(method, instruction));

    private static TypeReference? TypeOfTheValueBefore(MethodDefinition method, Instruction instruction)
    {
        var before = instruction.Previous;

        return before?.OpCode.Code switch
        {
            Code.Ldloc_0 => method.Body.Variables[0].VariableType,
            Code.Ldloc_1 => method.Body.Variables[1].VariableType,
            Code.Ldloc_2 => method.Body.Variables[2].VariableType,
            Code.Ldloc_3 => method.Body.Variables[3].VariableType,
            Code.Ldarg_0 => method.HasThis ? method.DeclaringType : method.Parameters[0].ParameterType,
            Code.Ldarg_1 => method.Parameters[method.HasThis ? 0 : 1].ParameterType,
            Code.Ldarg_2 => method.Parameters[method.HasThis ? 1 : 2].ParameterType,
            Code.Ldarg_3 => method.Parameters[method.HasThis ? 2 : 3].ParameterType,
            _ => before?.Operand switch
            {
                VariableReference variable => variable.VariableType,
                ParameterReference parameter => parameter.ParameterType,
                FieldReference field => field.FieldType,
                MethodReference called => called.ReturnType,
                _ => null,
            },
        };
    }

    private static bool IsQuery(TypeReference? type) =>
        type is not null && type.Name.Replace("Ordered", string.Empty, StringComparison.Ordinal).StartsWith(QueryableInterface, StringComparison.Ordinal);

    private static TypeDefinition OutermostType(TypeDefinition type) => type.DeclaringType is null ? type : OutermostType(type.DeclaringType);

    /// <summary>Every method runs a query in its own way.</summary>
    private static class WrongReader
    {
        public static int Counts(IQueryable<int> query) => query.Count(value => value > 0);

        public static int TakesTheFirst(IQueryable<int> query) => query.First(value => value > 0);

        public static List<int> MakesAList(IQueryable<int> query) => query.ToList();

        public static int Loops(IQueryable<int> query)
        {
            var sum = 0;

            foreach (var value in query)
            {
                sum += value;
            }

            return sum;
        }
    }
}
