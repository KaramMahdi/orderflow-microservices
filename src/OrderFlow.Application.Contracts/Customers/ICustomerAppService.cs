using Domain.Shared.Layer.Dtos;
using OrderFlow.Application.Contracts.Customers.Dtos;

namespace OrderFlow.Application.Contracts.Customers;

/// <summary>
/// The use cases of customers.
/// </summary>
public interface ICustomerAppService
{
    /// <summary>Registers the signed-in user as a customer.</summary>
    /// <param name="input">The customer.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CustomerDto> RegisterAsync(RegisterCustomerDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns the customer of the signed-in user.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CustomerDto> GetMineAsync(CancellationToken cancellationToken = default);

    /// <summary>Changes the name, the email and the address of the signed-in customer. Orders that exist do not change.</summary>
    /// <param name="input">The new details.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CustomerDto> UpdateMineAsync(UpdateCustomerDto input, CancellationToken cancellationToken = default);

    /// <summary>Returns a customer. Administration only.</summary>
    /// <param name="id">The customer id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CustomerAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a page of the customers, sorted by email. Administration only.</summary>
    /// <param name="input">The page.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<PagedResultDto<CustomerAdminDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default);
}
