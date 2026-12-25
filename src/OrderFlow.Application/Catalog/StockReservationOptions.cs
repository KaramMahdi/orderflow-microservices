using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Application.Catalog;

/// <summary>The settings of the stock reservations (ADR-0001). A missing or wrong value stops the start of the host.</summary>
public sealed class StockReservationOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "StockReservation";

    /// <summary>
    /// How long the stock of an unpaid order is held. The job releases it in its first run after that, so a reservation
    /// lives longer by up to one interval of the job.
    /// </summary>
    [Range(typeof(TimeSpan), "00:01:00", "1.00:00:00")]
    public TimeSpan Lifetime { get; init; }
}
