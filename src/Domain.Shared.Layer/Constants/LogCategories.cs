namespace Domain.Shared.Layer.Constants;

/// <summary>The log categories that are not the name of a class.</summary>
public static class LogCategories
{
    /// <summary>Who signed in, who was refused, and who changed the roles of a user.</summary>
    public const string Audit = nameof(Audit);
}
