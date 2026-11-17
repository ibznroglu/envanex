using System.Globalization;
using System.Security.Claims;

namespace Envanex.Web.Authentication;

/// <summary>
/// A session's two instants and the schedule derived from them: <see cref="StartedAt"/>, the
/// sign-in instant the absolute lifetime counts from, and <see cref="ValidatedAt"/>, the start of
/// the session's last successful check.
/// </summary>
/// <remarks>
/// Both travel in the principal as whole-second Unix times (<see cref="EnvanexSessionClaimTypes"/>),
/// so every instant derived from them is a whole second too.
/// </remarks>
internal readonly record struct SessionTimes(DateTimeOffset StartedAt, DateTimeOffset ValidatedAt)
{
    private static readonly long MinimumUnixSeconds = DateTimeOffset.MinValue.ToUnixTimeSeconds();

    private static readonly long MaximumUnixSeconds = DateTimeOffset.MaxValue.ToUnixTimeSeconds();

    /// <summary>
    /// True only for exactly one claim of each type, each a whole-second Unix time
    /// (<see cref="ClaimValueTypes.Integer64"/>, invariant culture), with <see cref="ValidatedAt"/>
    /// not before <see cref="StartedAt"/>. A claim whose value type is not
    /// <see cref="ClaimValueTypes.Integer64"/> does not count as a session time, whatever its value.
    /// </summary>
    public static bool TryRead(ClaimsPrincipal principal, out SessionTimes times)
    {
        ArgumentNullException.ThrowIfNull(principal);

        times = default;

        if (!TryReadSingle(principal, EnvanexSessionClaimTypes.StartedAt, out var startedAt)
            || !TryReadSingle(principal, EnvanexSessionClaimTypes.ValidatedAt, out var validatedAt)
            || validatedAt < startedAt)
        {
            return false;
        }

        times = new SessionTimes(startedAt, validatedAt);
        return true;
    }

    /// <summary>
    /// A copy whose primary identity carries exactly one claim of each type with these values,
    /// floored to the second, and keeps its authentication type and its name and role claim types.
    /// </summary>
    /// <remarks>
    /// The identities are cloned, so the principal passed in is left as it was. Session-time claims
    /// on any identity of the copy are removed first, so a renewal replaces rather than adds.
    /// </remarks>
    public ClaimsPrincipal ApplyTo(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var copy = new ClaimsPrincipal(principal.Identities.Select(identity => identity.Clone()));

        if (copy.Identity is not ClaimsIdentity primary)
        {
            throw new ArgumentException("The principal has no identity to carry the session times.", nameof(principal));
        }

        foreach (var identity in copy.Identities)
        {
            RemoveAll(identity, EnvanexSessionClaimTypes.StartedAt);
            RemoveAll(identity, EnvanexSessionClaimTypes.ValidatedAt);
        }

        primary.AddClaim(CreateClaim(EnvanexSessionClaimTypes.StartedAt, StartedAt));
        primary.AddClaim(CreateClaim(EnvanexSessionClaimTypes.ValidatedAt, ValidatedAt));

        return copy;
    }

    /// <summary>
    /// <see cref="StartedAt"/> + <c>AbsoluteLifetime</c>: the cap. No session outlives it.
    /// </summary>
    public DateTimeOffset EndsAt(EnvanexSessionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return StartedAt + options.AbsoluteLifetime;
    }

    /// <summary>
    /// <paramref name="anchor"/> + <c>RevalidationInterval</c>: when a session validated at the
    /// anchor is due for its next check.
    /// </summary>
    public static DateTimeOffset DueAt(DateTimeOffset anchor, EnvanexSessionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return anchor + options.RevalidationInterval;
    }

    /// <summary>
    /// <paramref name="anchor"/> + <c>RevalidationInterval</c> + <c>ValidationDeadline</c>: the latest
    /// verdict moment. A Valid for a check due at the anchor's due time is applied only before it.
    /// </summary>
    public static DateTimeOffset LatestVerdictAt(DateTimeOffset anchor, EnvanexSessionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return anchor + options.RevalidationInterval + options.ValidationDeadline;
    }

    /// <summary>
    /// The instant with its sub-second part dropped. The offset is kept.
    /// </summary>
    public static DateTimeOffset FloorToSecond(DateTimeOffset instant)
        => instant.AddTicks(-(instant.Ticks % TimeSpan.TicksPerSecond));

    private static bool TryReadSingle(ClaimsPrincipal principal, string claimType, out DateTimeOffset instant)
    {
        instant = default;

        Claim? single = null;

        foreach (var claim in principal.FindAll(claimType))
        {
            if (single is not null)
            {
                return false;
            }

            single = claim;
        }

        if (single is null
            || !string.Equals(single.ValueType, ClaimValueTypes.Integer64, StringComparison.Ordinal)
            || !long.TryParse(single.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seconds)
            || seconds < MinimumUnixSeconds
            || seconds > MaximumUnixSeconds)
        {
            return false;
        }

        instant = DateTimeOffset.FromUnixTimeSeconds(seconds);
        return true;
    }

    private static Claim CreateClaim(string claimType, DateTimeOffset instant)
        => new(
            claimType,
            instant.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ClaimValueTypes.Integer64);

    private static void RemoveAll(ClaimsIdentity identity, string claimType)
    {
        foreach (var claim in identity.FindAll(claimType).ToList())
        {
            identity.TryRemoveClaim(claim);
        }
    }
}
