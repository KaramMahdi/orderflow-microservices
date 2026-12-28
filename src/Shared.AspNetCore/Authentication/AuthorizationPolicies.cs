using Domain.Shared.Layer.Constants;

namespace Shared.AspNetCore.Authentication;

/// <summary>The roles of each policy, defined once: the access matrix of the plan.</summary>
internal static class AuthorizationPolicies
{
    private static readonly string[] Staff = [.. RoleNames.Staff];

    /// <summary>One entry per name in <see cref="PolicyNames"/>. One of the roles is enough.</summary>
    public static IReadOnlyDictionary<string, string[]> Roles { get; } = new Dictionary<string, string[]>
    {
        [PolicyNames.ProductsManage] = Staff,
        [PolicyNames.CustomersOwn] = [RoleNames.Customer],
        [PolicyNames.CustomersRead] = Staff,
        [PolicyNames.OrdersOwn] = [RoleNames.Customer],
        [PolicyNames.OrdersManage] = Staff,
        [PolicyNames.PaymentsOwn] = [RoleNames.Customer],
        [PolicyNames.PaymentsRead] = Staff,
        [PolicyNames.NotificationsOwn] = [RoleNames.Customer],
        [PolicyNames.FilesUpload] = Staff,
        [PolicyNames.FilesRead] = Staff,
        [PolicyNames.UsersManage] = [RoleNames.Admin],
    };
}
