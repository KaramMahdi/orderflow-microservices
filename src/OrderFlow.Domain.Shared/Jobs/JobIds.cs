namespace OrderFlow.Domain.Shared.Jobs;

/// <summary>
/// The ids of the recurring jobs. Hangfire keeps a schedule under its id until somebody removes it: after a rename the
/// old schedule stays in the database and still runs.
/// </summary>
public static class JobIds
{
    /// <summary>Releases the stock of the orders that were not paid in time (ADR-0001).</summary>
    public const string ReleaseExpiredReservations = "release-expired-reservations";

    /// <summary>Finishes the payments whose provider did not answer (ADR-0001).</summary>
    public const string FinishAbandonedPayments = "finish-abandoned-payments";

    /// <summary>Stores the exchange rates of today (ADR-0044).</summary>
    public const string UpdateExchangeRates = "update-exchange-rates";

    /// <summary>Marks the uploads that never finished as Failed (ADR-0012).</summary>
    public const string MarkStalePendingFiles = "mark-stale-pending-files";
}
