using System.Reflection;
using Domain.Shared.Layer.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using OrderFlow.HttpApi.Controllers;

namespace OrderFlow.HttpApi.Host.Tests;

/// <summary>Rules of every controller, checked by reflection.</summary>
public sealed class ControllerTests
{
    private static readonly Type[] Controllers =
        [.. typeof(OrdersController).Assembly.GetTypes().Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)];

    private static readonly MethodInfo[] Actions =
        [.. Controllers.SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))];

    // The whole public surface: a new public action must be added here on purpose.
    private static readonly string[] PublicActions =
    [
        "FilesController.DownloadAsync",
        "ProductsController.GetAsync",
        "ProductsController.GetCategoriesAsync",
        "ProductsController.GetCategoryAsync",
        "ProductsController.GetCurrenciesAsync",
        "ProductsController.GetListAsync",
        "ProductsController.SearchAsync",
    ];

    /// <summary>Nothing is public by accident: an action has a known policy, or says that it is anonymous.</summary>
    [Fact]
    public void EveryActionHasAPolicyOrIsAnonymousOnPurpose()
    {
        var policies = typeof(PolicyNames).GetFields().Select(field => (string)field.GetRawConstantValue()!).ToList();

        Assert.NotEmpty(Actions);
        Assert.All(Actions, action =>
        {
            var isAnonymous = action.IsDefined(typeof(AllowAnonymousAttribute));
            var policy = action.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
            Assert.True(isAnonymous ? policy is null : policies.Contains(policy!), $"{NameOf(action)}: policy {policy ?? "none"}");
        });
        Assert.Equal(PublicActions, Actions.Where(action => action.IsDefined(typeof(AllowAnonymousAttribute))).Select(NameOf).Order());
    }

    /// <summary>
    /// An [AllowAnonymous] on a controller opens every action in it, also one that has a policy, and the test above reads the
    /// actions only.
    /// </summary>
    [Fact]
    public void NoControllerDecidesForAllItsActions()
    {
        Assert.NotEmpty(Controllers);
        Assert.All(Controllers, controller => Assert.DoesNotContain(controller.GetCustomAttributes(inherit: true), attribute => attribute is IAllowAnonymous or IAuthorizeData));
    }

    [Fact]
    public void EveryActionCanBeCancelledAndNamesItsMethod()
    {
        Assert.All(Actions, action =>
        {
            Assert.Equal(typeof(CancellationToken), action.GetParameters()[^1].ParameterType);
            Assert.Single(action.GetCustomAttributes<HttpMethodAttribute>());
        });
    }

    /// <summary>
    /// The generated client of the website has a function for each operation id (ADR-0036). Without one the generator invents a
    /// name. <see cref="SwaggerTests"/> knows the full list; this test names the action that was forgotten.
    /// </summary>
    [Fact]
    public void EveryActionHasAnOperationIdOfItsOwn()
    {
        var ids = Actions.ToDictionary(NameOf, action => action.GetCustomAttribute<EndpointNameAttribute>()?.EndpointName);

        Assert.NotEmpty(ids);
        Assert.Empty(ids.Where(id => string.IsNullOrWhiteSpace(id.Value)).Select(id => id.Key));
        Assert.Empty(ids.GroupBy(id => id.Value, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => string.Join(", ", group.Select(id => id.Key))));
    }

    [Fact]
    public void OnlyOrdersUploadsAndPaymentsAreLimited()
    {
        var limited = Actions.Where(action => action.IsDefined(typeof(EnableRateLimitingAttribute)))
            .ToDictionary(NameOf, action => action.GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName);

        Assert.Equal(
            new Dictionary<string, string?>
            {
                ["FilesController.UploadAsync"] = RateLimitPolicies.UploadFile,
                ["OrdersController.CreateAsync"] = RateLimitPolicies.CreateOrder,
                ["PaymentsController.StartAsync"] = RateLimitPolicies.CollectPayment,
                ["PaymentsController.RetryAsync"] = RateLimitPolicies.CollectPayment,
            },
            limited);
    }

    private static string NameOf(MethodInfo action) => $"{action.DeclaringType!.Name}.{action.Name}";
}
