using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MethodBody = Mono.Cecil.Cil.MethodBody;

namespace OrderFlow.Architecture.Tests.Infrastructure;

/// <summary>Reads the compiled code of the assemblies, for the rules about what a method does.</summary>
internal static class IntermediateLanguage
{
    private const string AsyncStateMachineAttribute = "System.Runtime.CompilerServices.AsyncStateMachineAttribute";
    private const string MoveNext = "MoveNext";

    /// <summary>Opens the assembly of a project.</summary>
    public static ModuleDefinition Open(string project) => Open(Assembly.Load(new AssemblyName(project)));

    /// <summary>Opens a loaded assembly.</summary>
    public static ModuleDefinition Open(Assembly assembly) => ModuleDefinition.ReadModule(assembly.Location);

    public static bool IsAsync(MethodDefinition method) => FindStateMachine(method) is not null;

    /// <summary>The code of the method. The compiler moves the code of an async method into its state machine.</summary>
    public static MethodBody BodyOf(MethodDefinition method) =>
        FindStateMachine(method)?.Methods.Single(candidate => candidate.Name == MoveNext).Body ?? method.Body;

    /// <summary>The methods and constructors that a body calls, in the order of the code.</summary>
    public static IEnumerable<MethodReference> CallsOf(MethodBody body) =>
        body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>();

    /// <summary>
    /// The instructions that call a method or create an object. An expression tree only names its methods, and SQL Server
    /// runs them, so they are not here.
    /// </summary>
    public static IEnumerable<(Instruction Instruction, MethodReference Method)> InvocationsOf(MethodBody body) =>
        body.Instructions
            .Where(instruction => instruction.OpCode.FlowControl == FlowControl.Call && instruction.Operand is MethodReference)
            .Select(instruction => (instruction, (MethodReference)instruction.Operand));

    /// <summary>Every method of a module that has code, nested and generated types included.</summary>
    public static IEnumerable<MethodDefinition> MethodsOf(ModuleDefinition module) =>
        module.GetTypes().SelectMany(type => type.Methods).Where(method => method.HasBody);

    /// <summary>The number of places where the code decides which way to go: if, ?:, ??, &amp;&amp;, switch and loops.</summary>
    public static int CountDecisions(MethodBody body) =>
        body.Instructions.Count(instruction => instruction.OpCode.FlowControl == FlowControl.Cond_Branch);

    private static TypeDefinition? FindStateMachine(MethodDefinition method) =>
        method.CustomAttributes
            .Where(attribute => attribute.AttributeType.FullName == AsyncStateMachineAttribute)
            .Select(attribute => ((TypeReference)attribute.ConstructorArguments[0].Value).Resolve())
            .SingleOrDefault();
}
