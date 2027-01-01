using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Logging;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Shared.Customers;

namespace OrderFlow.Application.Customers;

/// <summary>The use cases of customers.</summary>
public sealed class CustomerAppService(
    CustomerManager customerManager,
    ICustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    IRequestContext requestContext,
    CurrentCustomerReader currentCustomerReader,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<RegisterCustomerDto> registerValidator,
    IInputValidator<UpdateCustomerDto> updateValidator,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<CustomerAppService> logger) : ICustomerAppService
{
    /// <inheritdoc />
    public async Task<CustomerDto> RegisterAsync(RegisterCustomerDto input, CancellationToken cancellationToken = default)
    {
        var userId = requestContext.GetRequiredUserId();
        registerValidator.Validate(input);
        logger.RegisteringCustomer();

        var address = InputCheck.ToAddress(input.Address, CustomersFieldKeys.Address);
        var customer = await customerManager.RegisterAsync(userId, input.Name, input.Email, address, cancellationToken).ConfigureAwait(false);
        await customerRepository.InsertAsync(customer, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.CustomerRegistered(customer.Id);

        return mapper.Map<CustomerDto>(customer);
    }

    /// <inheritdoc />
    public async Task<CustomerDto> GetMineAsync(CancellationToken cancellationToken = default)
    {
        logger.ReadingOwnCustomer();

        var query = currentCustomerReader.Query().ProjectToType<CustomerDto>(mapper.Config);
        var customer = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw CurrentCustomerReader.NotRegistered();
        logger.CustomerRead(customer.Id);

        return customer;
    }

    /// <inheritdoc />
    public async Task<CustomerDto> UpdateMineAsync(UpdateCustomerDto input, CancellationToken cancellationToken = default)
    {
        updateValidator.Validate(input);

        var customerId = await currentCustomerReader.GetIdAsync(cancellationToken).ConfigureAwait(false);
        logger.ChangingCustomer(customerId);

        var customer = await customerRepository.FindAsync(customerId, cancellationToken).ConfigureAwait(false) ?? throw CurrentCustomerReader.NotRegistered();
        var address = InputCheck.ToAddress(input.Address, CustomersFieldKeys.Address);
        await customerManager.ChangeDetailsAsync(customer, input.Name, input.Email, address, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.CustomerChanged(customerId);

        return mapper.Map<CustomerDto>(customer);
    }

    /// <inheritdoc />
    public async Task<CustomerAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        logger.ReadingCustomer(id);

        var query = customerRepository.GetQueryable().Where(customer => customer.Id == id).ProjectToType<CustomerAdminDto>(mapper.Config);
        var customer = await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, CustomersMessageKeys.CustomerNotFound, id);
        logger.CustomerRead(id);

        return customer;
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Customers.UniqueEmail"/>.</remarks>
    public async Task<PagedResultDto<CustomerAdminDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);
        logger.ListingCustomers();

        var page = await pagedQueryReader.ReadAsync<Customer, CustomerAdminDto>(
            customerRepository.GetQueryable().OrderBy(customer => customer.Email), input, cancellationToken).ConfigureAwait(false);
        logger.CustomersListed(page.Items.Count, page.TotalCount);

        return page;
    }
}
