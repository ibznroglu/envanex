using Envanex.Application.Authentication.Models;

namespace Envanex.Application.Abstractions.Authentication;

/// <summary>
/// Reads what a session check compares a principal against: the user's current security stamp and
/// role names. Read-only, and nothing it returns is tracked.
/// </summary>
public interface ISessionStateReader
{
    /// <summary>
    /// The user's current security stamp and role names, or <see langword="null"/> when no user has
    /// this id.
    /// </summary>
    Task<SessionUserState?> ReadAsync(Guid userId, CancellationToken ct);
}
