using System.Reflection;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Architecture.Tests.Infrastructure;
using OrderFlow.EntityFrameworkCore;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 3 and ADR-0007: only the repositories, the unit of work and
/// the class that applies the migrations receive the DbContext.
/// Covers constructors and public methods, because ASP.NET Core also injects into action and middleware methods.
/// </summary>
public sealed class DbContextInjectionTests
{
    private static readonly Type[] AllowedBesideRepositories = [typeof(DatabaseMigrator), typeof(UnitOfWork)];

    [Fact]
    public void OnlyRepositoriesTheUnitOfWorkAndTheDatabaseMigratorReceiveTheDbContext()
    {
        var receivers = SolutionProjects.Instance.All
            .SelectMany(project => Assembly.Load(new AssemblyName(project.Name)).GetTypes())
            .Where(ReceivesDbContext)
            .ToList();

        Assert.All(AllowedBesideRepositories, type => Assert.Contains(type, receivers));
        Assert.Empty(receivers.Where(type => !AllowedBesideRepositories.Contains(type) && !IsRepository(type)).Select(type => type.FullName));
    }

    /// <summary>Proves the check above sees every way to receive a context.</summary>
    [Theory]
    [InlineData(typeof(ReceivesInConstructor))]
    [InlineData(typeof(ReceivesBaseType))]
    [InlineData(typeof(ReceivesFactory))]
    [InlineData(typeof(ReceivesInMethod))]
    public void EveryWayToReceiveTheDbContextIsDetected(Type type)
    {
        Assert.True(ReceivesDbContext(type));
        Assert.False(IsRepository(type));
    }

    private static bool ReceivesDbContext(Type type)
    {
        const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;

        return type.GetConstructors(Declared | BindingFlags.NonPublic).Cast<MethodBase>()
            .Concat(type.GetMethods(Declared))
            .SelectMany(method => method.GetParameters())
            .Any(parameter => IsDbContext(parameter.ParameterType));
    }

    private static bool IsDbContext(Type type) =>
        typeof(DbContext).IsAssignableFrom(type)
        || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IDbContextFactory<>));

    private static bool IsRepository(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(EfRepository<>))
            {
                return true;
            }
        }

        return false;
    }

#pragma warning disable CS9113 // The parameter is unread: only the signature matters here.
    private sealed class ReceivesInConstructor(OrderFlowDbContext dbContext);

    private sealed class ReceivesBaseType(DbContext dbContext);

    private sealed class ReceivesFactory(IDbContextFactory<OrderFlowDbContext> factory);
#pragma warning restore CS9113

    private sealed class ReceivesInMethod
    {
        public static void Invoke(OrderFlowDbContext dbContext) => ArgumentNullException.ThrowIfNull(dbContext);
    }
}
