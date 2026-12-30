using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Catalog.Dtos;
using OrderFlow.Application.Logging;

namespace OrderFlow.Application.Catalog;

/// <summary>The use cases of the currencies. They come from the settings, not from the database.</summary>
public sealed class CurrencyAppService(
    IOptions<CurrencyOptions> options,
    IMapper mapper,
    ILogger<CurrencyAppService> logger) : ICurrencyAppService
{
    /// <inheritdoc />
    public Task<CurrenciesDto> GetAsync(CancellationToken cancellationToken = default)
    {
        logger.CurrenciesListed(options.Value.Supported.Count);

        return Task.FromResult(mapper.Map<CurrenciesDto>(options.Value));
    }
}
