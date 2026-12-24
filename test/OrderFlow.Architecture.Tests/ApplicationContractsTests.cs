using System.Reflection;
using Domain.Shared.Layer.DomainModel;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// The contracts show DTOs only: a client never receives or sends an entity, an aggregate or a value object.
/// Every public method is checked, property accessors included, down to array and generic arguments.
/// </summary>
public sealed class ApplicationContractsTests
{
    private const BindingFlags PublicMembers = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;

    [Fact]
    public void NoDomainTypeAppearsInAPublicMethod()
    {
        var methods = Assembly.Load(new AssemblyName(ProjectNames.ApplicationContracts)).GetExportedTypes()
            .SelectMany(type => type.GetMethods(PublicMembers))
            .ToList();

        Assert.NotEmpty(methods);
        Assert.Empty(methods.Where(ShowsTheDomain).Select(method => $"{method.DeclaringType}.{method.Name}").Distinct());
    }

    /// <summary>Proves the check above sees every place a domain type can hide in.</summary>
    [Theory]
    [InlineData(nameof(WrongContract.Returns))]
    [InlineData(nameof(WrongContract.Receives))]
    [InlineData(nameof(WrongContract.ReturnsNested))]
    [InlineData(nameof(WrongContract.ReceivesArray))]
    [InlineData(nameof(WrongContract.ReturnsValueObject))]
    [InlineData("get_" + nameof(WrongContract.Property))]
    [InlineData(nameof(WrongContract.IsGeneric))]
    public void EveryWayToShowADomainTypeIsDetected(string method)
    {
        Assert.True(ShowsTheDomain(typeof(WrongContract).GetMethod(method, PublicMembers)!));
    }

    private static bool ShowsTheDomain(MethodInfo method) =>
        method.GetParameters().Select(parameter => parameter.ParameterType)
            .Append(method.ReturnType)
            .Concat(method.GetGenericArguments())
            .SelectMany(Unwrap)
            .Any(IsDomainType);

    /// <summary>The type itself and what it is made of: Task&lt;List&lt;Order&gt;&gt; gives Task, List and Order.</summary>
    private static IEnumerable<Type> Unwrap(Type type)
    {
        if (type.IsGenericParameter)
        {
            return type.GetGenericParameterConstraints().SelectMany(Unwrap);
        }

        return (type.HasElementType ? [type.GetElementType()!] : type.GetGenericArguments()).SelectMany(Unwrap).Prepend(type);
    }

    private static bool IsDomainType(Type type) =>
        typeof(Entity).IsAssignableFrom(type)
        || typeof(ValueObject).IsAssignableFrom(type)
        || type.Assembly.GetName().Name == ProjectNames.Domain;

    private abstract class WrongContract
    {
        public abstract AggregateRoot Property { get; }

        public abstract Entity Returns();

        public abstract void Receives(AggregateRoot value);

        public abstract Task<IReadOnlyList<AggregateRoot>> ReturnsNested();

        public abstract void ReceivesArray(Entity[] values);

        public abstract ValueObject ReturnsValueObject();

        public abstract void IsGeneric<T>()
            where T : Entity;
    }
}
