namespace Envanex.Web.Authentication;

/// <summary>
/// The bound shape of the <c>Auth:Session</c> section: how often a session is checked against the
/// store, how long a check may take, and how long a session may live.
/// </summary>
/// <remarks>
/// The initializers equal the values appsettings.json ships, which are the human's decision of
/// 2026-11-13 (H17 in the PR 7a plan): the starting configuration of the demo, not a pilot's. Any
/// later loosening of them is a separate human decision based on measurement.
/// </remarks>
public sealed class EnvanexSessionOptions
{
    public const string SectionName = "Auth:Session";

    /// <summary>
    /// How long after its last validation a session is checked against the store again.
    /// </summary>
    public TimeSpan RevalidationInterval { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// How long a check may wait for the store before the session ends.
    /// </summary>
    public TimeSpan ValidationDeadline { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How long an unused auth cookie lives after its last renewal.
    /// </summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromHours(8);

    /// <summary>
    /// How long after sign-in a session ends, whatever its checks say.
    /// </summary>
    public TimeSpan AbsoluteLifetime { get; set; } = TimeSpan.FromHours(12);
}
