using System.Security.Claims;
using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// The shared session verdict on the shared session host: what it decides, what it reads, when it
/// stops waiting, which token the store receives, and what it logs.
/// </summary>
/// <remarks>
/// Every instant comes from the host's clock and every span from the host's options. The clock only
/// moves forward, by whole seconds unless a case says otherwise; a case that leaves it at a
/// fractional second advances it to the next whole second in <c>finally</c>.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class SessionVerdictServiceTests : IAsyncLifetime
{
    private const string Password = "Envanex-Session-Parola-1";
    private const string WrongPassword = "Envanex-Yanlis-Parola-9";
    private const string EmailPrefix = "session-verdict-";
    private const string EmailDomain = "@envanex.test";

    private const int DeadlineExceededEventId = 3001;
    private const int StoreFailedEventId = 3002;
    private const int VerdictEventId = 3003;

    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public SessionVerdictServiceTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private SessionVerdictService Service => _host.Factory.Services.GetRequiredService<SessionVerdictService>();

    private EnvanexSessionOptions SessionOptions => _host.Options;

    private ClaimsIdentityOptions IdentityClaimTypes =>
        _host.Factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value.ClaimsIdentity;

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void Host_ShouldResolveTheSessionVerdictServiceAsASingleton()
    {
        var services = _host.Factory.Services;
        var fromRoot = services.GetRequiredService<SessionVerdictService>();

        using var first = services.CreateScope();
        using var second = services.CreateScope();

        services.GetRequiredService<SessionVerdictService>().ShouldBeSameAs(fromRoot);
        first.ServiceProvider.GetRequiredService<SessionVerdictService>().ShouldBeSameAs(fromRoot);
        second.ServiceProvider.GetRequiredService<SessionVerdictService>().ShouldBeSameAs(fromRoot);
    }

    [Theory]
    [InlineData("UserIdMissing")]
    [InlineData("UserIdNotAGuid")]
    [InlineData("StampMissing")]
    public async Task CheckLocally_WhenTheUserIdOrStampClaimIsMissingOrMalformed_ShouldBePrincipalUnreadable(string defect)
    {
        var email = Email("local-claims");
        await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);

        Service.CheckLocally(principal, now, out _)
            .ShouldBe(SessionVerdict.Valid, "Control: the principal without the defect must pass.");

        var identity = principal.Identity.ShouldBeOfType<ClaimsIdentity>();

        switch (defect)
        {
            case "UserIdMissing":
                RemoveAll(identity, IdentityClaimTypes.UserIdClaimType);
                break;
            case "UserIdNotAGuid":
                RemoveAll(identity, IdentityClaimTypes.UserIdClaimType);
                identity.AddClaim(new Claim(IdentityClaimTypes.UserIdClaimType, "not-a-guid"));
                break;
            case "StampMissing":
                RemoveAll(identity, IdentityClaimTypes.SecurityStampClaimType);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(defect), defect, "Not a defect this test knows.");
        }

        Service.CheckLocally(principal, now, out _).ShouldBe(SessionVerdict.PrincipalUnreadable);
    }

    [Theory]
    [InlineData("StartedAt")]
    [InlineData("ValidatedAt")]
    public async Task CheckLocally_WhenASessionTimeIsLaterThanNow_ShouldBePrincipalUnreadable(string time)
    {
        var email = Email("local-times");
        await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();

        var control = await CreatePrincipalAsync(email, now, now);
        Service.CheckLocally(control, now, out _)
            .ShouldBe(SessionVerdict.Valid, "Control: session times equal to now must pass.");

        // ValidatedAt may never precede StartedAt, so a later StartedAt carries a later ValidatedAt.
        var principal = time switch
        {
            "StartedAt" => await CreatePrincipalAsync(email, now + OneSecond, now + OneSecond),
            "ValidatedAt" => await CreatePrincipalAsync(email, now, now + OneSecond),
            _ => throw new ArgumentOutOfRangeException(nameof(time), time, "Not a session time."),
        };

        Service.CheckLocally(principal, now, out _).ShouldBe(SessionVerdict.PrincipalUnreadable);
    }

    [Fact]
    public async Task CheckAsync_ForAFreshlySignedInPrincipal_ShouldBeValid()
    {
        var email = Email("fresh");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.Valid);
        check.ValidatedAt.ShouldBe(now);
        check.ApplyBefore.ShouldBe(now + SessionOptions.ValidationDeadline);
        _host.Reader.For(userId).CallCount.ShouldBe(1);
        LogsFor(userId).ShouldBeEmpty("A Valid check logs nothing.");
    }

    [Fact]
    public async Task CheckAsync_AfterTheSecurityStampChanges_ShouldBeStampChanged()
    {
        var email = Email("stamp");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.StampChanged);

        var record = await _host.Logs.WaitForAsync(VerdictEventId, userId);
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain(nameof(SessionVerdict.StampChanged));
    }

    [Fact]
    public async Task CheckAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged()
    {
        var email = Email("role-removed");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var stampBefore = await ReadStampAsync(userId);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.RemoveFromRoleAsync(user, EnvanexRoles.Viewer)).Succeeded.ShouldBeTrue());

        (await ReadStampAsync(userId)).ShouldBe(
            stampBefore,
            "The role removal moved the security stamp, so this case no longer shows a role change the stamp misses.");

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.RolesChanged);
    }

    [Fact]
    public async Task CheckAsync_AfterARoleIsAdded_ShouldBeRolesChanged()
    {
        var email = Email("role-added");
        await RecreateUserAsync(email, EnvanexRoles.Viewer);
        await IdentitySeeder.EnsureRoleAsync(_host.Factory.Services, EnvanexRoles.Administrator);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.AddToRoleAsync(user, EnvanexRoles.Administrator)).Succeeded.ShouldBeTrue());

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.RolesChanged);
    }

    [Fact]
    public async Task CheckAsync_AfterTheUserIsDeleted_ShouldBeUserMissing()
    {
        var email = Email("deleted");
        await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.DeleteAsync(user)).Succeeded.ShouldBeTrue());

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.UserMissing);
    }

    [Fact]
    public async Task CheckAsync_AfterFailedSignInsLockTheUserOut_ShouldStayValid()
    {
        // A user of its own: Identity stamps the lockout on the system clock for fifteen real
        // minutes, so no other case may meet it.
        var email = Email("lockout");
        await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);

        var attempts = _host.Factory.Services
            .GetRequiredService<IOptions<IdentityOptions>>().Value.Lockout.MaxFailedAccessAttempts;

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            using var scope = _host.Factory.Services.CreateScope();
            var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

            (await identityService.ValidateCredentialsAsync(email, WrongPassword)).IsFailure.ShouldBeTrue();
        }

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.IsLockedOutAsync(user)).ShouldBeTrue(
                $"Control: {attempts} wrong passwords must lock the user out, or Valid below proves nothing."));

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.Valid);
    }

    [Fact]
    public async Task CheckAsync_AtTheAbsoluteLifetime_ShouldBeLifetimeExceededWithoutReadingTheStore()
    {
        var email = Email("cap");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var reads = _host.Reader.For(userId);

        var startedBeforeTheCap = now - SessionOptions.AbsoluteLifetime + OneSecond;
        var beforeTheCap = await CreatePrincipalAsync(email, startedBeforeTheCap, startedBeforeTheCap);

        (await Service.CheckAsync(beforeTheCap, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound))
            .Verdict.ShouldBe(SessionVerdict.Valid, "Control: one second before the cap the check reads and passes.");
        reads.CallCount.ShouldBe(1);

        var startedAtTheCap = now - SessionOptions.AbsoluteLifetime;
        var atTheCap = await CreatePrincipalAsync(email, startedAtTheCap, startedAtTheCap);

        var check = await Service.CheckAsync(atTheCap, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.LifetimeExceeded);
        reads.CallCount.ShouldBe(1, "The check at the cap read the store.");
        LogsFor(userId).ShouldBeEmpty("A verdict returned without reading the store logs nothing.");
    }

    [Fact]
    public async Task CheckAsync_ForAPrincipalWithoutSessionTimes_ShouldBePrincipalUnreadableWithoutReadingTheStore()
    {
        var email = Email("no-times");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);

        ClaimsPrincipal principal;

        using (var scope = _host.Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
            var claimsPrincipalFactory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<EnvanexUser>>();
            var user = (await userManager.FindByEmailAsync(email)).ShouldNotBeNull();

            // What a cookie issued before session times existed carries.
            principal = await claimsPrincipalFactory.CreateAsync(user);
        }

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.PrincipalUnreadable);
        _host.Reader.For(userId).CallCount.ShouldBe(0);
        LogsFor(userId).ShouldBeEmpty("A verdict returned without reading the store logs nothing.");

        // An unreadable principal yields no user id a record could carry, so no record from the
        // service at all: this test's check is the only one since the reset.
        ServiceLogs().ShouldBeEmpty("A verdict returned without reading the store logs nothing.");
    }

    [Fact]
    public async Task CheckAsync_ShouldReportTheCheckStartFlooredToTheSecondAsValidatedAt()
    {
        var email = Email("floored-start");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, signedInAt, signedInAt);
        var reads = _host.Reader.For(userId);
        var advanceDuringTheRead = TimeSpan.FromSeconds(10);

        advanceDuringTheRead.ShouldBeLessThan(
            SessionOptions.ValidationDeadline,
            "The advance during the read must stay inside the deadline, or the check ends as DeadlineExceeded.");

        try
        {
            _host.Clock.Advance(TimeSpan.FromMilliseconds(500));
            var checkStart = _host.Clock.GetUtcNow();
            reads.SnapshotAndHold();

            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            await reads.WaitForCallAsync(1);

            _host.Clock.Advance(advanceDuringTheRead);
            await reads.ReleaseAsync();

            var check = await checking.WaitAsync(RealTimeBound);

            check.Verdict.ShouldBe(SessionVerdict.Valid);
            check.ValidatedAt.ShouldBe(SessionTimes.FloorToSecond(checkStart));
            check.ValidatedAt.ShouldBe(signedInAt);
        }
        finally
        {
            await reads.ReleaseAsync();
            AdvanceToTheNextWholeSecond();
        }
    }

    [Fact]
    public async Task CheckAsync_WhenTheStoreIgnoresItsTokenAndHangs_ShouldReturnDeadlineExceededAtTheDeadline()
    {
        var email = Email("hang");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            await reads.WaitForCallAsync(1);

            _host.Clock.Advance(SessionOptions.ValidationDeadline - OneSecond);
            checking.IsCompleted.ShouldBeFalse("The check stopped waiting before its deadline.");

            _host.Clock.Advance(OneSecond);
            var check = await checking.WaitAsync(RealTimeBound);

            check.Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
            check.ApplyBefore.ShouldBe(now + SessionOptions.ValidationDeadline);

            var warning = await _host.Logs.WaitForAsync(DeadlineExceededEventId, userId);
            warning.Level.ShouldBe(LogLevel.Warning);

            var verdict = await _host.Logs.WaitForAsync(VerdictEventId, userId);
            verdict.Level.ShouldBe(LogLevel.Information);
            verdict.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded()
    {
        var email = Email("cooperative");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: true);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            var read = await reads.WaitForCallAsync(1);

            _host.Clock.Advance(SessionOptions.ValidationDeadline);
            var check = await checking.WaitAsync(RealTimeBound);

            check.Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
            check.Verdict.ShouldNotBe(SessionVerdict.StoreFailed);
            var outcome = await read.Completion.WaitAsync(RealTimeBound);
            outcome.ShouldNotBeNull(
                "Control: the reader must have honoured its token and thrown, or this is the non-cooperative case.");
            outcome.ShouldBeAssignableTo<OperationCanceledException>(
                "Control: the reader must have honoured its token and thrown, or this is the non-cooperative case.");
            _host.Logs.WithEventId(StoreFailedEventId).Where(record => Carries(record, userId)).ShouldBeEmpty();
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded()
    {
        var email = Email("clock-in-call");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var reads = _host.Reader.For(userId);
        reads.AdvanceClockDuringNextCall(SessionOptions.ValidationDeadline);
        reads.Hang(observeToken: false);

        try
        {
            // No further advance: only a deadline registered before the reader call can fire.
            var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None)
                .WaitAsync(RealTimeBound);

            check.Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline()
    {
        var email = Email("token");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            var read = await reads.WaitForCallAsync(1);

            read.Token.CanBeCanceled.ShouldBeTrue("The store was handed a token nothing can cancel.");
            read.Token.IsCancellationRequested.ShouldBeFalse();

            _host.Clock.Advance(SessionOptions.ValidationDeadline - OneSecond);
            read.Token.IsCancellationRequested.ShouldBeFalse("The store's token was cancelled before the deadline.");

            _host.Clock.Advance(OneSecond);
            read.Token.IsCancellationRequested.ShouldBeTrue("The store's token was not cancelled at the deadline.");

            (await checking.WaitAsync(RealTimeBound)).Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_WithAnAnchoredDeadline_ShouldStopWaitingThereRatherThanAfterValidationDeadline()
    {
        var email = Email("anchored");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var remaining = WholeSecondsBelowTheDeadline();

        // An anchor whose latest verdict moment falls `remaining` after now, well before
        // now + ValidationDeadline.
        var anchor = now - SessionOptions.RevalidationInterval - SessionOptions.ValidationDeadline + remaining;
        var latestVerdictAt = SessionTimes.LatestVerdictAt(anchor, SessionOptions);
        var principal = await CreatePrincipalAsync(email, anchor, anchor);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt, CancellationToken.None);
            await reads.WaitForCallAsync(1);

            _host.Clock.Advance(remaining - OneSecond);
            checking.IsCompleted.ShouldBeFalse("The check stopped waiting before its anchored deadline.");

            _host.Clock.Advance(OneSecond);
            var check = await checking.WaitAsync(RealTimeBound);

            check.Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
            check.ApplyBefore.ShouldBe(latestVerdictAt);
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_WhenTheAnchoredDeadlineHasAlreadyPassed_ShouldReturnDeadlineExceededWithoutReadingTheStore()
    {
        var email = Email("anchored-passed");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();

        // The anchor whose latest verdict moment is now.
        var anchor = now - SessionOptions.RevalidationInterval - SessionOptions.ValidationDeadline;
        var latestVerdictAt = SessionTimes.LatestVerdictAt(anchor, SessionOptions);
        var principal = await CreatePrincipalAsync(email, anchor, anchor);

        var check = await Service.CheckAsync(principal, latestVerdictAt, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
        check.ApplyBefore.ShouldBe(now);
        _host.Reader.For(userId).CallCount.ShouldBe(0);
        LogsFor(userId).ShouldBeEmpty("A verdict returned without reading the store logs nothing.");
    }

    [Fact]
    public async Task CheckAsync_WhenTheCheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapWithLifetimeExceeded()
    {
        var email = Email("spans-cap");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var untilTheCap = WholeSecondsBelowTheDeadline();

        // The cap falls `untilTheCap` after the check starts, before its own deadline would.
        var startedAt = now - SessionOptions.AbsoluteLifetime + untilTheCap;
        var principal = await CreatePrincipalAsync(email, startedAt, startedAt);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            await reads.WaitForCallAsync(1);

            _host.Clock.Advance(untilTheCap - OneSecond);
            checking.IsCompleted.ShouldBeFalse("The check stopped waiting before the cap.");

            _host.Clock.Advance(OneSecond);
            var check = await checking.WaitAsync(RealTimeBound);

            check.Verdict.ShouldBe(SessionVerdict.LifetimeExceeded);
            check.ApplyBefore.ShouldBe(startedAt + SessionOptions.AbsoluteLifetime);

            var warning = await _host.Logs.WaitForAsync(DeadlineExceededEventId, userId);
            warning.Level.ShouldBe(LogLevel.Warning);

            var verdict = await _host.Logs.WaitForAsync(VerdictEventId, userId);
            verdict.Level.ShouldBe(LogLevel.Information);
            verdict.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_WhenTheCallersTokenIsCancelled_ShouldThrowOperationCanceledException()
    {
        var email = Email("caller-cancelled");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        try
        {
            using var caller = new CancellationTokenSource();
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, caller.Token);
            var read = await reads.WaitForCallAsync(1);

            await caller.CancelAsync();

            var exception = await Record.ExceptionAsync(() => checking.WaitAsync(RealTimeBound));

            exception.ShouldNotBeNull();
            exception.ShouldBeAssignableTo<OperationCanceledException>();
            read.Token.IsCancellationRequested.ShouldBeTrue("The caller's cancellation did not reach the store's token.");
            LogsFor(userId).ShouldBeEmpty("A cancelled check is not a verdict and logs none.");
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_WhenTheStoreThrows_ShouldReturnStoreFailedAndLogTheErrorWithItsException()
    {
        var email = Email("store-throws");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var injected = new InvalidOperationException("Injected store failure.");
        _host.Reader.For(userId).Throw(injected);

        var check = await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound);

        check.Verdict.ShouldBe(SessionVerdict.StoreFailed);

        var error = await _host.Logs.WaitForAsync(StoreFailedEventId, userId);
        error.Level.ShouldBe(LogLevel.Error);
        error.Exception.ShouldBeSameAs(injected);

        var verdict = await _host.Logs.WaitForAsync(VerdictEventId, userId);
        verdict.Level.ShouldBe(LogLevel.Information);
        verdict.Message.ShouldContain(nameof(SessionVerdict.StoreFailed));
    }

    [Fact]
    public async Task CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope()
    {
        var email = Email("abandoned");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            var read = await reads.WaitForCallAsync(1);

            _host.Clock.Advance(SessionOptions.ValidationDeadline);
            (await checking.WaitAsync(RealTimeBound)).Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);

            read.Completion.IsCompleted.ShouldBeFalse(
                "Control: the read must still be in flight after the check returned, or nothing was abandoned.");

            // Released, the read goes on to the real store through the context of its own scope.
            await reads.ReleaseAsync();
            var outcome = await read.Completion.WaitAsync(RealTimeBound);

            outcome.ShouldNotBeOfType<ObjectDisposedException>(
                "The abandoned read found its scope disposed: the check did not leave the read its own scope.");
            outcome.ShouldNotBeNull(
                "The abandoned read should have ended on its token, which the deadline cancelled.");
            outcome.ShouldBeAssignableTo<OperationCanceledException>(
                "The abandoned read should have ended on its token, which the deadline cancelled.");
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CheckAsync_Logs_ShouldCarryTheUserIdAndNeverTheEmail()
    {
        var email = Email("logs");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var reads = _host.Reader.For(userId);

        // 3001: the store does not answer before the deadline.
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now, now);
        reads.Hang(observeToken: false);

        try
        {
            var checking = Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None);
            await reads.WaitForCallAsync(1);
            _host.Clock.Advance(SessionOptions.ValidationDeadline);
            (await checking.WaitAsync(RealTimeBound)).Verdict.ShouldBe(SessionVerdict.DeadlineExceeded);
        }
        finally
        {
            await reads.ReleaseAsync();
        }

        // 3002: the store throws.
        reads.Throw(new InvalidOperationException("Injected store failure."));
        now = _host.Clock.GetUtcNow();
        principal = await CreatePrincipalAsync(email, now, now);
        (await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound))
            .Verdict.ShouldBe(SessionVerdict.StoreFailed);

        // 3003: the store answers with a changed stamp.
        reads.Pass();
        now = _host.Clock.GetUtcNow();
        principal = await CreatePrincipalAsync(email, now, now);
        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());
        (await Service.CheckAsync(principal, latestVerdictAt: null, CancellationToken.None).WaitAsync(RealTimeBound))
            .Verdict.ShouldBe(SessionVerdict.StampChanged);

        var records = _host.Logs.Records
            .Where(record => record.Category == typeof(SessionVerdictService).FullName)
            .ToList();

        foreach (var eventId in new[] { DeadlineExceededEventId, StoreFailedEventId, VerdictEventId })
        {
            records.ShouldContain(
                record => record.EventId.Id == eventId && Carries(record, userId),
                $"No {eventId} record carries the user id.");
        }

        foreach (var record in records)
        {
            record.Message.ShouldNotContain(email, Case.Insensitive);
            (record.Exception?.Message ?? string.Empty).ShouldNotContain(email, Case.Insensitive);
        }
    }

    private static string Email(string name) => EmailPrefix + name + EmailDomain;

    private static bool Carries(CapturedLog record, Guid userId)
        => record.Message.Contains(userId.ToString(), StringComparison.OrdinalIgnoreCase);

    private static void RemoveAll(ClaimsIdentity identity, string claimType)
    {
        foreach (var claim in identity.FindAll(claimType).ToList())
        {
            identity.RemoveClaim(claim);
        }
    }

    private IReadOnlyList<CapturedLog> LogsFor(Guid userId)
        => [.. ServiceLogs().Where(record => Carries(record, userId))];

    private IReadOnlyList<CapturedLog> ServiceLogs()
        => [.. _host.Logs.Records.Where(record => record.Category == typeof(SessionVerdictService).FullName)];

    /// <summary>
    /// A whole number of seconds, at least one and below <c>ValidationDeadline</c>: about a third
    /// of it.
    /// </summary>
    private TimeSpan WholeSecondsBelowTheDeadline()
    {
        var seconds = Math.Max(1, Math.Floor(SessionOptions.ValidationDeadline.TotalSeconds / 3));
        var span = TimeSpan.FromSeconds(seconds);

        span.ShouldBeLessThan(SessionOptions.ValidationDeadline, "The pinned deadline is too short for this case.");

        return span;
    }

    private void AdvanceToTheNextWholeSecond()
    {
        var remainder = _host.Clock.GetUtcNow().Ticks % TimeSpan.TicksPerSecond;

        if (remainder != 0)
        {
            _host.Clock.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerSecond - remainder));
        }
    }

    private Task<ClaimsPrincipal> CreatePrincipalAsync(string email, DateTimeOffset startedAt, DateTimeOffset validatedAt)
        => SessionPrincipalFactory.CreateAsync(_host.Factory.Services, email, startedAt, validatedAt);

    /// <summary>
    /// A fresh user of this class, in exactly <paramref name="roles"/>: any user left at the email
    /// is deleted first, so no state from an earlier run of the case survives.
    /// </summary>
    private async Task<Guid> RecreateUserAsync(string email, params string[] roles)
    {
        var services = _host.Factory.Services;

        foreach (var role in roles)
        {
            await IdentitySeeder.EnsureRoleAsync(services, role);
        }

        using (var scope = services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

            if (await userManager.FindByEmailAsync(email) is { } existing)
            {
                (await userManager.DeleteAsync(existing)).Succeeded.ShouldBeTrue();
            }
        }

        var userId = await IdentitySeeder.CreateUserAsync(services, email, Password);

        foreach (var role in roles)
        {
            await IdentitySeeder.EnsureUserInRoleAsync(services, email, role);
        }

        return userId;
    }

    private async Task WithUserAsync(string email, Func<UserManager<EnvanexUser>, EnvanexUser, Task> action)
    {
        using var scope = _host.Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var user = (await userManager.FindByEmailAsync(email)).ShouldNotBeNull();

        await action(userManager, user);
    }

    private async Task<string?> ReadStampAsync(Guid userId)
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Users
            .Where(user => user.Id == userId)
            .Select(user => user.SecurityStamp)
            .SingleAsync();
    }
}
