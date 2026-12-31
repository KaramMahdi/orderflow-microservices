using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.HttpApi.Constants;

namespace OrderFlow.HttpApi.Controllers;

/// <summary>Customers.</summary>
/// <param name="customerAppService">The customers.</param>
[ApiController]
[Route(ApiRoutes.Customers.Root)]
public sealed class CustomersController(ICustomerAppService customerAppService) : ControllerBase
{
    /// <summary>Registers the signed-in user as a customer, after the registration on the Keycloak page.</summary>
    /// <param name="input">The customer.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost]
    [EndpointName(OperationIds.RegisterCustomer)]
    [Authorize(PolicyNames.CustomersOwn)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerDto>> RegisterAsync(RegisterCustomerDto input, CancellationToken cancellationToken)
    {
        var result = await customerAppService.RegisterAsync(input, cancellationToken);

        return CreatedAtAction(nameof(GetMineAsync), result);
    }

    /// <summary>Returns the customer of the signed-in user.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Customers.Me)]
    [EndpointName(OperationIds.GetMyCustomer)]
    [Authorize(PolicyNames.CustomersOwn)]
    public async Task<ActionResult<CustomerDto>> GetMineAsync(CancellationToken cancellationToken) =>
        await customerAppService.GetMineAsync(cancellationToken);

    /// <summary>Changes the name, the email and the address of the signed-in customer. Orders that exist do not change.</summary>
    /// <param name="input">The new details.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPut(ApiRoutes.Customers.Me)]
    [EndpointName(OperationIds.UpdateMyCustomer)]
    [Authorize(PolicyNames.CustomersOwn)]
    public async Task<ActionResult<CustomerDto>> UpdateMineAsync(UpdateCustomerDto input, CancellationToken cancellationToken) =>
        await customerAppService.UpdateMineAsync(input, cancellationToken);

    /// <summary>Returns a customer.</summary>
    /// <param name="id">The customer id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Customers.Item)]
    [EndpointName(OperationIds.GetCustomer)]
    [Authorize(PolicyNames.CustomersRead)]
    public async Task<ActionResult<CustomerAdminDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await customerAppService.GetAsync(id, cancellationToken);

    /// <summary>Returns a page of the customers.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet]
    [EndpointName(OperationIds.GetCustomers)]
    [Authorize(PolicyNames.CustomersRead)]
    public async Task<ActionResult<PagedResultDto<CustomerAdminDto>>> GetListAsync([FromQuery] PagedRequestDto input, CancellationToken cancellationToken) =>
        await customerAppService.GetListAsync(input, cancellationToken);
}
