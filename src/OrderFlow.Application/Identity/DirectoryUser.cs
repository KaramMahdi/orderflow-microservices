namespace OrderFlow.Application.Identity;

/// <summary>A user as <see cref="IUserDirectory"/> returns it.</summary>
/// <param name="Id">The user id, the same as in the token.</param>
/// <param name="UserName">The user name.</param>
/// <param name="Email">The email address, null when the user has none.</param>
/// <param name="IsEnabled">False when the user cannot sign in.</param>
public sealed record DirectoryUser(Guid Id, string UserName, string? Email, bool IsEnabled);
