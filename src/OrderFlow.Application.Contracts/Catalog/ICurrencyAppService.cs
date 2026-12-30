using OrderFlow.Application.Contracts.Catalog.Dtos;

namespace OrderFlow.Application.Contracts.Catalog;

/// <summary>
/// The use cases of the currencies.
/// </summary>
public interface ICurrencyAppService
{
    /// <summary>Returns the currencies that a user can choose.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task<CurrenciesDto> GetAsync(CancellationToken cancellationToken = default);
}
