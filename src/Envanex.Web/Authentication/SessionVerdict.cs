namespace Envanex.Web.Authentication;

/// <summary>
/// The outcome of one session check. Every value but <see cref="Valid"/> ends the session.
/// </summary>
internal enum SessionVerdict
{
    /// <summary>The user exists, its stamp and role set are unchanged, and the session is inside its lifetime.</summary>
    Valid,

    /// <summary>The principal carries no readable session, or a session time later than the check.</summary>
    PrincipalUnreadable,

    /// <summary>The session reached its cap, <c>StartedAt + AbsoluteLifetime</c>.</summary>
    LifetimeExceeded,

    /// <summary>No user has the principal's id any more.</summary>
    UserMissing,

    /// <summary>The user's security stamp is not the one the principal was issued with.</summary>
    StampChanged,

    /// <summary>The user's role set differs, in either direction, from the principal's.</summary>
    RolesChanged,

    /// <summary>No verdict from the store before the check's deadline.</summary>
    DeadlineExceeded,

    /// <summary>The store read failed.</summary>
    StoreFailed,
}

/// <summary>
/// A check's verdict with its two instants. <see cref="ValidatedAt"/> is the check's start floored
/// to the second; <see cref="ApplyBefore"/> is the instant a <see cref="SessionVerdict.Valid"/> must
/// be applied before.
/// </summary>
/// <remarks>
/// The check reads no clock after the store answers: whoever applies the verdict reads the time and
/// compares it with <see cref="ApplyBefore"/>.
/// </remarks>
internal readonly record struct SessionCheck(SessionVerdict Verdict, DateTimeOffset ValidatedAt, DateTimeOffset ApplyBefore);
