namespace Domain.Shared.Layer.Constants;

/// <summary>The log categories that are not the name of a class.</summary>
public static class LogCategories
{
    /// <summary>Which token or permission was refused, and who changed the roles of a user. The logins are in the log of Keycloak (ADR-0025).</summary>
    public const string Audit = nameof(Audit);
}
