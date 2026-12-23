using System.Security.Claims;

namespace Envanex.Infrastructure.Identity;

/// <summary>
/// The user claim that makes an account the demo account. <see cref="DemoAccountSeeder"/> adds it
/// to the account it creates and deletes only accounts that carry it, so an account it did not
/// create is never adopted, changed or deleted, whatever address it holds.
/// </summary>
/// <remarks>
/// A user claim rather than a role: it is not a permission, it is copied into a cookie principal by
/// the claims factory like any other user claim, and it survives a change of <c>Demo:Email</c>,
/// which is how the next boot finds the previous demo account to delete it.
/// </remarks>
public static class DemoAccountMarker
{
    public const string ClaimType = "envanex:demo_account";

    public const string ClaimValue = "true";

    /// <summary>A new instance of the marker claim, for writing it and for looking accounts up by it.</summary>
    public static Claim CreateClaim() => new(ClaimType, ClaimValue);
}
