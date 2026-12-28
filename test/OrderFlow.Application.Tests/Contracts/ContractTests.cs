using System.Collections;
using System.Reflection;
using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.DomainModel;
using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Orders;

namespace OrderFlow.Application.Tests.Contracts;

/// <summary>Rules of every DTO, checked on the methods of the application service interfaces.</summary>
public sealed class ContractTests
{
    private const string AdminSuffix = "AdminDto";

    private static readonly string[] AuditNames =
        [.. typeof(AuditColumns).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!)];

    // What the system sets: a client that sends one of these must have no field to bind it to (no mass assignment).
    private static readonly string[] ForbiddenInputNames = [nameof(Entity.Id), nameof(Order.OrderNumber), .. AuditNames];

    [Fact]
    public void AnInputHasNoIdOrderNumberOrAuditProperty()
    {
        Assert.Equal(6, AuditNames.Length);
        Assert.NotEmpty(ContractTypes.InputsWithNested);
        Assert.Empty(ContractTypes.InputsWithNested.SelectMany(type => type.GetProperties()
            .Where(property => ForbiddenInputNames.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
            .Select(property => $"{type.Name}.{property.Name}")));
    }

    [Fact]
    public void OnlyAdminDtosShowTheAuditColumns()
    {
        Assert.Contains(ContractTypes.Outputs, IsForAdmin);
        Assert.All(ContractTypes.Outputs, type => Assert.Equal(
            IsForAdmin(type) ? AuditNames.Order() : [],
            type.GetProperties().Select(property => property.Name).Intersect(AuditNames).Order()));
    }

    [Fact]
    public void EveryInputHasOneValidator()
    {
        var validated = typeof(IInputValidator<>).Assembly.GetTypes()
            .SelectMany(type => type.GetInterfaces())
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IInputValidator<>))
            .Select(type => type.GetGenericArguments()[0].Name);

        Assert.Equal(ContractTypes.Inputs.Select(type => type.Name).Order(), validated.Order());
    }

    /// <summary>ADR-0006: a list that is not a page would grow with the table until it fills the memory (golden rule 10).</summary>
    [Fact]
    public void EveryListIsAPage()
    {
        var results = ContractTypes.Methods.Select(method => (method, Type: method.ReturnType.GetGenericArguments().SingleOrDefault())).ToList();

        Assert.Contains(results, result => result.Type?.Name == typeof(PagedResultDto<>).Name);
        Assert.Empty(results
            .Where(result => result.Type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(result.Type))
            .Select(result => $"{result.method.DeclaringType!.Name}.{result.method.Name}"));
    }

    private static bool IsForAdmin(Type type) => type.Name.EndsWith(AdminSuffix, StringComparison.Ordinal);
}
