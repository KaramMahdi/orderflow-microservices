using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OrderFlow.Application.Contracts.Identity;
using OrderFlow.Application.Contracts.Identity.Dtos;
using OrderFlow.HttpApi.Constants;

namespace OrderFlow.HttpApi.Controllers;

/// <summary>Users and roles. Users register and sign in on the Keycloak page, so nothing here creates a user or sees a password (ADR-0025).</summary>
/// <param name="userAppService">The users.</param>
[ApiController]
[Route(ApiRoutes.Users.Root)]
public sealed class UsersController(IUserAppService userAppService) : ControllerBase
{
    /// <summary>Returns a page of the users.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet]
    [EndpointName(OperationIds.GetUsers)]
    [Authorize(PolicyNames.UsersManage)]
    public async Task<ActionResult<PagedResultDto<UserListItemDto>>> GetListAsync([FromQuery] PagedRequestDto input, CancellationToken cancellationToken) =>
        await userAppService.GetListAsync(input, cancellationToken);

    /// <summary>Returns a user with its roles.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Users.Item)]
    [EndpointName(OperationIds.GetUser)]
    [Authorize(PolicyNames.UsersManage)]
    public async Task<ActionResult<UserDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await userAppService.GetAsync(id, cancellationToken);

    /// <summary>Gives a user the role Admin or Manager.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPut(ApiRoutes.Users.Role)]
    [EndpointName(OperationIds.AssignUserRole)]
    [Authorize(PolicyNames.UsersManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken)
    {
        await userAppService.AssignRoleAsync(id, role, cancellationToken);

        return NoContent();
    }

    /// <summary>Takes the role Admin or Manager from a user.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="role">The role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpDelete(ApiRoutes.Users.Role)]
    [EndpointName(OperationIds.RemoveUserRole)]
    [Authorize(PolicyNames.UsersManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveRoleAsync(Guid id, string role, CancellationToken cancellationToken)
    {
        await userAppService.RemoveRoleAsync(id, role, cancellationToken);

        return NoContent();
    }

    /// <summary>Stops a user from signing in.</summary>
    /// <param name="id">The user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost(ApiRoutes.Users.Disable)]
    [EndpointName(OperationIds.DisableUser)]
    [Authorize(PolicyNames.UsersManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        await userAppService.DisableAsync(id, cancellationToken);

        return NoContent();
    }
}
