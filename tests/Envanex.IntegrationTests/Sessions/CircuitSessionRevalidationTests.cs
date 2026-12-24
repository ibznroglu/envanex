using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Envanex.Application.Authentication;
using Envanex.Application.Authentication.Commands;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// The circuit's session check on the shared session host: when the provider reads the store, what
/// it applies, when it signs the circuit out, and what a late or superseded verdict may still do.
/// </summary>
/// <remarks>
/// Providers come from scopes of the host's own, which each test disposes; a case that needs other
/// options or another log makes its own with <see cref="CreateProvider"/>. A state is set through
/// <c>SetAuthenticationState</c>, the call the hub makes; a reconnect is a second call on the same
/// provider, a new circuit a provider from a new scope. A flip is awaited through
/// <c>AuthenticationStateChanged</c>. Every run is captured right after its set and ends before its test
/// does, so none reaches a later one. Every instant comes from the host's clock and every span from the
/// provider's options; the clock only moves forward, by whole seconds unless a case says otherwise.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class CircuitSessionRevalidationTests : IAsyncLifetime
{
    private const string Password = "Envanex-Session-Parola-1";
    private const string WrongPassword = "Envanex-Yanlis-Parola-9";
    private const string EmailPrefix = "circuit-session-";
    private const string EmailDomain = "@envanex.test";

    private const int DeadlineExceededEventId = 3001;
    private const int StoreFailedEventId = 3002;
    private const int VerdictEventId = 3003;
    private const int StateFailedEventId = 3201;
    private const int SignedOutEventId = 3202;
    private const int DiscardedAsSupersededEventId = 3204;
    private const int DiscardedAsDisposedEventId = 3205;

    private const string ConditionNotMet =
        "The pinned Auth:Session values do not meet this case's condition (PR 7a plan, Phase 3); "
        + "the plan asks for a stop-and-report, not a new schedule.";

    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public CircuitSessionRevalidationTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private TimeSpan Interval => _host.Options.RevalidationInterval;

    private TimeSpan Deadline => _host.Options.ValidationDeadline;

    private TimeSpan Lifetime => _host.Options.AbsoluteLifetime;

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void AuthenticationStateProvider_ShouldBeTheRevalidatingIdentityProvider()
    {
        using var scope = _fixture.WebApplicationFactory.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()
            .ShouldBeOfType<RevalidatingIdentityAuthenticationStateProvider>();
    }

    [Fact]
    public void TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider()
    {
        using var scope = _fixture.WebApplicationFactory.Services.CreateScope();
        var services = scope.ServiceProvider;

        services.GetRequiredService<AuthenticationStateProvider>()
            .ShouldBeOfType<RevalidatingIdentityAuthenticationStateProvider>("Control: the scope resolves the provider.");

        // Static rendering calls SetAuthenticationState on every registered
        // IHostEnvironmentAuthenticationStateProvider after its own cast, so a registration here would
        // write the state twice per render.
        services.GetServices<IHostEnvironmentAuthenticationStateProvider>()
            .OfType<RevalidatingIdentityAuthenticationStateProvider>()
            .ShouldBeEmpty("The provider is registered as an IHostEnvironmentAuthenticationStateProvider.");
    }

    [Theory]
    [InlineData("SignedIn", "/")]
    [InlineData("Anonymous", "/login")]
    public async Task StaticRender_ShouldWriteTheAuthenticationStateOnce(string principal, string path)
    {
        var counter = new StateWriteCounter();
        await using var factory = _fixture.WebApplicationFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IStartupFilter>(counter)));

        HttpClient client;

        if (principal == "SignedIn")
        {
            var email = Email("static-render");
            var services = _fixture.WebApplicationFactory.Services;
            await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);
            await IdentitySeeder.EnsureUserAsync(services, email, Password);
            await IdentitySeeder.EnsureUserInRoleAsync(services, email, EnvanexRoles.Viewer);

            client = await CookieAuthHelper.SignInAsync(factory, email, Password);
        }
        else
        {
            client = CookieAuthHelper.CreateNonRedirectingClient(factory);
        }

        using (client)
        {
            var requestId = Guid.NewGuid().ToString("N");
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add(StateWriteCounter.RequestHeader, requestId);

            using var response = await client.SendAsync(request);

            response.StatusCode.ShouldBe(HttpStatusCode.OK, $"Control: {path} must render for a {principal} request.");

            // Each write delivers before it returns, on the request's thread, so one notification is
            // one write.
            counter.CountFor(requestId).ShouldBe(1, $"Static rendering of {path} did not write the authentication state exactly once.");
        }
    }

    [Fact]
    public async Task Provider_BeforeAnyStateIsSet_ShouldThrowLikeTheFrameworkProvider()
    {
        var circuit = OpenCircuit();

        try
        {
            var framework = Should.Throw<InvalidOperationException>(
                () => { _ = new ServerAuthenticationStateProvider().GetAuthenticationStateAsync(); });

            var thrown = Should.Throw<InvalidOperationException>(
                () => { _ = circuit.Provider.GetAuthenticationStateAsync(); });

            thrown.Message.ShouldBe(framework.Message);
            circuit.Notifications.ShouldBeEmpty();
            circuit.Provider.CurrentRun.IsCompleted.ShouldBeTrue("A run exists before any state was set.");
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun()
    {
        var email = Email("anonymous-state");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, now, now));
        var anonymous = AnonymousState();
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(signedIn);
            run.IsCompleted.ShouldBeFalse("Control: a principal validated now starts a run that waits for its due time.");

            var afterTheAnonymousSet = circuit.Set(anonymous);

            circuit.State.ShouldBeSameAs(anonymous, "The anonymous state was not published as given.");
            afterTheAnonymousSet.IsCompleted.ShouldBeTrue("A set that starts no run did not store a completed task.");
            afterTheAnonymousSet.ShouldNotBeSameAs(run);

            await run.WaitAsync(RealTimeBound);

            circuit.Notifications.Select(observed => observed.State).ShouldBe([signedIn, anonymous]);
            _host.Reader.For(userId).CallCount.ShouldBe(0);
            SignOutsFor(userId).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_BeforeTheCheckIsDue_ShouldNotReadTheStore()
    {
        var email = Email("not-due");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);
            reads.CallCount.ShouldBe(0, "The set read the store although the principal was validated now.");

            AdvanceTo(validatedAt + Interval - OneSecond);

            reads.CallCount.ShouldBe(0, "The store was read before the principal's check was due.");
            circuit.State.ShouldBeSameAs(signedIn);

            AdvanceTo(validatedAt + Interval);

            // Control: the check is made once it is due.
            await reads.WaitForCallAsync(1);
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Theory]
    [InlineData("StampChange", nameof(SessionVerdict.StampChanged))]
    [InlineData("RoleRemoval", nameof(SessionVerdict.RolesChanged))]
    [InlineData("RoleAddition", nameof(SessionVerdict.RolesChanged))]
    [InlineData("Deletion", nameof(SessionVerdict.UserMissing))]
    public async Task Provider_AfterARevocation_ShouldSignTheCircuitOutAtItsNextCheck(string revocation, string expectedVerdict)
    {
        var email = Email("revocation-" + revocation);
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();

        // Built by the claims factory CookieSignInService uses, so it carries the stamp and the roles a
        // real cookie principal does.
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);

            // Control: a freshly issued principal passes its first check, or the sign-out below proves
            // nothing.
            var firstVerdict = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);
            AdvanceTo(validatedAt + Interval);
            await reads.WaitForCallAsync(1);

            // The applied Valid's next wait is registered outside this case's calls (the
            // registration rule).
            var nextWait = _host.TimeProvider.ObserveTimerDueAt(validatedAt + Interval + Interval);
            await LetTheWriteThroughAsync(circuit, firstVerdict);

            circuit.State.ShouldBeSameAs(signedIn, "Control: a freshly issued principal must pass its first check.");
            SignOutsFor(userId).ShouldBeEmpty("Control: a freshly issued principal must pass its first check.");

            await RevokeAsync(email, userId, revocation);
            await nextWait.WaitAsync(RealTimeBound);
            AdvanceTo(validatedAt + Interval + Interval);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            IsAnonymous(circuit.State).ShouldBeTrue(
                "The circuit kept its principal after its user's session was revoked; an open circuit would keep it.");
            reads.CallCount.ShouldBe(2);

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Level.ShouldBe(LogLevel.Information);
            record.Message.ShouldContain(expectedVerdict);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_AfterFailedSignInsLockTheUserOut_ShouldKeepTheCircuitSignedIn()
    {
        // A user of its own: Identity stamps the lockout for fifteen real minutes, so no other case may
        // meet it.
        var email = Email("lockout");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);

            var attempts = _host.Factory.Services
                .GetRequiredService<IOptions<IdentityOptions>>().Value.Lockout.MaxFailedAccessAttempts;

            using (var apiClient = _host.Factory.CreateClient())
            {
                for (var attempt = 0; attempt < attempts; attempt++)
                {
                    using var login = await apiClient.PostAsJsonAsync("/api/auth/login", new LoginCommand(email, WrongPassword));

                    login.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
                }
            }

            await WithUserAsync(email, async (userManager, user) =>
                (await userManager.IsLockedOutAsync(user)).ShouldBeTrue(
                    $"Control: {attempts} wrong passwords must lock the user out, or the result below proves nothing."));

            var verdict = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);
            AdvanceTo(validatedAt + Interval);
            await reads.WaitForCallAsync(1);
            await LetTheWriteThroughAsync(circuit, verdict);

            circuit.State.ShouldBeSameAs(signedIn, "A lockout from failed sign-ins signed the circuit out.");
            reads.CallCount.ShouldBe(1, "Control: the check was due, so it read the store.");
            circuit.Notifications.Select(observed => observed.State).ShouldBe([signedIn]);
            SignOutsFor(userId).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart()
    {
        var email = Email("valid-user");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);

        // The first check starts two and a half seconds after it falls due, so its floored start, the
        // next anchor, differs both from its due time and from the start itself.
        var firstCheckAt = validatedAt + Interval + TimeSpan.FromSeconds(2.5);
        var anchor = SessionTimes.FloorToSecond(firstCheckAt);
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(signedIn);

            var firstVerdict = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);
            AdvanceTo(firstCheckAt);
            await reads.WaitForCallAsync(1);

            // The applied Valid's next wait is registered outside this case's calls (the
            // registration rule).
            var nextWait = _host.TimeProvider.ObserveTimerDueAt(anchor + Interval);
            await LetTheWriteThroughAsync(circuit, firstVerdict);

            circuit.State.ShouldBeSameAs(signedIn, "Control: the first check's Valid must be applied.");

            reads.Hang(observeToken: false);
            await nextWait.WaitAsync(RealTimeBound);
            AdvanceTo(anchor + Interval - OneSecond);

            reads.CallCount.ShouldBe(1, "The second check started before one interval after the first check's floored start.");

            AdvanceTo(anchor + Interval);
            var second = await reads.WaitForCallAsync(2);

            // The second check's deadline is anchored at the same instant: anchor + interval + deadline.
            AdvanceTo(anchor + Interval + Deadline - OneSecond);
            second.Token.IsCancellationRequested.ShouldBeFalse(
                "The second check's deadline fell before one interval and one deadline after the first check's floored start.");

            circuit.Provider.CurrentRun.ShouldBeSameAs(run, "The applied Valid stored into CurrentRun.");
            run.IsCompleted.ShouldBeFalse();
            circuit.State.ShouldBeSameAs(signedIn);
            SignOutsFor(userId).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
            AdvanceToTheNextWholeSecond();
        }
    }

    [Fact]
    public async Task Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime()
    {
        Interval.ShouldBeGreaterThan(OneMinute, ConditionNotMet);

        var email = Email("reconnect");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, validatedAt, validatedAt);
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            var firstRun = circuit.Set(StateOf(principal));

            AdvanceTo(validatedAt + Interval - OneMinute);

            // The reconnect: the hub sets the same principal again.
            _ = circuit.Set(StateOf(principal));

            var verdict = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);
            AdvanceTo(validatedAt + Interval);
            await reads.WaitForCallAsync(1);
            await LetTheWriteThroughAsync(circuit, verdict);

            reads.CallCount.ShouldBe(1, "The superseded run read the store as well.");

            AdvanceTo(validatedAt + Interval + Interval - OneMinute);

            reads.CallCount.ShouldBe(1, "The reconnect moved the principal's due time to one interval after the reconnect.");
            await firstRun.WaitAsync(RealTimeBound);
            IsAnonymous(circuit.State).ShouldBeFalse();
            SignOutsFor(userId).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime()
    {
        var email = Email("older-validated-at");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var validatedAt = now - WholeSecondsOf(Interval * 2 / 3);
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var dueAt = validatedAt + Interval;
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);

            AdvanceTo(dueAt - OneSecond);
            reads.CallCount.ShouldBe(0, "The store was read before the principal's due time.");

            AdvanceTo(dueAt);

            // One interval after the principal's validation, not after the new circuit's start.
            await reads.WaitForCallAsync(1);
            dueAt.ShouldBeLessThan(now + Interval);
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt()
    {
        Interval.ShouldBeGreaterThan(OneMinute + (Interval / 3), ConditionNotMet);

        var email = Email("started-before-due");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var revokedAt = validatedAt + WholeSecondsOf(Interval / 3);
        var circuit = OpenCircuit();

        try
        {
            AdvanceTo(revokedAt);
            await RevokeAsync(email, userId, "StampChange");

            AdvanceTo(validatedAt + Interval - OneMinute);

            // A new circuit, with the principal the cookie still carries.
            _ = circuit.Set(signedIn);

            AdvanceTo(validatedAt + Interval);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            _host.Clock.GetUtcNow().ShouldBe(validatedAt + Interval);
            _host.Clock.GetUtcNow().ShouldBeLessThan(revokedAt + Interval + Deadline);
            reads.CallCount.ShouldBe(1);

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.StampChanged));
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_ForAnOverduePrincipal_ShouldCheckAtOnceWithTheRemainingDeadline()
    {
        var early = WholeSecondsBelowTheDeadline();
        var email = Email("overdue");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var validatedAt = now - Interval - early;
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);

            var read = await reads.WaitForCallAsync(1);

            AdvanceTo(now + Deadline - early - OneSecond);

            read.Token.IsCancellationRequested.ShouldBeFalse("The check stopped waiting before the principal's latest verdict moment.");
            circuit.State.ShouldBeSameAs(signedIn);

            AdvanceTo(now + Deadline - early);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            read.Token.IsCancellationRequested.ShouldBeTrue();

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));
            reads.CallCount.ShouldBe(1);
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Theory]
    [InlineData("NoSessionTimes", nameof(SessionVerdict.PrincipalUnreadable))]
    [InlineData("PastTheCap", nameof(SessionVerdict.LifetimeExceeded))]
    [InlineData("PastTheLatestVerdictMoment", nameof(SessionVerdict.DeadlineExceeded))]
    [InlineData("SessionTimeLaterThanNow", nameof(SessionVerdict.PrincipalUnreadable))]
    public async Task Provider_WhenTheSetPrincipalFailsItsLocalCheck_ShouldPublishAnonymousWithoutReadingTheStore(
        string failure, string expectedVerdict)
    {
        var email = Email("local-check-" + failure);
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();

        var principal = failure switch
        {
            "NoSessionTimes" => await CreatePrincipalWithoutSessionTimesAsync(email),
            "PastTheCap" => await CreatePrincipalAsync(email, now - Lifetime, now - OneSecond),
            "PastTheLatestVerdictMoment" => await CreatePrincipalAsync(email, now - Interval - Deadline, now - Interval - Deadline),
            "SessionTimeLaterThanNow" => await CreatePrincipalAsync(email, now, now + OneSecond),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Not a local check failure this test knows."),
        };

        var given = StateOf(principal);
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(given);

            circuit.State.ShouldNotBeSameAs(given, "The principal that failed its local check was published.");
            IsAnonymous(circuit.State).ShouldBeTrue();
            run.IsCompleted.ShouldBeTrue("A run started for a principal that failed its local check.");

            var observed = circuit.Notifications.ShouldHaveSingleItem("The subscriber did not see exactly one state.");
            IsAnonymous(observed.State).ShouldBeTrue("The subscriber saw the principal that failed its local check.");

            _host.Reader.For(userId).CallCount.ShouldBe(0);

            var signedOut = _host.Logs.WithEventId(SignedOutEventId).ShouldHaveSingleItem();
            signedOut.Message.ShouldContain(expectedVerdict);

            if (failure != "NoSessionTimes")
            {
                Carries(signedOut, userId).ShouldBeTrue("The sign-out record does not carry the user id it could read.");
            }

            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_AtTheAbsoluteLifetime_ShouldSignTheCircuitOutWithoutReadingTheStore()
    {
        var email = Email("at-cap");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var untilTheCap = WholeSecondsOf(Interval / 2);
        var cap = now + untilTheCap;

        // Started so that the cap falls before the principal's due time, now + interval.
        var signedIn = StateOf(await CreatePrincipalAsync(email, cap - Lifetime, now));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);

            AdvanceTo(cap - OneSecond);
            circuit.State.ShouldBeSameAs(signedIn);

            AdvanceTo(cap);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));
            reads.CallCount.ShouldBe(0, "The sign-out at the cap read the store.");
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public Task Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline()
        => SetRepeatedlyDuringACheckAsync(cooperative: false);

    [Fact]
    public Task Provider_WhenTheStateIsSetRepeatedlyDuringASlowCooperativeCheck_ShouldStillSignOutByTheFirstChecksDeadline()
        => SetRepeatedlyDuringACheckAsync(cooperative: true);

    [Fact]
    public async Task Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval()
    {
        var email = Email("stamp-after-read");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var checkStart = validatedAt + Interval;
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);
            reads.SnapshotAndHold();

            var verdict = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);
            AdvanceTo(checkStart);
            await reads.WaitForCallAsync(1);

            // The read has its snapshot; the revocation lands after it and before the verdict.
            AdvanceTo(checkStart + OneSecond);
            await RevokeAsync(email, userId, "StampChange");
            AdvanceTo(checkStart + Deadline - OneSecond);

            // The applied Valid's next wait is registered outside this case's calls (the registration
            // rule); it is awaited only after both release steps below.
            var nextWait = _host.TimeProvider.ObserveTimerDueAt(checkStart + Interval);
            await reads.ReleaseAsync();
            await LetTheWriteThroughAsync(circuit, verdict);

            circuit.State.ShouldBeSameAs(signedIn, "Control: the snapshot's Valid must be applied before its deadline.");

            reads.Pass();
            await nextWait.WaitAsync(RealTimeBound);
            AdvanceTo(checkStart + Interval - OneSecond);

            reads.CallCount.ShouldBe(1, "The store was read again before one interval after the check's start.");
            circuit.State.ShouldBeSameAs(signedIn);

            AdvanceTo(checkStart + Interval);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            reads.CallCount.ShouldBe(2);

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.StampChanged));
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenACheckSpansTheAbsoluteLifetime_ShouldSignTheCircuitOutAtTheCap()
    {
        var untilTheCap = WholeSecondsBelowTheDeadline();
        var email = Email("spans-cap");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var cap = now + untilTheCap;

        // Due now, so its check starts at the set; the cap falls untilTheCap after that start.
        var signedIn = StateOf(await CreatePrincipalAsync(email, cap - Lifetime, now - Interval));
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);

            var read = await reads.WaitForCallAsync(1);
            read.Token.IsCancellationRequested.ShouldBeFalse("Control: the store's token must be live before the cap.");

            AdvanceTo(cap - OneSecond);
            circuit.State.ShouldBeSameAs(signedIn);

            AdvanceTo(cap);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            read.Token.IsCancellationRequested.ShouldBeTrue("The store's token was not cancelled at the cap.");

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenAValidVerdictIsAppliedAtTheCap_ShouldSignTheCircuitOutInstead()
    {
        var untilTheCap = WholeSecondsBelowTheDeadline();
        var email = Email("valid-at-cap");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var cap = now + untilTheCap;
        var signedIn = StateOf(await CreatePrincipalAsync(email, cap - Lifetime, now - Interval));
        var reads = _host.Reader.For(userId);
        reads.SnapshotAndHold();
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);
            await reads.WaitForCallAsync(1);

            // Armed after the set, whose own in-lock read would otherwise take it: only B4's read can.
            _host.TimeProvider.AdvanceOnNextReadUnder(circuit.Lock, cap - _host.Clock.GetUtcNow());

            await reads.ReleaseAsync();

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            _host.Clock.GetUtcNow().ShouldBe(cap, "Control: the armed advance to the cap was not taken.");

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));

            // No deadline fired, so the check decided Valid, and B4's in-lock read refused it.
            _host.Logs.WithEventId(DeadlineExceededEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("The check stopped at its deadline, so the branch under test did not run.");
            reads.CallCount.ShouldBe(1);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldSignTheCircuitOutWithDeadlineExceeded()
    {
        // So that the check's ApplyBefore, its start plus the deadline, falls before the cap.
        (Interval + Deadline).ShouldBeLessThan(Lifetime, ConditionNotMet);

        var email = Email("valid-at-deadline");
        var userId = await RecreateUserAsync(email);
        var checkStart = _host.Clock.GetUtcNow();
        var applyBefore = checkStart + Deadline;
        var startedAt = checkStart - Interval;
        var signedIn = StateOf(await CreatePrincipalAsync(email, startedAt, startedAt));
        var reads = _host.Reader.For(userId);
        reads.SnapshotAndHold();
        var circuit = OpenCircuit();

        applyBefore.ShouldBeLessThan(startedAt + Lifetime);

        try
        {
            _ = circuit.Set(signedIn);
            await reads.WaitForCallAsync(1);

            // Armed after the set, whose own in-lock read would otherwise take it: only B4's read can.
            _host.TimeProvider.AdvanceOnNextReadUnder(circuit.Lock, applyBefore - _host.Clock.GetUtcNow());

            await reads.ReleaseAsync();

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            _host.Clock.GetUtcNow().ShouldBe(applyBefore, "Control: the armed advance to the deadline was not taken.");

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Level.ShouldBe(LogLevel.Information);
            record.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));

            // No deadline fired, so the check decided Valid, and B4's in-lock read refused it.
            _host.Logs.WithEventId(DeadlineExceededEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("The check stopped at its deadline, so the branch under test did not run.");
            reads.CallCount.ShouldBe(1);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenTheStoreHangs_ShouldSignTheCircuitOutAtTheDeadline()
    {
        var email = Email("store-hangs");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var checkStart = validatedAt + Interval;
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);
            reads.Hang(observeToken: false);

            AdvanceTo(checkStart);
            var read = await reads.WaitForCallAsync(1);

            AdvanceTo(checkStart + Deadline - OneSecond);
            read.Token.IsCancellationRequested.ShouldBeFalse("The check stopped waiting before its deadline.");
            circuit.State.ShouldBeSameAs(signedIn);

            AdvanceTo(checkStart + Deadline);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            read.Token.IsCancellationRequested.ShouldBeTrue();

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_ShouldHandTheStoreTheRunsTokenAndCancelItWhenTheStateIsSuperseded()
    {
        var email = Email("run-token");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(signedIn);
            reads.Hang(observeToken: false);

            AdvanceTo(validatedAt + Interval);
            var read = await reads.WaitForCallAsync(1);

            read.Token.CanBeCanceled.ShouldBeTrue("The store was handed a token that can never be cancelled.");
            read.Token.IsCancellationRequested.ShouldBeFalse("Control: the store's token must be live before the supersede.");

            // The clock stays before the check's deadline, so only the supersede can cancel the token.
            _ = circuit.Set(AnonymousState());

            read.Token.IsCancellationRequested.ShouldBeTrue("Superseding the state did not cancel the store's token.");

            await run.WaitAsync(RealTimeBound);

            SignOutsFor(userId).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenTheStoreThrows_ShouldSignTheCircuitOut()
    {
        var email = Email("store-throws");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(signedIn);
            reads.Throw(new InvalidOperationException("The session store is unavailable."));

            AdvanceTo(validatedAt + Interval);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            var storeFailed = await _host.Logs.WaitForAsync(StoreFailedEventId, userId);
            storeFailed.Level.ShouldBe(LogLevel.Error);

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Level.ShouldBe(LogLevel.Information);
            record.Message.ShouldContain(nameof(SessionVerdict.StoreFailed));
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenACheckThrowsInsteadOfAnswering_ShouldStillSignTheCircuitOut()
    {
        var email = Email("check-throws");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var raised = new ConcurrentQueue<Task<AuthenticationState>>();
        _host.Reader.For(userId).Throw(new InvalidOperationException("The session store is unavailable."));

        // The log fails with the store, so the check throws while it records the store's failure, and
        // the run cannot record its own either. The subscriber fails on the sign-out as well.
        var log = new FailingLog();
        using var loggers = LoggerFactory.Create(logging => logging.AddProvider(log));
        using var provider = CreateProvider(_host.Options, loggers);
        provider.AuthenticationStateChanged += state =>
        {
            raised.Enqueue(state);

            if (IsAnonymous(state))
            {
                throw new InvalidOperationException("The subscriber failed.");
            }
        };

        provider.SetAuthenticationState(signedIn);
        var run = provider.CurrentRun;
        run.IsCompleted.ShouldBeFalse("Control: the set starts a run that waits for its due time.");

        AdvanceTo(validatedAt + Interval);
        await Task.WhenAny(run, Task.Delay(RealTimeBound));

        IsAnonymous(provider.GetAuthenticationStateAsync())
            .ShouldBeTrue("The circuit stayed signed in after a check that threw.");
        run.IsCompletedSuccessfully.ShouldBeTrue("The run did not end within the bound, or it faulted.");
        raised.Select(IsAnonymous).ShouldBe([false, true]);
        _host.Reader.For(userId).CallCount.ShouldBe(1);

        // The check threw at its record of the store's failure (3002), so no verdict came; a verdict's
        // sign-out would have tried to log 3202. The 3201s are the subscriber's failure and the check's.
        log.Refused.ShouldBe([StoreFailedEventId, StateFailedEventId, StateFailedEventId]);
    }

    [Fact]
    public async Task Provider_WhenItsWaitIsLongerThanATimerTakes_ShouldSignTheCircuitOutAtTheSet()
    {
        var email = Email("wait-throws");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, now, now));
        var raised = new ConcurrentQueue<Task<AuthenticationState>>();

        // Task.Delay takes at most 4,294,967,294 ms, about 49.7 days.
        var options = new EnvanexSessionOptions
        {
            RevalidationInterval = TimeSpan.FromDays(50),
            IdleTimeout = TimeSpan.FromDays(50),
            AbsoluteLifetime = TimeSpan.FromDays(60),
        };

        // Control: a host boots with these values.
        EnvanexSessionOptionsGuard.ThrowIfInvalid(options);

        using var provider = CreateProvider(options, _host.Factory.Services.GetRequiredService<ILoggerFactory>());
        provider.AuthenticationStateChanged += raised.Enqueue;

        provider.SetAuthenticationState(signedIn);

        IsAnonymous(provider.GetAuthenticationStateAsync())
            .ShouldBeTrue("The circuit stayed signed in with no check to come.");
        provider.CurrentRun.IsCompletedSuccessfully.ShouldBeTrue("The run did not end with the set, or it faulted.");
        raised.Select(IsAnonymous).ShouldBe([true]);

        var failure = _host.Logs.WithEventId(StateFailedEventId).ShouldHaveSingleItem();
        Carries(failure, userId).ShouldBeTrue();
        failure.Level.ShouldBe(LogLevel.Error);
        failure.Message.ShouldContain("CheckThrew");
        failure.Exception.ShouldBeOfType<ArgumentOutOfRangeException>();
        SignOutsFor(userId).ShouldBeEmpty();
        _host.Reader.For(userId).CallCount.ShouldBe(0);
    }

    [Fact]
    public async Task Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState()
    {
        var email = Email("late-invalid");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = StateOf(await CreatePrincipalAsync(email, now - Interval, now - Interval));

        // Validated now, so its run, run B, waits for a due time the case never reaches.
        var newer = StateOf(await CreatePrincipalAsync(email, now, now));
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);
        var circuit = OpenCircuit();
        TestThread? setter = null;

        try
        {
            var runA = circuit.Set(overdue);
            await reads.WaitForCallAsync(1);
            await DeleteUserAsync(email);

            _host.TimeProvider.RecordReadsUnder(circuit.Lock);
            var newerSetsRead = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);

            // The setter records CurrentRun right after its set returns, which captures run B.
            setter = ProviderLockProbe.StartThread(() => circuit.Set(newer));

            await newerSetsRead.Entered.WaitAsync(RealTimeBound);
            newerSetsRead.ReadingThreadId.ShouldBe(setter.Thread.ManagedThreadId);

            await reads.ReleaseAsync();

            // Run A's outcome is fixed; from here no token is consulted until B4's compare.
            var verdict = await _host.Logs.WaitForAsync(VerdictEventId, userId);
            verdict.Message.ShouldContain(nameof(SessionVerdict.UserMissing));

            newerSetsRead.Release();

            await _host.Logs.WaitForAsync(DiscardedAsSupersededEventId, userId);
            await runA.WaitAsync(RealTimeBound);
            (await CompletionOf(setter)).ShouldBeNull("The newer set threw.");

            SignOutsFor(userId).ShouldBeEmpty("Run A's late UserMissing signed the newer state out.");
            circuit.State.ShouldBeSameAs(newer);
            circuit.Notifications.Select(observed => observed.State).ShouldBe([overdue, newer]);

            // The discard read no clock: the only in-lock read is the newer set's.
            var inLockRead = _host.TimeProvider.RecordedReads.ShouldHaveSingleItem();
            inLockRead.ManagedThreadId.ShouldBe(setter.Thread.ManagedThreadId);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();

            if (setter is not null)
            {
                await CompletionOf(setter);
            }
        }
    }

    [Fact]
    public async Task Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun()
    {
        var email = Email("discarded-superseded");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = StateOf(await CreatePrincipalAsync(email, now - Interval, now - Interval));

        // Validated now, so its run, run B, waits for a due time the case never reaches.
        var newer = StateOf(await CreatePrincipalAsync(email, now, now));
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);

        // No subscriber: the newer set delivers while the holder holds the lock.
        var circuit = OpenCircuit(observe: false);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var go = new Gate();
        Task? recordedByTheHolder = null;
        TestThread? holder = null;

        try
        {
            var runA = circuit.Set(overdue);
            await reads.WaitForCallAsync(1);
            await DeleteUserAsync(email);

            holder = ProviderLockProbe.StartThread(() =>
            {
                circuit.Lock.Enter();

                try
                {
                    entered.TrySetResult();
                    go.WaitOrThrow("The holder was not signalled within the bound.");

                    // Re-enters the lock; its after-lock steps run here, before the lock is let go.
                    circuit.Provider.SetAuthenticationState(newer);

                    // B11's first way: run A cannot enter the lock yet.
                    var recorded = circuit.Provider.CurrentRun;
                    circuit.Capture(recorded);
                    Volatile.Write(ref recordedByTheHolder, recorded);
                }
                finally
                {
                    circuit.Lock.Exit();
                }
            });

            await entered.Task.WaitAsync(RealTimeBound);
            await reads.ReleaseAsync();

            var verdict = await _host.Logs.WaitForAsync(VerdictEventId, userId);
            verdict.Message.ShouldContain(nameof(SessionVerdict.UserMissing));

            go.Open();

            await _host.Logs.WaitForAsync(DiscardedAsSupersededEventId, userId);
            await runA.WaitAsync(RealTimeBound);
            (await CompletionOf(holder)).ShouldBeNull("The holder's set threw.");

            var runB = Volatile.Read(ref recordedByTheHolder).ShouldNotBeNull();

            // B11's second way: every writer whose store could land later has completed.
            circuit.Provider.CurrentRun.ShouldBeSameAs(runB, "The superseded discard stored into CurrentRun.");
            runB.IsCompleted.ShouldBeFalse();
            SignOutsFor(userId).ShouldBeEmpty();
            circuit.State.ShouldBeSameAs(newer);
            NoUnexpectedStateFailures();
        }
        finally
        {
            go.Open();
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();

            if (holder is not null)
            {
                await CompletionOf(holder);
            }
        }
    }

    [Fact]
    public async Task Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing()
    {
        var email = Email("disposed-discard");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = StateOf(await CreatePrincipalAsync(email, now - Interval, now - Interval));
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: false);
        var circuit = OpenCircuit();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var go = new Gate();
        TestThread? holder = null;

        try
        {
            var runA = circuit.Set(overdue);
            await reads.WaitForCallAsync(1);
            await DeleteUserAsync(email);

            holder = ProviderLockProbe.StartThread(() =>
            {
                circuit.Lock.Enter();

                try
                {
                    entered.TrySetResult();
                    go.WaitOrThrow("The holder was not signalled within the bound.");

                    // Re-enters the lock through Dispose.
                    circuit.DisposeScope();
                }
                finally
                {
                    circuit.Lock.Exit();
                }
            });

            await entered.Task.WaitAsync(RealTimeBound);
            await reads.ReleaseAsync();

            var verdict = await _host.Logs.WaitForAsync(VerdictEventId, userId);
            verdict.Message.ShouldContain(nameof(SessionVerdict.UserMissing));

            go.Open();

            await _host.Logs.WaitForAsync(DiscardedAsDisposedEventId, userId);
            await runA.WaitAsync(RealTimeBound);
            (await CompletionOf(holder)).ShouldBeNull("The holder's disposal threw.");

            _host.Logs.WithEventId(DiscardedAsSupersededEventId).Where(log => Carries(log, userId)).ShouldBeEmpty();
            SignOutsFor(userId).ShouldBeEmpty("The provider published a verdict after its disposal.");
            circuit.Notifications.Select(observed => observed.State).ShouldBe([overdue], "A notification followed the disposal.");
            circuit.State.ShouldBeSameAs(overdue);
            circuit.Provider.CurrentRun.ShouldBeSameAs(runA, "Dispose or the discarded verdict stored into CurrentRun.");
            NoUnexpectedStateFailures();
        }
        finally
        {
            go.Open();
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();

            if (holder is not null)
            {
                await CompletionOf(holder);
            }
        }
    }

    [Fact]
    public async Task Provider_WhenALateValidResultArrivesAfterTheDeadline_ShouldStaySignedOut()
    {
        var email = Email("late-valid");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var checkStart = validatedAt + Interval;
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(signedIn);
            reads.SnapshotAndHold();

            AdvanceTo(checkStart);
            var read = await reads.WaitForCallAsync(1);

            AdvanceTo(checkStart + Deadline);

            var signedOut = await circuit.WaitForAsync(IsAnonymous, "anonymous");
            await run.WaitAsync(RealTimeBound);

            // The valid snapshot arrives now, after the deadline.
            await reads.ReleaseAsync();
            (await read.Completion.WaitAsync(RealTimeBound)).ShouldBeNull("Control: the late read must return its valid snapshot.");

            circuit.State.ShouldBeSameAs(signedOut.State, "The late Valid changed the state.");
            circuit.Notifications.Select(observed => observed.State).ShouldBe([signedIn, signedOut.State]);
            reads.CallCount.ShouldBe(1);
            SignOutsFor(userId).ShouldHaveSingleItem().Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenASupersededRunsReadReturnsValidAfterTheSupersede_ShouldEndThroughItsTokenAndScheduleNoCheck()
    {
        var email = Email("superseded-valid");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var first = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var checkStart = validatedAt + Interval;
        var later = checkStart + TimeSpan.FromSeconds(2);
        var circuit = OpenCircuit();

        try
        {
            var runA = circuit.Set(first);
            reads.SnapshotAndHold();

            AdvanceTo(checkStart);
            var readA = await reads.WaitForCallAsync(1);

            AdvanceTo(later);

            // Validated later than run A's check start, so run B falls due after A's would-be next check.
            var second = StateOf(await CreatePrincipalAsync(email, validatedAt, later));
            _ = circuit.Set(second);

            readA.Token.IsCancellationRequested.ShouldBeTrue("Control: the supersede must cancel run A's token.");

            await reads.ReleaseAsync();
            (await readA.Completion.WaitAsync(RealTimeBound)).ShouldBeNull("Control: A's read must return its valid snapshot.");
            await runA.WaitAsync(RealTimeBound);

            reads.Pass();

            // A's would-be next check, had its Valid been applied.
            AdvanceTo(checkStart + Interval);
            reads.CallCount.ShouldBe(1, "Run A scheduled another check after its superseded read returned Valid.");

            // Control: run B checks at its own due time.
            AdvanceTo(later + Interval);
            await reads.WaitForCallAsync(2);

            circuit.Notifications.Select(observed => observed.State).ShouldBe([first, second]);
            SignOutsFor(userId).ShouldBeEmpty();
            _host.Logs.WithEventId(DiscardedAsSupersededEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("Run A's superseded Valid reached B4.");
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenDisposedDuringACheck_ShouldCancelTheStoresTokenAndApplyNoVerdict()
    {
        var email = Email("disposed-during-check");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(signedIn);
            reads.Hang(observeToken: false);

            AdvanceTo(validatedAt + Interval);
            var read = await reads.WaitForCallAsync(1);
            read.Token.IsCancellationRequested.ShouldBeFalse("Control: the store's token must be live before the disposal.");

            circuit.DisposeScope();

            read.Token.IsCancellationRequested.ShouldBeTrue("Disposing the provider did not cancel the store's token.");

            await run.WaitAsync(RealTimeBound);

            circuit.State.ShouldBeSameAs(signedIn);
            circuit.Notifications.Select(observed => observed.State).ShouldBe([signedIn]);
            SignOutsFor(userId).ShouldBeEmpty();
            _host.Logs.WithEventId(DiscardedAsDisposedEventId).Where(log => Carries(log, userId)).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun()
    {
        var email = Email("after-dispose");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var before = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var after = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(before);
            run.IsCompleted.ShouldBeFalse("Control: the set before Dispose must start a run.");

            circuit.DisposeScope();
            await run.WaitAsync(RealTimeBound);

            var afterDispose = circuit.Set(after);

            circuit.State.ShouldBeSameAs(after, "The state set after Dispose was not stored.");
            circuit.Notifications.Select(observed => observed.State).ShouldBe([before, after]);
            afterDispose.IsCompleted.ShouldBeTrue("A set after Dispose started a run.");
            afterDispose.ShouldNotBeSameAs(run);

            AdvanceTo(validatedAt + Interval);
            _host.Reader.For(userId).CallCount.ShouldBe(0);
            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Theory]
    [InlineData("Supersede")]
    [InlineData("Dispose")]
    public async Task Provider_WhenSupersededOrDisposed_ShouldEndTheRunWithoutAnErrorLog(string ending)
    {
        var email = Email("quiet-end-" + ending);
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var signedIn = StateOf(await CreatePrincipalAsync(email, validatedAt, validatedAt));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(signedIn);
            reads.Hang(observeToken: true);

            AdvanceTo(validatedAt + Interval);
            var read = await reads.WaitForCallAsync(1);

            if (ending == "Supersede")
            {
                _ = circuit.Set(AnonymousState());
            }
            else
            {
                circuit.DisposeScope();
            }

            await run.WaitAsync(RealTimeBound);
            await read.Completion.WaitAsync(RealTimeBound);

            run.Status.ShouldBe(TaskStatus.RanToCompletion);

            // The run's own records come from the provider or the verdict service, and carry the user.
            var categories = new[]
            {
                typeof(RevalidatingIdentityAuthenticationStateProvider).FullName,
                typeof(SessionVerdictService).FullName,
            };
            _host.Logs.Records
                .Where(log => log.Level >= LogLevel.Error && (categories.Contains(log.Category) || Carries(log, userId)))
                .ShouldBeEmpty($"The run's {ending} wrote an error record.");
            SignOutsFor(userId).ShouldBeEmpty();
            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenTheStateTaskIsPendingAtTheSet_ShouldPublishAnonymousAtOnceWithoutAReadOrARun()
    {
        var email = Email("pending");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();

        // Overdue, so a run that waited for the task would read the store as soon as it completed.
        var principal = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var pending = new TaskCompletionSource<AuthenticationState>();
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(pending.Task);

            var state = circuit.State;
            state.ShouldNotBeSameAs(pending.Task, "The pending task was published as given.");
            state.IsCompletedSuccessfully.ShouldBeTrue("The provider did not publish a completed state at once.");
            IsAnonymous(state).ShouldBeTrue();
            run.IsCompleted.ShouldBeTrue("A run started for a pending state task.");

            circuit.Notifications.ShouldHaveSingleItem().State.ShouldBeSameAs(state);

            var signedOut = _host.Logs.WithEventId(SignedOutEventId).ShouldHaveSingleItem();
            signedOut.Level.ShouldBe(LogLevel.Information);
            signedOut.Message.ShouldContain(nameof(SessionVerdict.PrincipalUnreadable));

            pending.SetResult(new AuthenticationState(principal));

            _host.Reader.For(userId).CallCount.ShouldBe(0);
            NoUnexpectedStateFailures();
        }
        finally
        {
            pending.TrySetResult(new AuthenticationState(principal));
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenAPendingStateTaskCompletesAfterItsLatestVerdictMoment_ShouldStayAnonymous()
    {
        var email = Email("pending-past-latest");
        var userId = await RecreateUserAsync(email);
        var validatedAt = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, validatedAt, validatedAt);
        var pending = new TaskCompletionSource<AuthenticationState>();
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(pending.Task);
            var anonymous = circuit.State;

            AdvanceTo(SessionTimes.LatestVerdictAt(validatedAt, _host.Options));
            pending.SetResult(new AuthenticationState(principal));

            circuit.State.ShouldBeSameAs(anonymous, "The completed task was applied.");
            IsAnonymous(circuit.State).ShouldBeTrue();
            circuit.Notifications.ShouldHaveSingleItem();
            circuit.Provider.CurrentRun.ShouldBeSameAs(run);
            run.IsCompleted.ShouldBeTrue();
            _host.Reader.For(userId).CallCount.ShouldBe(0);
            NoUnexpectedStateFailures();
        }
        finally
        {
            pending.TrySetResult(new AuthenticationState(principal));
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenAPendingStateTaskCompletesAfterTheCap_ShouldStayAnonymous()
    {
        var email = Email("pending-past-cap");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var cap = now + WholeSecondsBelowTheDeadline();
        var principal = await CreatePrincipalAsync(email, cap - Lifetime, now);
        var pending = new TaskCompletionSource<AuthenticationState>();
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(pending.Task);
            var anonymous = circuit.State;

            AdvanceTo(cap);
            pending.SetResult(new AuthenticationState(principal));

            circuit.State.ShouldBeSameAs(anonymous, "The completed task was applied.");
            IsAnonymous(circuit.State).ShouldBeTrue();
            circuit.Notifications.ShouldHaveSingleItem();
            circuit.Provider.CurrentRun.ShouldBeSameAs(run);
            run.IsCompleted.ShouldBeTrue();
            _host.Reader.For(userId).CallCount.ShouldBe(0);
            NoUnexpectedStateFailures();
        }
        finally
        {
            pending.TrySetResult(new AuthenticationState(principal));
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenAPendingStateTaskIsSupersededBeforeItCompletes_ShouldKeepTheNewerStateWhenItCompletes()
    {
        var email = Email("pending-superseded");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();

        // Overdue, so a run that waited for the pending task would read at once when it completed.
        var late = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var newer = StateOf(await CreatePrincipalAsync(email, now, now));
        var reads = _host.Reader.For(userId);
        var pending = new TaskCompletionSource<AuthenticationState>();
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(pending.Task);
            var anonymous = circuit.State;

            _ = circuit.Set(newer);
            pending.SetResult(new AuthenticationState(late));

            circuit.State.ShouldBeSameAs(newer, "The pending task's late completion replaced the newer state.");
            circuit.Notifications.Select(observed => observed.State).ShouldBe([anonymous, newer]);
            reads.CallCount.ShouldBe(0, "The pending task's late completion led to a read.");

            AdvanceTo(now + Interval);

            // The newer state's run alone reads, at its own due time.
            await reads.WaitForCallAsync(1);
            reads.CallCount.ShouldBe(1);
            NoUnexpectedStateFailures();
        }
        finally
        {
            pending.TrySetResult(new AuthenticationState(late));
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenDisposedWhileAStateTaskIsPending_ShouldApplyNothingWhenItCompletes()
    {
        var email = Email("pending-disposed");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var pending = new TaskCompletionSource<AuthenticationState>();
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(pending.Task);
            var anonymous = circuit.State;

            circuit.DisposeScope();
            pending.SetResult(new AuthenticationState(principal));

            circuit.State.ShouldBeSameAs(anonymous, "The completed task was applied after the disposal.");
            circuit.Notifications.ShouldHaveSingleItem();
            circuit.Provider.CurrentRun.ShouldBeSameAs(run);
            run.IsCompleted.ShouldBeTrue();
            _host.Reader.For(userId).CallCount.ShouldBe(0);
            NoUnexpectedStateFailures();
        }
        finally
        {
            pending.TrySetResult(new AuthenticationState(principal));
            await circuit.EndAsync();
        }
    }

    [Theory]
    [InlineData("Faulted")]
    [InlineData("Cancelled")]
    public async Task Provider_WhenTheStateTaskIsFaultedOrCancelledAtTheSet_ShouldPublishAnonymousAndLogTheError(string outcome)
    {
        var failure = new InvalidOperationException("The authentication state could not be built.");
        var given = outcome == "Faulted"
            ? Task.FromException<AuthenticationState>(failure)
            : Task.FromCanceled<AuthenticationState>(new CancellationToken(canceled: true));
        var circuit = OpenCircuit();

        try
        {
            var run = circuit.Set(given);

            var state = circuit.State;
            state.ShouldNotBeSameAs(given, $"The {outcome} task was published as given.");
            state.IsCompletedSuccessfully.ShouldBeTrue();
            IsAnonymous(state).ShouldBeTrue();
            run.IsCompleted.ShouldBeTrue($"A run started for a {outcome} state task.");
            circuit.Notifications.ShouldHaveSingleItem().State.ShouldBeSameAs(state);

            var record = _host.Logs.WithEventId(StateFailedEventId).ShouldHaveSingleItem();
            record.Level.ShouldBe(LogLevel.Error);

            if (outcome == "Faulted")
            {
                record.Message.ShouldContain("StateTaskFaulted");
                record.Exception.ShouldBeSameAs(failure);
            }
            else
            {
                record.Message.ShouldContain("StateTaskCanceled");
                record.Exception.ShouldNotBeNull().ShouldBeAssignableTo<OperationCanceledException>();
            }
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task ProviderLogs_ShouldCarryTheUserIdAndNeverTheEmail()
    {
        var email = Email("logs");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();

        // Validated now, so the run the set starts still waits for its due time when the set
        // captures it.
        var signedIn = StateOf(await CreatePrincipalAsync(email, now, now));
        var circuit = OpenCircuit();

        try
        {
            await RevokeAsync(email, userId, "StampChange");

            _ = circuit.Set(signedIn);

            AdvanceTo(now + Interval);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");
            await _host.Logs.WaitForAsync(SignedOutEventId, userId);

            var categories = new[]
            {
                typeof(RevalidatingIdentityAuthenticationStateProvider).FullName,
                typeof(SessionVerdictService).FullName,
            };
            var records = _host.Logs.Records.Where(record => categories.Contains(record.Category)).ToList();

            records.ShouldContain(
                record => record.EventId.Id == SignedOutEventId && Carries(record, userId),
                "No 3202 record carries the user id.");

            foreach (var record in records)
            {
                record.Message.ShouldNotContain(email, Case.Insensitive);
                (record.Exception?.Message ?? string.Empty).ShouldNotContain(email, Case.Insensitive);
            }

            NoUnexpectedStateFailures();
        }
        finally
        {
            await circuit.EndAsync();
        }
    }

    private static string Email(string name) => EmailPrefix + name + EmailDomain;

    private static bool Carries(CapturedLog record, Guid userId)
        => record.Message.Contains(userId.ToString(), StringComparison.OrdinalIgnoreCase);

    private static Task<AuthenticationState> StateOf(ClaimsPrincipal principal)
        => Task.FromResult(new AuthenticationState(principal));

    private static Task<AuthenticationState> AnonymousState()
        => StateOf(new ClaimsPrincipal(new ClaimsIdentity()));

    /// <summary>A completed state whose principal is not authenticated.</summary>
    private static bool IsAnonymous(Task<AuthenticationState> state)
        => state.IsCompletedSuccessfully && state.Result.User.Identity?.IsAuthenticated != true;

    private static bool IsAnonymous(Observed observed) => IsAnonymous(observed.State);

    private static TimeSpan WholeSecondsOf(TimeSpan span) => TimeSpan.FromSeconds(Math.Floor(span.TotalSeconds));

    /// <summary>
    /// Awaits a test thread within the real-time bound, and returns what its action threw, or
    /// <see langword="null"/>.
    /// </summary>
    private static async Task<Exception?> CompletionOf(TestThread thread)
    {
        await Task.WhenAny(thread.Completion, Task.Delay(RealTimeBound));

        thread.Completion.IsCompleted.ShouldBeTrue($"Thread {thread.Thread.ManagedThreadId} did not finish within the bound.");

        return thread.Completion.Exception?.InnerExceptions.Single();
    }

    /// <summary>
    /// Lets the write whose in-lock clock read <paramref name="blocked"/> holds go on, and returns once
    /// that writer has left the provider's lock: the write's decision is made and its fields are
    /// written, so a later clock advance cannot change it.
    /// </summary>
    private static async Task LetTheWriteThroughAsync(Circuit circuit, BlockedClockRead blocked)
    {
        await blocked.Entered.WaitAsync(RealTimeBound);
        blocked.Release();
        circuit.WaitForTheLock();
    }

    /// <summary>
    /// The hung-check cases: the principal is due at the set, so its check starts there, at T, with
    /// <c>ApplyBefore = T + deadline</c>; the same principal is set again at a third and at two thirds
    /// of the deadline, each after the previous generation's read has arrived.
    /// </summary>
    private async Task SetRepeatedlyDuringACheckAsync(bool cooperative)
    {
        var third = WholeSecondsOf(Deadline / 3);
        third.ShouldBeGreaterThan(TimeSpan.Zero, ConditionNotMet);
        (third + third).ShouldBeLessThan(Deadline - OneSecond, ConditionNotMet);

        var email = Email(cooperative ? "repeated-cooperative" : "repeated-hung");
        var userId = await RecreateUserAsync(email);
        var checkStart = _host.Clock.GetUtcNow();
        var principal = await CreatePrincipalAsync(email, checkStart - Interval, checkStart - Interval);
        var reads = _host.Reader.For(userId);
        reads.Hang(observeToken: cooperative);
        var circuit = OpenCircuit();

        try
        {
            _ = circuit.Set(StateOf(principal));
            var first = await reads.WaitForCallAsync(1);

            AdvanceTo(checkStart + third);
            _ = circuit.Set(StateOf(principal));
            var second = await reads.WaitForCallAsync(2);

            first.Token.IsCancellationRequested.ShouldBeTrue("The supersede did not cancel the first read's token.");

            if (cooperative)
            {
                (await first.Completion.WaitAsync(RealTimeBound)).ShouldNotBeNull()
                    .ShouldBeAssignableTo<OperationCanceledException>("The first read did not end at its supersede.");
            }

            AdvanceTo(checkStart + third + third);
            _ = circuit.Set(StateOf(principal));
            var last = await reads.WaitForCallAsync(3);

            second.Token.IsCancellationRequested.ShouldBeTrue("The supersede did not cancel the second read's token.");

            if (cooperative)
            {
                (await second.Completion.WaitAsync(RealTimeBound)).ShouldNotBeNull()
                    .ShouldBeAssignableTo<OperationCanceledException>("The second read did not end at its supersede.");
            }

            AdvanceTo(checkStart + Deadline - OneSecond);

            last.Token.IsCancellationRequested.ShouldBeFalse("The last check stopped waiting before the first check's deadline.");
            IsAnonymous(circuit.State).ShouldBeFalse();

            AdvanceTo(checkStart + Deadline);

            await circuit.WaitForAsync(IsAnonymous, "anonymous");

            var record = await _host.Logs.WaitForAsync(SignedOutEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));
            reads.CallCount.ShouldBe(3);

            foreach (var read in reads.Reads)
            {
                read.Token.IsCancellationRequested.ShouldBeTrue($"Read {read.Number}'s token was not cancelled.");

                if (cooperative)
                {
                    // None outstanding: each has ended.
                    await read.Completion.WaitAsync(RealTimeBound);
                }
            }

            NoUnexpectedStateFailures();
        }
        finally
        {
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    private Circuit OpenCircuit(bool observe = true) => new(_host.Factory.Services, observe);

    /// <summary>
    /// A provider outside the container, for a case that needs other options or another log than the
    /// host's; its store, claim types and clock are the host's. The caller disposes it.
    /// </summary>
    private RevalidatingIdentityAuthenticationStateProvider CreateProvider(
        EnvanexSessionOptions options,
        ILoggerFactory loggers)
    {
        var services = _host.Factory.Services;
        var sessionOptions = Options.Create(options);
        var verdicts = new SessionVerdictService(
            services.GetRequiredService<IServiceScopeFactory>(),
            services.GetRequiredService<IOptions<IdentityOptions>>(),
            sessionOptions,
            _host.TimeProvider,
            loggers.CreateLogger<SessionVerdictService>());

        return new RevalidatingIdentityAuthenticationStateProvider(
            verdicts,
            sessionOptions,
            _host.TimeProvider,
            loggers.CreateLogger<RevalidatingIdentityAuthenticationStateProvider>());
    }

    private Task<ClaimsPrincipal> CreatePrincipalAsync(string email, DateTimeOffset startedAt, DateTimeOffset validatedAt)
        => SessionPrincipalFactory.CreateAsync(_host.Factory.Services, email, startedAt, validatedAt);

    /// <summary>The claims factory's principal, with no session times.</summary>
    private async Task<ClaimsPrincipal> CreatePrincipalWithoutSessionTimesAsync(string email)
    {
        using var scope = _host.Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var claimsPrincipalFactory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<EnvanexUser>>();
        var user = (await userManager.FindByEmailAsync(email)).ShouldNotBeNull();

        return await claimsPrincipalFactory.CreateAsync(user);
    }

    /// <summary>
    /// <c>k</c>: a whole number of seconds, at least one and below <c>ValidationDeadline</c>, about a
    /// third of it. Its condition is <c>ValidationDeadline &gt;= 2 s</c>.
    /// </summary>
    private TimeSpan WholeSecondsBelowTheDeadline()
    {
        Deadline.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(2), ConditionNotMet);

        var span = TimeSpan.FromSeconds(Math.Max(1, Math.Floor(Deadline.TotalSeconds / 3)));

        span.ShouldBeLessThan(Deadline, ConditionNotMet);

        return span;
    }

    private void AdvanceTo(DateTimeOffset instant)
    {
        var span = instant - _host.Clock.GetUtcNow();

        span.ShouldBeGreaterThanOrEqualTo(TimeSpan.Zero, "The clock only moves forward.");

        if (span > TimeSpan.Zero)
        {
            _host.Clock.Advance(span);
        }
    }

    private void AdvanceToTheNextWholeSecond()
    {
        var now = _host.Clock.GetUtcNow();
        var floored = SessionTimes.FloorToSecond(now);

        if (floored != now)
        {
            _host.Clock.Advance(floored + OneSecond - now);
        }
    }

    private IReadOnlyList<CapturedLog> SignOutsFor(Guid userId)
        => [.. _host.Logs.WithEventId(SignedOutEventId).Where(record => Carries(record, userId))];

    private void NoUnexpectedStateFailures()
        => _host.Logs.WithEventId(StateFailedEventId).ShouldBeEmpty("The provider logged an Error 3201 this case does not expect.");

    private async Task RevokeAsync(string email, Guid userId, string revocation)
    {
        switch (revocation)
        {
            case "StampChange":
                await WithUserAsync(email, async (userManager, user) =>
                    (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());
                break;

            case "RoleRemoval":
                {
                    var stampBefore = await ReadStampAsync(userId);

                    await WithUserAsync(email, async (userManager, user) =>
                        (await userManager.RemoveFromRoleAsync(user, EnvanexRoles.Viewer)).Succeeded.ShouldBeTrue());

                    (await ReadStampAsync(userId)).ShouldBe(
                        stampBefore,
                        "The role removal moved the security stamp, so this case no longer shows a role change the stamp misses.");
                    break;
                }

            case "RoleAddition":
                await IdentitySeeder.EnsureRoleAsync(_host.Factory.Services, EnvanexRoles.Administrator);
                await WithUserAsync(email, async (userManager, user) =>
                    (await userManager.AddToRoleAsync(user, EnvanexRoles.Administrator)).Succeeded.ShouldBeTrue());
                break;

            case "Deletion":
                await DeleteUserAsync(email);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(revocation), revocation, "Not a revocation this test knows.");
        }
    }

    private Task DeleteUserAsync(string email)
        => WithUserAsync(email, async (userManager, user) =>
            (await userManager.DeleteAsync(user)).Succeeded.ShouldBeTrue());

    /// <summary>
    /// A fresh user of this class, in <see cref="EnvanexRoles.Viewer"/>: any user left at the email is
    /// deleted first, so no state from an earlier run of the case survives.
    /// </summary>
    private async Task<Guid> RecreateUserAsync(string email)
    {
        var services = _host.Factory.Services;

        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);

        using (var scope = services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

            if (await userManager.FindByEmailAsync(email) is { } existing)
            {
                (await userManager.DeleteAsync(existing)).Succeeded.ShouldBeTrue();
            }
        }

        var userId = await IdentitySeeder.CreateUserAsync(services, email, Password);
        await IdentitySeeder.EnsureUserInRoleAsync(services, email, EnvanexRoles.Viewer);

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

    /// <summary>A state a subscriber was given, with what it saw when it was given it.</summary>
    private sealed record Observed(Task<AuthenticationState> State, bool LockHeld, int ThreadId);

    /// <summary>
    /// A log that cannot be written, as a full disk or a full event log makes one. It keeps the event ids
    /// of the records that it refused, in their order.
    /// </summary>
    private sealed class FailingLog : ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<int> _refused = new();

        public IEnumerable<int> Refused => _refused;

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            _refused.Enqueue(eventId.Id);

            throw new IOException("The log is full.");
        }

        public void Dispose()
        {
        }
    }

    /// <summary>
    /// A one-shot signal a dedicated thread waits on with the real-time bound.
    /// </summary>
    private sealed class Gate
    {
        private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Open() => _opened.TrySetResult();

        public void WaitOrThrow(string message)
        {
            if (!_opened.Task.Wait(RealTimeBound))
            {
                throw new TimeoutException(message);
            }
        }
    }

    /// <summary>
    /// A provider from a scope of its own, the runs its sets started, and what a recording subscriber
    /// saw. The subscriber records and never asserts.
    /// </summary>
    private sealed class Circuit
    {
        private readonly IServiceScope _scope;
        private readonly Lock _gate = new();
        private readonly List<Task> _runs = [];
        private readonly List<Observed> _notifications = [];
        private readonly List<(Func<Observed, bool> Match, TaskCompletionSource<Observed> Found)> _waiters = [];

        public Circuit(IServiceProvider services, bool observe)
        {
            _scope = services.CreateScope();
            Provider = _scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()
                .ShouldBeOfType<RevalidatingIdentityAuthenticationStateProvider>();
            Lock = ProviderLockProbe.FindLock(Provider);

            if (observe)
            {
                Provider.AuthenticationStateChanged += OnChanged;
            }
        }

        public RevalidatingIdentityAuthenticationStateProvider Provider { get; }

        public Lock Lock { get; }

        /// <summary>The current state, as <c>GetAuthenticationStateAsync</c> returns it.</summary>
        public Task<AuthenticationState> State => Provider.GetAuthenticationStateAsync();

        public IReadOnlyList<Observed> Notifications
        {
            get
            {
                lock (_gate)
                {
                    return [.. _notifications];
                }
            }
        }

        /// <summary>
        /// Sets <paramref name="state"/> and captures <c>CurrentRun</c> right after the set, on the
        /// thread that made it (the run-await rule).
        /// </summary>
        public Task Set(Task<AuthenticationState> state)
        {
            Provider.SetAuthenticationState(state);

            var run = Provider.CurrentRun;
            Capture(run);

            return run;
        }

        public void Capture(Task run)
        {
            lock (_gate)
            {
                _runs.Add(run);
            }
        }

        /// <summary>Disposes the scope, and with it the provider. Idempotent.</summary>
        public void DisposeScope() => _scope.Dispose();

        /// <summary>Blocks until no other thread holds the provider's lock.</summary>
        public void WaitForTheLock()
        {
            Lock.TryEnter(RealTimeBound).ShouldBeTrue("The writer did not leave the provider's lock within the bound.");
            Lock.Exit();
        }

        public async Task<Observed> WaitForAsync(Func<Observed, bool> match, string what)
        {
            Task<Observed> found;

            lock (_gate)
            {
                var existing = _notifications.FirstOrDefault(match);

                if (existing is not null)
                {
                    return existing;
                }

                var waiter = new TaskCompletionSource<Observed>(TaskCreationOptions.RunContinuationsAsynchronously);
                _waiters.Add((match, waiter));
                found = waiter.Task;
            }

            try
            {
                return await found.WaitAsync(RealTimeBound);
            }
            catch (TimeoutException exception)
            {
                throw new TimeoutException($"No {what} notification within {RealTimeBound.TotalSeconds} s.", exception);
            }
        }

        /// <summary>
        /// The run-await rule: disposes the scope, then awaits every captured run within the bound.
        /// </summary>
        public async Task EndAsync()
        {
            DisposeScope();

            Task[] runs;

            lock (_gate)
            {
                runs = [.. _runs];
            }

            await Task.WhenAll(runs).WaitAsync(RealTimeBound);
        }

        private void OnChanged(Task<AuthenticationState> state)
        {
            var observed = new Observed(state, Lock.IsHeldByCurrentThread, Environment.CurrentManagedThreadId);
            List<TaskCompletionSource<Observed>> satisfied = [];

            lock (_gate)
            {
                _notifications.Add(observed);

                foreach (var waiter in _waiters.Where(waiter => waiter.Match(observed)).ToList())
                {
                    _waiters.Remove(waiter);
                    satisfied.Add(waiter.Found);
                }
            }

            foreach (var found in satisfied)
            {
                found.TrySetResult(observed);
            }
        }
    }
}
