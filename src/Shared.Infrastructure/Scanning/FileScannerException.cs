namespace Shared.Infrastructure.Scanning;

/// <summary>The scanner did not answer, or its answer is neither clean nor infected.</summary>
/// <param name="message">What happened, for the log.</param>
/// <param name="innerException">The error of the connection, when there is one.</param>
internal sealed class FileScannerException(string message, Exception? innerException = null) : Exception(message, innerException);
