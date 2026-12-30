namespace OrderFlow.Application.Contracts.Catalog;

/// <summary>
/// The use cases of the exchange rates, for the job that keeps them up to date.
/// </summary>
public interface IExchangeRateAppService
{
    /// <summary>Asks the provider for the rates of today and stores them (ADR-0044). Running it again only makes them newer.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task UpdateAsync(CancellationToken cancellationToken = default);
}
