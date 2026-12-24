using Envanex.Application.Authentication;
using Envanex.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Envanex.Infrastructure.Identity;

/// <summary>
/// Seeds the identity store at host start: the roles, demo or not, and the demo account's lifecycle.
/// With <c>Demo:Enabled</c> true, the account at <c>Demo:Email</c> exists, carries
/// <see cref="DemoAccountMarker"/>, has lockout disabled and is in <see cref="EnvanexRoles.Viewer"/>;
/// with it false, no account carries the marker.
/// </summary>
/// <remarks>
/// <para>
/// The demo account is the account that carries the marker claim, never one that merely holds the
/// configured address. An unmarked account at <c>Demo:Email</c> is refused rather than adopted: an
/// enabled boot fails with <c>DemoAccount.NotMarked</c>, or with <c>DemoAccount.HasOtherRoles</c> when
/// that account holds a role other than <see cref="EnvanexRoles.Viewer"/>, and a disabled boot never
/// reads that address, so no code path here marks, changes or deletes an unmarked account. A marked
/// account at an earlier address is deleted once the address changes.
/// </para>
/// <para>
/// Disabling the demo deletes every marked account, and its claims, roles and refresh tokens with it,
/// so both sign-in doors and its refresh tokens refuse it at once, and its cookies and circuits end at
/// their next session check. An access token already issued stays valid until its expiry.
/// </para>
/// <para>
/// Every lifecycle write of one call runs in one transaction, opened on the lifecycle scope's
/// <see cref="EnvanexIdentityDbContext"/>, which is the context the scope's
/// <see cref="UserManager{TUser}"/> writes through. A failed step, whether Identity reports it or
/// throws, commits nothing, and the next call starts again in a new scope. The read phase and the
/// roles are outside the transaction: the roles are structural and idempotent, and a serving write to
/// a marked account's user row, such as a sign-in's <c>AccessFailedAsync</c> or
/// <c>ResetAccessFailedCountAsync</c>, that lands between the read and this call's first write to that
/// row makes this call's write report <c>ConcurrencyFailure</c>, which fails the call as a whole.
/// </para>
/// <para>
/// Lockout is disabled on the demo account. Its password is shared, so lockout protects nothing on it,
/// and anyone could lock everyone else out with five wrong passwords.
/// </para>
/// <para>
/// An existing demo account's password is deliberately left alone, pending the decision on the demo
/// password (OQ-1 of the PR 7a plan).
/// </para>
/// <para>
/// Not handled: two boots in the lifecycle at once. The loser fails, for example on
/// <c>UserNameIndex</c> or <c>EmailIndex</c>, on <c>DuplicateEmail</c>, or on an update or a delete
/// whose row the winner has changed or deleted; in each case its transaction rolls back, its boot
/// fails, and the next boot converges. Two enabled boots with different <c>Demo:Email</c> values can
/// also both commit, and two marked accounts then exist until the next boot. Production is a single
/// App Service instance, so the limit is recorded rather than handled; an overlapped restart or slot
/// swap can still run two processes on that one instance.
/// </para>
/// </remarks>
public static class DemoAccountSeeder
{
    private const string UserSecretsProject = "src/Envanex.Web";

    /// <summary>
    /// Ensures the roles, then brings the demo account to what <c>Demo:Enabled</c> asks for.
    /// </summary>
    /// <returns>
    /// Success when everything the configuration asks for is in place. A failure, with nothing
    /// written, roles included, when the account at <c>Demo:Email</c> or another marked account holds
    /// any role other than <see cref="EnvanexRoles.Viewer"/>, or when the account at
    /// <c>Demo:Email</c> does not carry the marker. A failure carrying the Identity error codes, with
    /// no lifecycle write committed, when Identity refused to delete, create, mark, unlock or add an
    /// account to the role.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// <c>Demo:Enabled</c> is true and <c>Demo:Password</c> is blank or fails the password policy.
    /// That is a misconfiguration rather than a seeding outcome, and a public demo must fail at
    /// boot rather than hand out an account whose password nobody chose. Checked before anything
    /// is written, and the message never carries the password itself.
    /// </exception>
    public static async Task<Result> SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Its own scope: the caller is a root provider at host start, and UserManager is scoped. The
        // manager's store writes through this scope's context, so the transaction opened on it below
        // holds every write the manager makes.
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<DemoAccountOptions>>().Value;
        var context = scope.ServiceProvider.GetRequiredService<EnvanexIdentityDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

        // The read phase. Every refusal below returns before anything is written, roles included,
        // so a refused boot changes nothing.
        EnvanexUser? configured = null;
        IList<string> configuredRoles = [];

        if (options.Enabled)
        {
            await ThrowIfPasswordIsMisconfiguredAsync(userManager, options);

            // UserManager's API takes no CancellationToken, so the token is honoured between calls.
            ct.ThrowIfCancellationRequested();

            configured = await userManager.FindByEmailAsync(options.Email);

            if (configured is not null)
            {
                configuredRoles = await userManager.GetRolesAsync(configured);

                if (!HoldsViewerOrNoRole(configuredRoles))
                {
                    return HasOtherRoles(options.Email, configuredRoles);
                }
            }
        }

        ct.ThrowIfCancellationRequested();

        var marked = await userManager.GetUsersForClaimAsync(DemoAccountMarker.CreateClaim());
        var configuredId = configured?.Id;

        if (configured is not null && !marked.Any(account => account.Id == configuredId))
        {
            return Result.Failure(new Error(
                "DemoAccount.NotMarked",
                $"An account '{options.Email}' already exists and does not carry the demo marker " +
                $"'{DemoAccountMarker.ClaimType}'. An unmarked account is never adopted as the demo " +
                "account. Nothing was changed."));
        }

        // Enabled, the marked accounts at earlier addresses; disabled, every marked account.
        var toDelete = marked.Where(account => account.Id != configuredId).ToList();

        foreach (var account in toDelete)
        {
            ct.ThrowIfCancellationRequested();

            var roles = await userManager.GetRolesAsync(account);

            if (!HoldsViewerOrNoRole(roles))
            {
                return HasOtherRoles(Describe(account), roles);
            }
        }

        // Unconditional: roles are structural, and a host with no roles could never grant anyone a
        // permission, demo or not. Committed on its own, before the lifecycle transaction.
        await IdentityRoleSeeder.EnsureRolesAsync(services, ct);

        var create = options.Enabled && configured is null;
        var disableLockout = create || configured is { LockoutEnabled: true };
        var addToViewer = create || (configured is not null && configuredRoles.Count == 0);

        if (toDelete.Count == 0 && !create && !disableLockout && !addToViewer)
        {
            return Result.Success();
        }

        ct.ThrowIfCancellationRequested();

        // One transaction for every lifecycle write of this call. A step that fails returns or throws
        // without committing, and the transaction's disposal rolls back everything before it.
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        // Deletions first: they free any user name or address an earlier account still holds.
        foreach (var account in toDelete)
        {
            ct.ThrowIfCancellationRequested();

            var deleted = await userManager.DeleteAsync(account);

            if (!deleted.Succeeded)
            {
                return Result.Failure(new Error(
                    "DemoAccount.DeleteFailed",
                    $"Failed to delete the demo account '{Describe(account)}'. Identity reported: {JoinCodes(deleted)}"));
            }
        }

        if (create)
        {
            ct.ThrowIfCancellationRequested();

            configured = new EnvanexUser { UserName = options.Email, Email = options.Email };

            var created = await userManager.CreateAsync(configured, options.Password);

            if (!created.Succeeded)
            {
                return Result.Failure(new Error(
                    "DemoAccount.CreateFailed",
                    $"Failed to create the demo account '{options.Email}'. Identity reported: {JoinCodes(created)}"));
            }

            ct.ThrowIfCancellationRequested();

            var markedNow = await userManager.AddClaimAsync(configured, DemoAccountMarker.CreateClaim());

            if (!markedNow.Succeeded)
            {
                return Result.Failure(new Error(
                    "DemoAccount.MarkFailed",
                    $"Failed to mark the demo account '{options.Email}'. Identity reported: {JoinCodes(markedNow)}"));
            }
        }

        if (disableLockout)
        {
            ct.ThrowIfCancellationRequested();

            // Lockout is on here either way: CreateAsync has just enabled it on a new account, because
            // Lockout.AllowedForNewUsers is true, and an existing account gets here only with it on.
            var unlocked = await userManager.SetLockoutEnabledAsync(configured!, false);

            if (!unlocked.Succeeded)
            {
                return Result.Failure(new Error(
                    "DemoAccount.LockoutUpdateFailed",
                    $"Failed to disable lockout for the demo account '{options.Email}'. Identity reported: {JoinCodes(unlocked)}"));
            }
        }

        if (addToViewer)
        {
            ct.ThrowIfCancellationRequested();

            var added = await userManager.AddToRoleAsync(configured!, EnvanexRoles.Viewer);

            if (!added.Succeeded)
            {
                return Result.Failure(new Error(
                    "DemoAccount.AddToRoleFailed",
                    $"Failed to add the demo account '{options.Email}' to the role '{EnvanexRoles.Viewer}'. " +
                    $"Identity reported: {JoinCodes(added)}"));
            }
        }

        await transaction.CommitAsync(ct);

        return Result.Success();
    }

    /// <summary>
    /// Runs the configured password through every validator the host's
    /// <see cref="UserManager{TUser}"/> carries, so the policy is the one <c>AddEnvanexIdentity</c>
    /// declares rather than a second copy of it.
    /// </summary>
    private static async Task ThrowIfPasswordIsMisconfiguredAsync(
        UserManager<EnvanexUser> userManager,
        DemoAccountOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Password))
        {
            throw new InvalidOperationException(
                "Demo:Password is not configured, and Demo:Enabled is true. " +
                $"Set it via user-secrets: dotnet user-secrets set \"Demo:Password\" \"<value>\" --project {UserSecretsProject}");
        }

        var candidate = new EnvanexUser { UserName = options.Email, Email = options.Email };
        var codes = new List<string>();

        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, candidate, options.Password);

            if (!result.Succeeded)
            {
                codes.AddRange(result.Errors.Select(error => error.Code));
            }
        }

        if (codes.Count > 0)
        {
            // Codes only, never descriptions or the value: nothing here may echo the password.
            throw new InvalidOperationException(
                "Demo:Password does not satisfy the password policy, and Demo:Enabled is true. " +
                $"Identity reported: {string.Join(", ", codes)}");
        }
    }

    /// <summary>"Viewer or no role": holds no role other than <see cref="EnvanexRoles.Viewer"/>.</summary>
    private static bool HoldsViewerOrNoRole(IEnumerable<string> roles)
        => roles.All(role => string.Equals(role, EnvanexRoles.Viewer, StringComparison.Ordinal));

    private static Result HasOtherRoles(string account, IEnumerable<string> roles)
        => Result.Failure(new Error(
            "DemoAccount.HasOtherRoles",
            $"The demo account '{account}' holds the roles " +
            $"{string.Join(", ", roles.Order(StringComparer.Ordinal))}, and may hold only " +
            $"'{EnvanexRoles.Viewer}'. Nothing was changed."));

    /// <summary>The account's address, or its id when it has none.</summary>
    private static string Describe(EnvanexUser account) => account.Email ?? account.Id.ToString();

    private static string JoinCodes(IdentityResult result)
        => string.Join(", ", result.Errors.Select(error => error.Code));
}
