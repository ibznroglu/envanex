namespace Envanex.Web.Authentication;

/// <summary>
/// The claims a session principal carries its times in. Each holds a whole-second Unix time.
/// </summary>
public static class EnvanexSessionClaimTypes
{
    /// <summary>The sign-in instant, floored to the second. The absolute lifetime counts from it.</summary>
    public const string StartedAt = "envanex:session:started_at";

    /// <summary>The start of the session's last successful check, floored to the second.</summary>
    public const string ValidatedAt = "envanex:session:validated_at";
}
