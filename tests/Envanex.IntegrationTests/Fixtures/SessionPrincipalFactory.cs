using System.Security.Claims;
using Envanex.Infrastructure.Identity;
using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// Builds a session principal the way a cookie sign-in does, with times the test chooses.
/// </summary>
internal static class SessionPrincipalFactory
{
    /// <summary>
    /// The claims factory <see cref="CookieSignInService"/> uses, then <see cref="SessionTimes.ApplyTo"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">No user has <paramref name="email"/>.</exception>
    public static async Task<ClaimsPrincipal> CreateAsync(
        IServiceProvider services,
        string email,
        DateTimeOffset startedAt,
        DateTimeOffset validatedAt)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(email);

        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var claimsPrincipalFactory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<EnvanexUser>>();

        var user = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"No user with the email '{email}' exists.");

        var principal = await claimsPrincipalFactory.CreateAsync(user);

        return new SessionTimes(startedAt, validatedAt).ApplyTo(principal);
    }
}
