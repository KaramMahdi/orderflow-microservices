using Mapster;
using OrderFlow.Application.Contracts.Files.Dtos;
using OrderFlow.Application.Tests.Contracts;
using OrderFlow.Domain.Catalog;

namespace OrderFlow.Application.Tests;

/// <summary>The Mapster configuration.</summary>
public sealed class MappingTests
{
    /// <summary>Compiles every mapping, in memory and as a projection. A DTO member without a source fails.</summary>
    [Fact]
    public void EveryMappingIsValid()
    {
        var config = ServiceCollectionExtensions.CreateMappingConfig();

        Assert.NotEmpty(config.RuleMap);
        config.Compile();
        config.CompileProjection();
    }

    /// <summary>A DTO nobody registered would be mapped by convention only, and the test above would not see it.</summary>
    [Fact]
    public void EveryOutputDtoHasAMapping()
    {
        var mapped = ServiceCollectionExtensions.CreateMappingConfig().RuleMap.Keys.Select(rule => rule.Destination);

        // A download has an open stream, which no record has.
        Assert.Equal([typeof(FileContentDto)], ContractTypes.Outputs.Except(mapped));
    }

    /// <summary>Proves that an invalid mapping does fail.</summary>
    [Fact]
    public void AMemberWithoutASourceIsDetected()
    {
        var config = ServiceCollectionExtensions.CreateMappingConfig();
        config.NewConfig<Category, DtoWithAnUnknownMember>();

        Assert.ThrowsAny<Exception>(() => config.Compile());
        Assert.ThrowsAny<Exception>(() => config.CompileProjection());
    }

    private sealed class DtoWithAnUnknownMember
    {
        public required string Name { get; init; }

        public required string NotInTheEntity { get; init; }
    }
}
