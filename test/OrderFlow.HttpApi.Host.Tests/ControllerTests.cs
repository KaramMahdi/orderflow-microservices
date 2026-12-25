using System.Reflection;
using Domain.Shared.Layer.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.RateLimiting;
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
        "ProductsController.GetAsync",
        "ProductsController.GetCategoriesAsync",
        "ProductsController.GetCategoryAsync",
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

    [Fact]
    public void EveryActionCanBeCancelledAndNamesItsMethod()
    {
        Assert.All(Actions, action =>
        {
            Assert.Equal(typeof(CancellationToken), action.GetParameters()[^1].ParameterType);
            Assert.Single(action.GetCustomAttributes<HttpMethodAttribute>());
        });
    }

    [Fact]
    public void OnlyTheCreationOfAnOrderIsLimited()
    {
        var limited = Assert.Single(Actions, action => action.IsDefined(typeof(EnableRateLimitingAttribute)));

        Assert.Equal("OrdersController.CreateAsync", NameOf(limited));
        Assert.Equal(RateLimitPolicies.CreateOrder, limited.GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName);
    }

    private static string NameOf(MethodInfo action) => $"{action.DeclaringType!.Name}.{action.Name}";
}
