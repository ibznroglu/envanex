using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace Envanex.Web.Authentication;

/// <summary>
/// What a session check needs from a principal: whose session it is, the security stamp and the
/// roles it was issued with, and its times.
/// </summary>
internal readonly record struct SessionPrincipal(
    Guid UserId, string SecurityStamp, IReadOnlyList<string> Roles, SessionTimes Times)
{
    /// <summary>
    /// False when the principal is not authenticated, has no <c>UserIdClaimType</c> claim holding a
    /// <see cref="Guid"/>, no <c>SecurityStampClaimType</c> claim, or
    /// <see cref="SessionTimes.TryRead"/> is false. Roles are the values of the
    /// <c>RoleClaimType</c> claims.
    /// </summary>
    /// <param name="principal">The principal to read.</param>
    /// <param name="claimTypes">
    /// <c>IdentityOptions.ClaimsIdentity</c>: the claim types the claims factory wrote.
    /// </param>
    /// <param name="session">The session, when the result is true.</param>
    public static bool TryRead(ClaimsPrincipal principal, ClaimsIdentityOptions claimTypes, out SessionPrincipal session)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(claimTypes);

        session = default;

        if (principal.Identity?.IsAuthenticated != true
            || !Guid.TryParse(principal.FindFirstValue(claimTypes.UserIdClaimType), out var userId)
            || principal.FindFirstValue(claimTypes.SecurityStampClaimType) is not { } securityStamp
            || !SessionTimes.TryRead(principal, out var times))
        {
            return false;
        }

        var roles = principal.FindAll(claimTypes.RoleClaimType).Select(claim => claim.Value).ToList();

        session = new SessionPrincipal(userId, securityStamp, roles, times);
        return true;
    }
}
