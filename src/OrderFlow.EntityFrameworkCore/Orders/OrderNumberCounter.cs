using Domain.Shared.Layer.DomainModel;

namespace OrderFlow.EntityFrameworkCore.Orders;

/// <summary>
/// The last order number given in one year (ADR-0024). It is not part of the domain model: the domain asks
/// <see cref="Domain.Orders.IOrderNumberGenerator"/> for a number. Only
/// <see cref="IOrderNumberCounterRepository.IncrementAsync"/> creates and changes a row.
/// </summary>
public sealed class OrderNumberCounter : AggregateRoot
{
    private OrderNumberCounter(Guid id, int year, int lastNumber)
        : base(id)
    {
        Year = year;
        LastNumber = lastNumber;
    }

    /// <summary>The year, server local time (ADR-0004). One row per year.</summary>
    public int Year { get; private set; }

    /// <summary>The last number given in the year.</summary>
    public int LastNumber { get; private set; }
}
