using System.Reflection;
using OrderFlow.Application.Contracts.Orders;

namespace OrderFlow.Application.Tests.Contracts;

/// <summary>The DTOs the application service interfaces receive and return, with the types nested in them.</summary>
internal static class ContractTypes
{
    /// <summary>Every method of every application service interface.</summary>
    public static IReadOnlyList<MethodInfo> Methods { get; } =
        [.. typeof(IOrderAppService).Assembly.GetTypes().Where(type => type.IsInterface && type.Name.EndsWith("AppService", StringComparison.Ordinal)).SelectMany(type => type.GetMethods())];

    /// <summary>The input DTOs, as the methods receive them.</summary>
    public static IReadOnlyList<Type> Inputs { get; } =
        [.. Methods.SelectMany(method => method.GetParameters()).Select(parameter => parameter.ParameterType).Where(type => type.Name.EndsWith("Dto", StringComparison.Ordinal)).Distinct()];

    /// <summary>The input DTOs and the types of their members.</summary>
    public static IReadOnlyList<Type> InputsWithNested { get; } = [.. Inputs.SelectMany(WithNested).Distinct()];

    /// <summary>The output DTOs and the types of their members.</summary>
    public static IReadOnlyList<Type> Outputs { get; } = [.. Methods.SelectMany(method => WithNested(method.ReturnType)).Distinct()];

    /// <summary>The type, its generic or array arguments and the types of its members, without framework types and enums.</summary>
    private static IEnumerable<Type> WithNested(Type type)
    {
        if (type.IsGenericType || type.IsArray)
        {
            return (type.IsArray ? [type.GetElementType()!] : type.GetGenericArguments()).SelectMany(WithNested);
        }

        return type.Namespace?.StartsWith(nameof(System), StringComparison.Ordinal) != false || type.IsEnum
            ? []
            : type.GetProperties().SelectMany(property => WithNested(property.PropertyType)).Prepend(type);
    }
}
