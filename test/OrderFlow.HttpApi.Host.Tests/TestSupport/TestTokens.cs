using System.Security.Cryptography;
using Domain.Shared.Layer.Constants;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace OrderFlow.HttpApi.Host.Tests.TestSupport;

/// <summary>
/// Signs access tokens like those of Keycloak with a key of its own. The host checks them with its real rules;
/// only the metadata is replaced. The tokens of a real Keycloak are tested in Identity.Infrastructure.Tests.
/// </summary>
internal static class TestTokens
{
    private const string Issuer = "https://keycloak.test/realms/orderflow";
    private const string Audience = "orderflow-api";

    private static readonly RsaSecurityKey Key = new(RSA.Create(2048)) { KeyId = "test" };

    public static OpenIdConnectConfiguration Metadata { get; } = CreateMetadata();

    public static string Create(Guid userId, string clientId, params string[] roles) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object>
            {
                [ClaimNames.Subject] = userId.ToString(),
                [ClaimNames.ClientId] = clientId,
                [ClaimNames.Roles] = roles,
            },
        });

    public static string CreateAdmin() => Create(Guid.NewGuid(), "api", RoleNames.Admin);

    private static OpenIdConnectConfiguration CreateMetadata()
    {
        var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
        metadata.SigningKeys.Add(Key);

        return metadata;
    }
}
