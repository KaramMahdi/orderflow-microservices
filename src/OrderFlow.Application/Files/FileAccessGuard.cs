using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Logging;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Shared.Files;

namespace OrderFlow.Application.Files;

/// <summary>The access rule of files (ADR-0011). Files does not know the records of the other modules: it asks their module.</summary>
/// <param name="checkers">One for each module that owns records with files.</param>
/// <param name="requestContext">The current user.</param>
/// <param name="logger">The logger.</param>
public sealed class FileAccessGuard(IEnumerable<IFileOwnerAccessChecker> checkers, IRequestContext requestContext, ILogger<FileAccessGuard> logger)
{
    /// <summary>
    /// Throws when the module is not known, or when it does not have the record. Only the staff uploads, and the staff sees
    /// every record, so a record they cannot see does not exist.
    /// </summary>
    /// <param name="moduleName">The module.</param>
    /// <param name="entityName">The entity.</param>
    /// <param name="entityId">The record id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task EnsureOwnerExistsAsync(string moduleName, string entityName, Guid entityId, CancellationToken cancellationToken = default)
    {
        if (FindChecker(moduleName) is not { } checker || !await checker.CanSeeAsync(entityName, entityId, cancellationToken).ConfigureAwait(false))
        {
            throw new ErrorException(ErrorCode.NotFound, FilesMessageKeys.OwnerNotFound, moduleName, entityName, entityId);
        }
    }

    /// <summary>
    /// Throws unless the user is an administrator or can see the record the file belongs to: 401 without a user, because
    /// signing in can help, and 403 with one.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task EnsureCanOpenAsync(FileRecord file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (requestContext.IsInRole(RoleNames.Admin) || await CanSeeOwnerAsync(file, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        requestContext.GetRequiredUserId();

        throw new ErrorException(ErrorCode.Forbidden, CommonMessageKeys.Forbidden);
    }

    private async Task<bool> CanSeeOwnerAsync(FileRecord file, CancellationToken cancellationToken)
    {
        if (FindChecker(file.ModuleName) is not { } checker)
        {
            return false;
        }

        // Handled on purpose (golden rule 20): an owner that cannot answer means no access, whatever went wrong (ADR-0011).
        try
        {
            return await checker.CanSeeAsync(file.EntityName, file.EntityId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.FileOwnerDidNotAnswer(exception, file.ModuleName, file.EntityName, file.EntityId);

            return false;
        }
    }

    private IFileOwnerAccessChecker? FindChecker(string moduleName) =>
        checkers.FirstOrDefault(checker => string.Equals(checker.ModuleName, moduleName, StringComparison.Ordinal));
}
