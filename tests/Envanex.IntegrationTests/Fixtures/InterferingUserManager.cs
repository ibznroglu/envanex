using Envanex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>The credential check's two writes, before which an <see cref="InterferencePlan"/> acts.</summary>
internal enum InterferencePoint
{
    BeforeAccessFailed,
    BeforeResetAccessFailedCount,
}

/// <summary>What another process, in effect, does to the user just before the write.</summary>
internal enum Interference
{
    DeleteUser,
    CommitAccessFailedFromAnotherScope,
}

/// <summary>
/// Which user, which write and which interference. A singleton in the host, so the test reads
/// <see cref="StoreOutcome"/> after the request and can disarm it between requests.
/// </summary>
internal sealed class InterferencePlan
{
    private volatile string? _storeOutcome;

    public InterferencePlan(string email, InterferencePoint point, Interference interference)
    {
        ArgumentNullException.ThrowIfNull(email);

        Email = email;
        Point = point;
        Interference = interference;
    }

    public string Email { get; }

    public InterferencePoint Point { get; }

    public Interference Interference { get; }

    /// <summary>True until a test disarms it; a disarmed plan interferes with nothing.</summary>
    public bool Armed { get; set; } = true;

    /// <summary>
    /// What the write returned after the latest interference: <c>Succeeded</c>, the
    /// <see cref="IdentityError"/> codes, or the type of the exception it threw.
    /// <see langword="null"/> until an interference has happened.
    /// </summary>
    public string? StoreOutcome => _storeOutcome;

    internal void Record(string outcome) => _storeOutcome = outcome;
}

/// <summary>
/// A <see cref="UserManager{TUser}"/> whose credential-check writes another process, in effect,
/// races as its <see cref="InterferencePlan"/> says.
/// </summary>
/// <remarks>
/// Test-only, like <see cref="CountingUserManager"/>: no seam was added to <c>src/</c> for it. While
/// the plan is armed, for the plan's user and point only, it performs the interference through a
/// <see cref="UserManager{TUser}"/> from a scope of its own, so the interference commits on its own
/// connection; then it calls the real write and records what it returned or threw before passing it
/// on. Otherwise it only delegates.
/// </remarks>
internal sealed class InterferingUserManager : UserManager<EnvanexUser>
{
    /// <summary>Set while an interference runs, so a write it makes is never interfered with itself.</summary>
    private static readonly AsyncLocal<bool> Interfering = new();

    private readonly InterferencePlan _plan;
    private readonly IServiceScopeFactory _scopeFactory;

    public InterferingUserManager(
        IUserStore<EnvanexUser> store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<EnvanexUser> passwordHasher,
        IEnumerable<IUserValidator<EnvanexUser>> userValidators,
        IEnumerable<IPasswordValidator<EnvanexUser>> passwordValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILogger<UserManager<EnvanexUser>> logger,
        InterferencePlan plan,
        IServiceScopeFactory scopeFactory)
        : base(
            store,
            optionsAccessor,
            passwordHasher,
            userValidators,
            passwordValidators,
            keyNormalizer,
            errors,
            services,
            logger)
    {
        _plan = plan;
        _scopeFactory = scopeFactory;
    }

    public override Task<IdentityResult> AccessFailedAsync(EnvanexUser user)
        => RunAsync(InterferencePoint.BeforeAccessFailed, user, () => base.AccessFailedAsync(user));

    public override Task<IdentityResult> ResetAccessFailedCountAsync(EnvanexUser user)
        => RunAsync(InterferencePoint.BeforeResetAccessFailedCount, user, () => base.ResetAccessFailedCountAsync(user));

    private async Task<IdentityResult> RunAsync(InterferencePoint point, EnvanexUser user, Func<Task<IdentityResult>> call)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!_plan.Armed
            || _plan.Point != point
            || Interfering.Value
            || !string.Equals(user.Email, _plan.Email, StringComparison.OrdinalIgnoreCase))
        {
            return await call();
        }

        await InterfereAsync(user.Id);

        IdentityResult result;

        try
        {
            result = await call();
        }
        catch (Exception exception)
        {
            _plan.Record(exception.GetType().FullName ?? exception.GetType().Name);
            throw;
        }

        _plan.Record(result.Succeeded
            ? "Succeeded"
            : string.Join(", ", result.Errors.Select(error => error.Code)));

        return result;
    }

    private async Task InterfereAsync(Guid userId)
    {
        Interfering.Value = true;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

            var user = await userManager.FindByIdAsync(userId.ToString())
                ?? throw new InvalidOperationException($"The interference found no user {userId}.");

            var result = _plan.Interference switch
            {
                Interference.DeleteUser => await userManager.DeleteAsync(user),
                Interference.CommitAccessFailedFromAnotherScope => await userManager.AccessFailedAsync(user),
                _ => throw new InvalidOperationException($"Unknown interference {_plan.Interference}."),
            };

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"The interference {_plan.Interference} failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
            }
        }
        finally
        {
            Interfering.Value = false;
        }
    }
}
