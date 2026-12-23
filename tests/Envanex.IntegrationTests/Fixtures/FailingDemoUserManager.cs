using System.Security.Claims;
using Envanex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>The demo seeder's lifecycle writes, one per <see cref="FailingDemoUserManager"/> override.</summary>
internal enum DemoSeederStep
{
    Create,
    Mark,
    LockoutOff,
    AddToRole,
    Delete,
}

/// <summary>How a <see cref="DemoSeederFailure"/> fails its step.</summary>
internal enum DemoSeederFailureKind
{
    /// <summary>The real write happens, then the step returns a failed <see cref="IdentityResult"/>.</summary>
    IdentityResultFailure,

    /// <summary>The real write happens, then the step throws <see cref="InvalidOperationException"/>.</summary>
    Exception,

    /// <summary>
    /// Before the step, a wrong-password <c>AccessFailedAsync</c> on the same user commits through a
    /// <see cref="UserManager{TUser}"/> from a scope of its own (a serving process, in effect); then
    /// the step runs on the entity the boot read, and its result is returned as the store gave it.
    /// </summary>
    ServingWriteBefore,
}

/// <summary>
/// Which call of which step fails, and how. A singleton in the provider, so it outlives the
/// seeder's scope and a test can disarm it and call again on the same provider.
/// </summary>
internal sealed class DemoSeederFailure
{
    private int _calls;

    public DemoSeederFailure(DemoSeederStep step, DemoSeederFailureKind kind, int callNumber = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(callNumber, 1);

        Step = step;
        Kind = kind;
        CallNumber = callNumber;
    }

    public DemoSeederStep Step { get; }

    public DemoSeederFailureKind Kind { get; }

    /// <summary>The 1-based call of <see cref="Step"/> that fails.</summary>
    public int CallNumber { get; }

    /// <summary>True until a test disarms it to retry on the same provider.</summary>
    public bool Armed { get; set; } = true;

    /// <summary>
    /// Counts a call of <paramref name="step"/>, and answers whether it is the one to fail.
    /// </summary>
    internal bool IsDue(DemoSeederStep step)
    {
        if (step != Step)
        {
            return false;
        }

        var call = Interlocked.Increment(ref _calls);

        return Armed && call == CallNumber;
    }
}

/// <summary>
/// A <see cref="UserManager{TUser}"/> that fails one of the demo seeder's lifecycle writes as its
/// <see cref="DemoSeederFailure"/> says.
/// </summary>
/// <remarks>
/// Test-only, like <see cref="CountingUserManager"/>: no seam was added to <c>src/</c> for it. For
/// <see cref="DemoSeederFailureKind.IdentityResultFailure"/> and
/// <see cref="DemoSeederFailureKind.Exception"/>, each override delegates first, so the real write has
/// happened when the failure is injected, and only the transaction can undo it. A call that is not due
/// only delegates.
/// </remarks>
internal sealed class FailingDemoUserManager : UserManager<EnvanexUser>
{
    /// <summary>The code of the injected <see cref="IdentityResult"/> failure.</summary>
    public const string InjectedFailureCode = "InjectedFailure";

    /// <summary>The start of the injected exception's message.</summary>
    public const string InjectedExceptionMessage = "Injected failure at the demo seeder's step";

    private readonly DemoSeederFailure _failure;
    private readonly IServiceScopeFactory _scopeFactory;

    public FailingDemoUserManager(
        IUserStore<EnvanexUser> store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<EnvanexUser> passwordHasher,
        IEnumerable<IUserValidator<EnvanexUser>> userValidators,
        IEnumerable<IPasswordValidator<EnvanexUser>> passwordValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILogger<UserManager<EnvanexUser>> logger,
        DemoSeederFailure failure,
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
        _failure = failure;
        _scopeFactory = scopeFactory;
    }

    public override Task<IdentityResult> CreateAsync(EnvanexUser user, string password)
        => RunAsync(DemoSeederStep.Create, user, () => base.CreateAsync(user, password));

    public override Task<IdentityResult> AddClaimAsync(EnvanexUser user, Claim claim)
        => RunAsync(DemoSeederStep.Mark, user, () => base.AddClaimAsync(user, claim));

    public override Task<IdentityResult> SetLockoutEnabledAsync(EnvanexUser user, bool enabled)
        => RunAsync(DemoSeederStep.LockoutOff, user, () => base.SetLockoutEnabledAsync(user, enabled));

    public override Task<IdentityResult> AddToRoleAsync(EnvanexUser user, string role)
        => RunAsync(DemoSeederStep.AddToRole, user, () => base.AddToRoleAsync(user, role));

    public override Task<IdentityResult> DeleteAsync(EnvanexUser user)
        => RunAsync(DemoSeederStep.Delete, user, () => base.DeleteAsync(user));

    private async Task<IdentityResult> RunAsync(DemoSeederStep step, EnvanexUser user, Func<Task<IdentityResult>> call)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!_failure.IsDue(step))
        {
            return await call();
        }

        if (_failure.Kind == DemoSeederFailureKind.ServingWriteBefore)
        {
            await CommitServingWriteAsync(user.Id);

            return await call();
        }

        var result = await call();

        if (!result.Succeeded)
        {
            // The real write did not happen, so there is nothing for the injected failure to follow;
            // the real failure is the more useful answer.
            return result;
        }

        return _failure.Kind switch
        {
            DemoSeederFailureKind.IdentityResultFailure => IdentityResult.Failed(new IdentityError
            {
                Code = InjectedFailureCode,
                Description = $"Injected failure at {step}.",
            }),
            DemoSeederFailureKind.Exception => throw new InvalidOperationException($"{InjectedExceptionMessage} {step}."),
            _ => throw new InvalidOperationException($"Unknown failure kind {_failure.Kind}."),
        };
    }

    /// <summary>
    /// What a wrong-password sign-in writes, committed from a scope of its own while the boot waits
    /// here. It moves the row's <c>ConcurrencyStamp</c> under the entity the boot read.
    /// </summary>
    private async Task CommitServingWriteAsync(Guid userId)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"The serving write found no user {userId}.");

        var result = await userManager.AccessFailedAsync(user);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The serving write failed: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        }
    }
}
