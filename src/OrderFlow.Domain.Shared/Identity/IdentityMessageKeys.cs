using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;

namespace OrderFlow.Domain.Shared.Identity;

/// <summary>Message keys of the Identity module (ADR-0021).</summary>
public static class IdentityMessageKeys
{
    /// <summary>A user does not exist. Arguments: the user id.</summary>
    public static readonly MessageKey UserNotFound = new(Modules.Identity, nameof(UserNotFound));

    /// <summary>A role cannot be assigned or removed. Arguments: the role.</summary>
    public static readonly MessageKey RoleNotAssignable = new(Modules.Identity, nameof(RoleNotAssignable));

    /// <summary>Administrators cannot disable themselves or remove their own role Admin. No arguments.</summary>
    public static readonly MessageKey OwnAdminAccessIsKept = new(Modules.Identity, nameof(OwnAdminAccessIsKept));
}
