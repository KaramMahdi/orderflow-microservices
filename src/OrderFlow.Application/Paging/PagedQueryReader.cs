using Domain.Shared.Layer.Dtos;
using Domain.Shared.Layer.Repositories;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrderFlow.Application.Paging;

/// <summary>
/// Runs a list query: counts the rows, then reads one page of them as DTOs (ADR-0006, ADR-0007). The page
/// size and the projection are applied here, so no list query can forget them.
/// </summary>
/// <param name="queryableExecuter">Executes the queries.</param>
/// <param name="mapper">Holds the projections.</param>
/// <param name="options">The page sizes.</param>
/// <param name="logger">The logger.</param>
public sealed partial class PagedQueryReader(
    IAsyncQueryableExecuter queryableExecuter,
    IMapper mapper,
    IOptions<PagingOptions> options,
    ILogger<PagedQueryReader> logger)
{
    /// <summary>Returns one page. SQL Server reads only the rows of the page and the columns of the DTO.</summary>
    /// <typeparam name="TEntity">The queried type.</typeparam>
    /// <typeparam name="TDto">The row of the result.</typeparam>
    /// <param name="query">The filtered query, sorted by a unique order, so no row is repeated or skipped between pages.</param>
    /// <param name="page">The requested page, already validated.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task<PagedResultDto<TDto>> ReadAsync<TEntity, TDto>(
        IOrderedQueryable<TEntity> query,
        PagedRequestDto page,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(page);

        var pageSize = Math.Min(page.PageSize ?? options.Value.DefaultPageSize, options.Value.MaxPageSize);

        // A long, because a very high page number does not fit in an int. Below the count it always fits.
        var skip = ((long)page.PageNumber - PagedRequestDto.FirstPageNumber) * pageSize;
        var totalCount = await queryableExecuter.CountAsync(query, cancellationToken).ConfigureAwait(false);

        List<TDto> items = skip >= totalCount
            ? []
            : await queryableExecuter.ToListAsync(query.Skip((int)skip).Take(pageSize).ProjectToType<TDto>(mapper.Config), cancellationToken).ConfigureAwait(false);

        LogPageRead(logger, typeof(TDto).Name, page.PageNumber, pageSize, items.Count, totalCount);

        return new PagedResultDto<TDto>(items, totalCount);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Read {ItemType}: page {PageNumber} of size {PageSize} has {ItemCount} of {TotalCount} rows")]
    private static partial void LogPageRead(ILogger logger, string itemType, int pageNumber, int pageSize, int itemCount, int totalCount);
}
