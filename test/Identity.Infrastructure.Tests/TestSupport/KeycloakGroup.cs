namespace Identity.Infrastructure.Tests.TestSupport;

/// <summary>Groups the tests that need Keycloak; the container starts only when one of them runs.</summary>
[CollectionDefinition(Name)]
public sealed class KeycloakGroup : ICollectionFixture<KeycloakFixture>
{
    public const string Name = "Keycloak";
}
