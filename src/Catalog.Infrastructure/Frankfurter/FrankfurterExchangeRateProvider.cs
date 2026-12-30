using System.Net.Http.Json;
using OrderFlow.Application.Catalog;

namespace Catalog.Infrastructure.Frankfurter;

/// <summary>
/// The anti-corruption layer to version 2 of the API of Frankfurter, which publishes the reference rates of central banks. A failed
/// call throws: the job runs again.
/// </summary>
/// <param name="httpClient">The client of the API.</param>
internal sealed class FrankfurterExchangeRateProvider(HttpClient httpClient) : IExchangeRateProvider
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, decimal>> GetRatesAsync(
        string baseCurrency,
        IReadOnlyCollection<string> currencies,
        CancellationToken cancellationToken = default)
    {
        var path = $"v2/rates?base={Uri.EscapeDataString(baseCurrency)}&quotes={Uri.EscapeDataString(string.Join(',', currencies))}";
        var rates = await httpClient.GetFromJsonAsync<List<FrankfurterRate>>(path, cancellationToken).ConfigureAwait(false);

        return (rates ?? []).ToDictionary(rate => rate.Quote, rate => rate.Rate, StringComparer.Ordinal);
    }
}
