using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Mono.Cecil;
using Mono.Cecil.Cil;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// ADR-0021: message keys are constants of the two shared projects. TranslationSeedFileTests looks there for the keys that
/// need a text, so a key created anywhere else would have none and nobody would notice.
/// </summary>
public sealed class MessageKeyTests
{
    private static readonly string[] ProjectsWithKeys = [ProjectNames.DomainSharedLayer, ProjectNames.DomainShared];

    [Fact]
    public void AKeyIsCreatedOnlyAsAConstant()
    {
        // The DbMigrator reads keys from its files and from the table; it does not declare them.
        var creators = SolutionProjects.Instance.All
            .Where(project => project.Name != ProjectNames.DbMigrator)
            .SelectMany(project => FindCreators(project.Name).Select(method => (project.Name, Method: method)))
            .ToList();

        Assert.Equal(ProjectsWithKeys.Order(), creators.Select(creator => creator.Name).Distinct().Order());
        Assert.Empty(creators.Where(creator => !creator.Method.IsStatic || !creator.Method.IsConstructor).Select(creator => creator.Method.FullName));
    }

    /// <summary>
    /// The value of an enum in a message would be its English name in every language: a message takes the key of the word.
    /// The values are in the array of the arguments, so only what is put into an array counts.
    /// </summary>
    [Fact]
    public void NoErrorHasAnEnumAsAValue()
    {
        var methods = SolutionProjects.Instance.All.SelectMany(project => IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(project.Name))).ToList();

        Assert.True(PutsAnEnumIntoAnArray(FindExample()));
        Assert.Empty(methods.Where(method => ThrowsAnError(method) && PutsAnEnumIntoAnArray(method)).Select(method => method.FullName));
    }

    private static ErrorException Example() => new(ErrorCode.Conflict, CommonMessageKeys.Conflict, ErrorCode.Conflict);

    private static MethodDefinition FindExample() =>
        IntermediateLanguage.MethodsOf(IntermediateLanguage.Open(typeof(MessageKeyTests).Assembly)).Single(method => method.Name == nameof(Example));

    private static bool ThrowsAnError(MethodDefinition method) =>
        IntermediateLanguage.CallsOf(method.Body).Any(call => call.Name == ".ctor" && call.DeclaringType.FullName == typeof(ErrorException).FullName);

    private static bool PutsAnEnumIntoAnArray(MethodDefinition method) =>
        method.Body.Instructions.Any(instruction => instruction.OpCode == OpCodes.Box
            && instruction.Next?.OpCode == OpCodes.Stelem_Ref
            && ((TypeReference)instruction.Operand).Resolve() is { IsEnum: true });

    private static IEnumerable<MethodDefinition> FindCreators(string project) =>
        IntermediateLanguage.Open(project).GetTypes()
            .Where(type => type.FullName != typeof(MessageKey).FullName)
            .SelectMany(type => type.Methods)
            .Where(method => method.HasBody && IntermediateLanguage.CallsOf(method.Body).Any(IsKeyConstructor));

    private static bool IsKeyConstructor(MethodReference call) =>
        call.Name == ".ctor" && call.DeclaringType.FullName == typeof(MessageKey).FullName;
}
