namespace Envanex.Application.Authentication.Models;

/// <summary>
/// A user's session-relevant state as the store holds it now: the security stamp and the role
/// names, empty when the user holds none.
/// </summary>
public sealed record SessionUserState(string? SecurityStamp, IReadOnlyList<string> Roles);
