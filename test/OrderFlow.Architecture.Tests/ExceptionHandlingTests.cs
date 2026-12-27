using System.Text.RegularExpressions;
using OrderFlow.Architecture.Tests.Infrastructure;

namespace OrderFlow.Architecture.Tests;

/// <summary>
/// Golden rule 20: a catch only where something is handled. The source is read, not the compiled code: the compiler writes
/// handlers of its own for every async method.
/// </summary>
public sealed partial class ExceptionHandlingTests
{
    /// <summary>Every catch of the solution. A new one needs a line here, with its reason.</summary>
    private static readonly string[] Allowed =
    [
        // An owner that cannot answer means no access (ADR-0011).
        "FileAccessGuard.cs: catch (Exception exception) when (!cancellationToken.IsCancellationRequested)",

        // The money of a late payment goes back. Any other conflict goes on (ADR-0001).
        "PaymentAppService.cs: catch (ErrorException exception) when (exception.Code == ErrorCode.Conflict)",

        // The job of the abandoned payments goes on with the next one (ADR-0001).
        "PaymentAppService.cs: catch (Exception exception) when (IsAboutThePayment(exception))",

        // The expiry job skips an order that it cannot release and goes on with the next one (ADR-0001).
        "StockAppService.cs: catch (Exception exception) when (errorClassifier.IsRefusal(exception))",

        // The end of the process: the error becomes a log entry and an exit code.
        "MigratorRunner.cs: catch (Exception exception)",

        // The adapter of the payment provider: its exceptions become ours.
        "SimulatedPaymentGateway.cs: catch (Exception exception) when (IsProviderFailure(exception) && !cancellationToken.IsCancellationRequested)",

        // A lock that is taken is the answer: the run is skipped (ADR-0008).
        "SkipOverlappingRunsFilter.cs: catch (DistributedLockTimeoutException)",

        // The error of the request reaches the client even when its text cannot be read or formatted (ADR-0021).
        "ErrorMessageReader.cs: catch (Exception exception)",
        "ErrorMessageReader.cs: catch (FormatException exception)",

        // The adapter of ClamAV: its exceptions become ours.
        "ClamAvFileScanner.cs: catch (Exception exception) when (IsConnectionError(exception) && !cancellationToken.IsCancellationRequested)",
    ];

    [Fact]
    public void OnlyTheKnownPlacesCatchAnException()
    {
        var found = SolutionProjects.SourceFiles()
            .SelectMany(file => Catch().Matches(File.ReadAllText(file)).Select(match => $"{Path.GetFileName(file)}: {match.Value.Trim()}"));

        Assert.Equal(Allowed.Order(StringComparer.Ordinal), found.Order(StringComparer.Ordinal));
    }

    // The start of a line, so a comment that speaks of a catch does not count.
    [GeneratedRegex(@"^[ \t}]*catch\b[^\r\n{]*", RegexOptions.Multiline)]
    private static partial Regex Catch();
}
