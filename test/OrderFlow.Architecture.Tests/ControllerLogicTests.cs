using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Mono.Cecil;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 1: a controller binds a DTO, calls one Application Service method and returns the result. Checked on the
/// compiled code, so it does not matter how an action is written.
/// </summary>
public sealed class ControllerLogicTests
{
    // An async method with one await decides twice by itself: where to go on, and whether the task is already finished.
    private const int DecisionsOfOneAwait = 2;

    // And it catches once: the exception goes into the returned task.
    private const int HandlersOfAnAsyncMethod = 1;

    private const string GetterPrefix = "get_";
    private const string ImplicitConversion = "op_Implicit";
    private const string AnonymousTypePrefix = "<>f__AnonymousType";
    private const string AwaitNamespace = "System.Runtime.CompilerServices";

    // What an action can do beside its service call: build the response.
    private static readonly string[] ResponseMethods = [nameof(ControllerBase.CreatedAtAction), nameof(ControllerBase.File), nameof(ControllerBase.NoContent)];

    private static readonly ModuleDefinition HttpApi = IntermediateLanguage.Open(ProjectNames.HttpApi);

    /// <summary>Of our assemblies, the controllers know the contracts and the shared types of their DTOs, constants and enums.</summary>
    [Fact]
    public void ControllersReferenceOnlyTheContracts()
    {
        string[] allowed = [ProjectNames.ApplicationContracts, ProjectNames.DomainShared, ProjectNames.DomainSharedLayer];

        var references = HttpApi.AssemblyReferences.Select(reference => reference.Name)
            .Intersect(SolutionProjects.Instance.All.Select(project => project.Name))
            .ToList();

        Assert.Contains(ProjectNames.ApplicationContracts, references);
        Assert.Empty(references.Except(allowed));
    }

    [Fact]
    public void AControllerReceivesOnlyApplicationServices()
    {
        var parameters = Controllers().SelectMany(type => type.Methods.Where(method => method.IsConstructor))
            .SelectMany(constructor => constructor.Parameters)
            .ToList();

        Assert.NotEmpty(parameters);
        Assert.All(parameters, parameter => Assert.True(IsService(parameter.ParameterType), parameter.ParameterType.FullName));
    }

    [Fact]
    public void EveryActionCallsOneServiceMethodAndDoesNothingElse()
    {
        var actions = Controllers().SelectMany(type => type.Methods.Where(method => !method.IsConstructor)).ToList();

        Assert.NotEmpty(actions);
        Assert.Empty(actions.SelectMany(action => FindLogic(action).Select(finding => $"{action.DeclaringType.Name}.{action.Name}: {finding}")));
    }

    /// <summary>Proves the check above sees logic, however it hides.</summary>
    [Theory]
    [InlineData(nameof(WrongController.CallsNothing), "calls 0 service methods")]
    [InlineData(nameof(WrongController.CallsTwice), "calls 2 service methods")]
    [InlineData(nameof(WrongController.Decides), "decides something")]
    [InlineData(nameof(WrongController.ReplacesNull), "decides something")]
    [InlineData(nameof(WrongController.Catches), "handles an exception")]
    [InlineData(nameof(WrongController.ChangesTheInput), "calls CreateCategoryDto..ctor")]
    [InlineData(nameof(WrongController.ReadsTheRequest), "calls ControllerBase.get_Request")]
    [InlineData(nameof(WrongController.UsesAHelper), "calls WrongController.Helper")]
    [InlineData(nameof(WrongController.DecidesWithoutAwait), "decides something")]
    public void EveryKindOfLogicIsDetected(string action, string finding)
    {
        using var tests = IntermediateLanguage.Open(Assembly.GetExecutingAssembly());
        var controller = tests.GetTypes().Single(type => type.Name == nameof(WrongController));

        Assert.Contains(finding, FindLogic(controller.Methods.Single(method => method.Name == action)));
    }

    private static IEnumerable<TypeDefinition> Controllers() => HttpApi.GetTypes().Where(type => type.BaseType?.Name == nameof(ControllerBase));

    private static IEnumerable<string> FindLogic(MethodDefinition action)
    {
        var body = IntermediateLanguage.BodyOf(action);
        var isAsync = IntermediateLanguage.IsAsync(action);
        var serviceCalls = 0;

        foreach (var call in IntermediateLanguage.CallsOf(body))
        {
            if (IsService(call.DeclaringType))
            {
                serviceCalls++;
            }
            else if (!IsPlumbing(call, hasResult: serviceCalls > 0))
            {
                yield return $"calls {call.DeclaringType.Name}.{call.Name}";
            }
        }

        if (serviceCalls != 1)
        {
            yield return $"calls {serviceCalls} service methods";
        }

        if (IntermediateLanguage.CountDecisions(body) > (isAsync ? DecisionsOfOneAwait : 0))
        {
            yield return "decides something";
        }

        if (body.ExceptionHandlers.Count > (isAsync ? HandlersOfAnAsyncMethod : 0))
        {
            yield return "handles an exception";
        }
    }

    private static bool IsService(TypeReference type) =>
        type.Resolve() is { IsInterface: true } resolved && IsFrom(resolved, ProjectNames.ApplicationContracts);

    /// <summary>
    /// The await itself, the response, and the id of the result for the address of a new record. A value of the input
    /// has no reason to be read, so a getter counts only after the service call.
    /// </summary>
    private static bool IsPlumbing(MethodReference call, bool hasResult)
    {
        var type = call.DeclaringType;

        return type.Namespace == AwaitNamespace
            || (type.Namespace == typeof(Task).Namespace && call.Name == nameof(Task.GetAwaiter))
            || (type.Name == nameof(ControllerBase) && ResponseMethods.Contains(call.Name))
            || (type.Name == typeof(ActionResult<>).Name && call.Name == ImplicitConversion)
            || type.Name.StartsWith(AnonymousTypePrefix, StringComparison.Ordinal)
            || (hasResult && call.Name.StartsWith(GetterPrefix, StringComparison.Ordinal) && IsFrom(type.Resolve(), ProjectNames.ApplicationContracts));
    }

    private static bool IsFrom(TypeDefinition type, string project) => type.Module.Assembly.Name.Name == project;

    /// <summary>Every action of this controller breaks the rule in its own way.</summary>
    private sealed class WrongController(ICategoryAppService service) : ControllerBase
    {
        public NoContentResult CallsNothing() => NoContent();

        public async Task<ActionResult<CategoryDto>> CallsTwice(Guid id)
        {
            await service.GetAsync(id);

            return await service.GetAsync(id);
        }

        public async Task<ActionResult<CategoryDto>> Decides(Guid id, bool isKnown)
        {
            if (!isKnown)
            {
                return NoContent();
            }

            return await service.GetAsync(id);
        }

        public async Task<ActionResult<CategoryAdminDto>> ReplacesNull(CreateCategoryDto? input) =>
            await service.CreateAsync(input ?? new CreateCategoryDto());

        public async Task<ActionResult<CategoryDto>> Catches(Guid id)
        {
            try
            {
                return await service.GetAsync(id);
            }
            catch (InvalidOperationException)
            {
                return NoContent();
            }
        }

        public async Task<ActionResult<CategoryAdminDto>> ChangesTheInput(CreateCategoryDto input) =>
            await service.CreateAsync(new CreateCategoryDto { Name = input.Name });

        public async Task<ActionResult<CategoryDto>> ReadsTheRequest() =>
            await service.GetAsync(Guid.Parse(Request.Path.Value!));

        public async Task<ActionResult<CategoryDto>> UsesAHelper(Guid id) => await service.GetAsync(Helper(id));

        public Task<CategoryDto> DecidesWithoutAwait(Guid id, bool isKnown) => service.GetAsync(isKnown ? id : default);

        private static Guid Helper(Guid id) => id;
    }
}
