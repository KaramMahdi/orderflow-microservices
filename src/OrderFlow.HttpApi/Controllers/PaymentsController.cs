using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.HttpApi.Constants;

namespace OrderFlow.HttpApi.Controllers;

/// <summary>Payments. A customer sees only the own ones.</summary>
/// <param name="paymentAppService">The payments.</param>
[ApiController]
[Route(ApiRoutes.Payments.Root)]
public sealed class PaymentsController(IPaymentAppService paymentAppService) : ControllerBase
{
    /// <summary>
    /// Starts the payment of an order of the signed-in customer and collects it. The status of the payment is the outcome.
    /// </summary>
    /// <param name="input">The order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost]
    [EndpointName(OperationIds.StartPayment)]
    [Authorize(PolicyNames.PaymentsOwn)]
    [EnableRateLimiting(RateLimitPolicies.CollectPayment)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentDto>> StartAsync(StartPaymentDto input, CancellationToken cancellationToken)
    {
        var result = await paymentAppService.StartAsync(input, cancellationToken);

        return CreatedAtAction(nameof(GetMyListAsync), new { orderId = result.OrderId }, result);
    }

    /// <summary>Tries a payment of the signed-in customer again, after it was declined or the provider did not answer.</summary>
    /// <param name="id">The payment id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpPost(ApiRoutes.Payments.Attempts)]
    [EndpointName(OperationIds.RetryPayment)]
    [Authorize(PolicyNames.PaymentsOwn)]
    [EnableRateLimiting(RateLimitPolicies.CollectPayment)]
    public async Task<ActionResult<PaymentDto>> RetryAsync(Guid id, CancellationToken cancellationToken) =>
        await paymentAppService.RetryAsync(id, cancellationToken);

    /// <summary>Returns a page of the payments of an order of the signed-in customer.</summary>
    /// <param name="input">The order and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Payments.Mine)]
    [EndpointName(OperationIds.GetMyPayments)]
    [Authorize(PolicyNames.PaymentsOwn)]
    public async Task<ActionResult<PagedResultDto<PaymentDto>>> GetMyListAsync([FromQuery] GetOrderPaymentsDto input, CancellationToken cancellationToken) =>
        await paymentAppService.GetMyListAsync(input, cancellationToken);

    /// <summary>Returns a page of the payments of any order.</summary>
    /// <param name="input">The order and the page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet]
    [EndpointName(OperationIds.GetPayments)]
    [Authorize(PolicyNames.PaymentsRead)]
    public async Task<ActionResult<PagedResultDto<PaymentAdminDto>>> GetListAsync([FromQuery] GetOrderPaymentsDto input, CancellationToken cancellationToken) =>
        await paymentAppService.GetListAsync(input, cancellationToken);

    /// <summary>Returns any payment.</summary>
    /// <param name="id">The payment id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    [HttpGet(ApiRoutes.Payments.Item)]
    [EndpointName(OperationIds.GetPayment)]
    [Authorize(PolicyNames.PaymentsRead)]
    public async Task<ActionResult<PaymentAdminDto>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await paymentAppService.GetAsync(id, cancellationToken);
}
