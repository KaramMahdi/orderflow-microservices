using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Customers.Dtos;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Shared.Customers;

namespace OrderFlow.Application.Customers;

/// <summary>The use cases of customers.</summary>
public sealed partial class CustomerAppService(
    CustomerManager customerManager,
    ICustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    IRequestContext requestContext,
    CurrentCustomerReader currentCustomerReader,
    IAsyncQueryableExecuter queryableExecuter,
    PagedQueryReader pagedQueryReader,
    IMapper mapper,
    IInputValidator<RegisterCustomerDto> registerValidator,
    IInputValidator<PagedRequestDto> pageValidator,
    ILogger<CustomerAppService> logger) : ICustomerAppService
{
    /// <inheritdoc />
    public async Task<CustomerDto> RegisterAsync(RegisterCustomerDto input, CancellationToken cancellationToken = default)
    {
        var userId = requestContext.GetRequiredUserId();
        registerValidator.Validate(input);

        var address = InputCheck.ToAddress(input.Address, nameof(input.Address));
        var customer = await customerManager.RegisterAsync(userId, input.Name, input.Email, address, cancellationToken).ConfigureAwait(false);
        await customerRepository.InsertAsync(customer, cancellationToken).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        LogRegistered(logger, customer.Id, userId);

        return mapper.Map<CustomerDto>(customer);
    }

    /// <inheritdoc />
    public async Task<CustomerDto> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var query = currentCustomerReader.Query().ProjectToType<CustomerDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false) ?? throw CurrentCustomerReader.NotRegistered();
    }

    /// <inheritdoc />
    public async Task<CustomerAdminDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = customerRepository.GetQueryable().Where(customer => customer.Id == id).ProjectToType<CustomerAdminDto>(mapper.Config);

        return await queryableExecuter.FirstOrDefaultAsync(query, cancellationToken).ConfigureAwait(false)
            ?? throw new ErrorException(ErrorCode.NotFound, CustomersMessageKeys.CustomerNotFound, id);
    }

    /// <inheritdoc />
    /// <remarks>Index: <see cref="Domain.Shared.Persistence.IndexNames.Customers.UniqueEmail"/>.</remarks>
    public Task<PagedResultDto<CustomerAdminDto>> GetListAsync(PagedRequestDto input, CancellationToken cancellationToken = default)
    {
        pageValidator.Validate(input);

        return pagedQueryReader.ReadAsync<Customer, CustomerAdminDto>(
            customerRepository.GetQueryable().OrderBy(customer => customer.Email), input, cancellationToken);
    }

    // Ids only: a name, an email or an address never reaches the logs.
    [LoggerMessage(Level = LogLevel.Information, Message = "Customer {CustomerId} registered for user {UserId}")]
    private static partial void LogRegistered(ILogger logger, Guid customerId, Guid userId);
}
