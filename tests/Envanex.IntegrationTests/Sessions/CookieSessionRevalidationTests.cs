using System.Net;
using System.Net.Http.Json;
using Envanex.Application.Authentication;
using Envanex.Application.Authentication.Commands;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Envanex.Web.Components.Pages;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// The cookie's session check on the shared session host: when a cookie is read against the store,
/// what it is renewed with, when it is rejected and how, what the store is handed, and what is
/// logged.
/// </summary>
/// <remarks>
/// Every instant comes from the host's clock and every span from the host's options; the clock only
/// moves forward, by whole seconds. Every request accepted with a signed-in principal goes to
/// <see cref="StaticAssetPath"/>, which renders no component: there, acceptance is a renewing
/// <c>Set-Cookie</c> on a due request, and a 200 with no clearing <c>Set-Cookie</c> and no
/// Information 3101 on a request that is not due. A request that is rejected may go to a page. The
/// two re-execution cases, which must render a page for an accepted principal, run on session hosts
/// of their own, whose clocks nothing advances after the render.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class CookieSessionRevalidationTests : IAsyncLifetime
{
    private const string Password = "Envanex-Session-Parola-1";
    private const string WrongPassword = "Envanex-Yanlis-Parola-9";
    private const string EmailPrefix = "cookie-session-";
    private const string EmailDomain = "@envanex.test";

    private const string StaticAssetPath = "/favicon.png";
    private const string PagePath = "/";
    private const string ErrorPagePath = "/Error";
    private const string ThrowingPath = "/session-test/throw";
    private const string UnmatchedPagePath = "/session-test/no-such-page";
    private const string NotFoundPageMarker = "id=\"not-found-message\"";
    private const string ErrorPageMarker = "id=\"error-message\"";

    private const int DeadlineExceededEventId = 3001;
    private const int StoreFailedEventId = 3002;
    private const int RejectedEventId = 3101;

    private const string ConditionNotMet =
        "The pinned Auth:Session values do not meet this case's condition (PR 7a plan, Phase 2, keep-alive); "
        + "the plan asks for a stop-and-report, not a new schedule.";

    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public CookieSessionRevalidationTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private static string ClassUserEmail => Email("class-user");

    private EnvanexSessionOptions SessionOptions => _host.Options;

    /// <summary><c>RevalidationInterval + 1 s</c>.</summary>
    private TimeSpan PastTheInterval => SessionOptions.RevalidationInterval + OneSecond;

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void CookieOptions_ShouldUseTheHostsTimeProvider()
    {
        var services = _host.Factory.Services;
        var registered = services.GetRequiredService<TimeProvider>();

        registered.ShouldBeSameAs(_host.TimeProvider, "Control: the session host must register its own clock.");

        var options = services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(EnvanexAuthenticationSchemes.Cookie);

        options.TimeProvider.ShouldBeSameAs(
            registered,
            "The cookie scheme reads another clock than the session check, so expiry and renewal drift from the verdict.");
    }

    [Fact]
    public async Task Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie()
    {
        var userId = await EnsureClassUserAsync(_host.Factory.Services);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, ClassUserEmail, Password);
        var reads = _host.Reader.For(userId);

        // Right after the sign-in, then one second before the cookie falls due.
        foreach (var advance in new[] { TimeSpan.Zero, SessionOptions.RevalidationInterval - OneSecond })
        {
            AdvanceBy(advance);

            using var response = await client.GetAsync(StaticAssetPath);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            CookieAuthHelper.GetAuthCookieHeaders(response).ShouldBeEmpty(
                "A request before the interval elapsed renewed or cleared the auth cookie.");
        }

        reads.CallCount.ShouldBe(0, "A request before the interval elapsed read the store.");
        RejectionsFor(userId).ShouldBeEmpty();
    }

    [Fact]
    public async Task Cookie_OnceDue_ShouldReadOnceAndRenewWithTheCheckStartAsValidatedAt()
    {
        var userId = await EnsureClassUserAsync(_host.Factory.Services);
        var signedInAt = _host.Clock.GetUtcNow();
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, ClassUserEmail, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(PastTheInterval);
        var checkStart = _host.Clock.GetUtcNow();

        using var response = await client.GetAsync(StaticAssetPath);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        reads.CallCount.ShouldBe(1);

        var ticket = CookieAuthHelper.ReadAuthTicket(_host.Factory, response);

        SessionTimes.TryRead(ticket.Principal, out var times).ShouldBeTrue("The renewed cookie carries no readable session times.");
        times.StartedAt.ShouldBe(signedInAt, "The renewal moved the session's start, and with it the cap.");
        times.ValidatedAt.ShouldBe(SessionTimes.FloorToSecond(checkStart));

        // The renewal slides the idle timeout from the renewing request.
        ticket.Properties.IssuedUtc.ShouldBe(checkStart);
        ticket.Properties.ExpiresUtc.ShouldBe(checkStart + SessionOptions.IdleTimeout);
    }

    [Theory]
    [InlineData("StampChange", nameof(SessionVerdict.StampChanged))]
    [InlineData("RoleRemoval", nameof(SessionVerdict.RolesChanged))]
    [InlineData("RoleAddition", nameof(SessionVerdict.RolesChanged))]
    [InlineData("Deletion", nameof(SessionVerdict.UserMissing))]
    public async Task Cookie_AfterARevocation_ShouldRedirectToLoginAndClearTheCookieAtTheNextDueRequest(
        string revocation, string expectedVerdict)
    {
        var email = Email("revocation-" + revocation);
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);

        await RevokeAsync(email, userId, revocation);
        _host.Clock.Advance(PastTheInterval);

        using var response = await client.GetAsync(PagePath);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
        AsksForTheNotice(response).ShouldBeTrue("The login page will not say why it comes.");
        ClearsTheAuthCookie(response).ShouldBeTrue("The rejected cookie was not cleared.");
        _host.Reader.For(userId).CallCount.ShouldBe(1);

        var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain(expectedVerdict);
    }

    [Fact]
    public async Task Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid()
    {
        // A user of its own: Identity stamps the lockout for fifteen real minutes, so no other case
        // may meet it.
        var email = Email("lockout");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);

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
                $"Control: {attempts} wrong passwords must lock the user out, or the acceptance below proves nothing."));

        _host.Clock.Advance(PastTheInterval);

        using var response = await client.GetAsync(StaticAssetPath);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        RenewsTheAuthCookie(response).ShouldBeTrue("A lockout from failed sign-ins ended the cookie session.");
        _host.Reader.For(userId).CallCount.ShouldBe(1, "Control: the request was due, so the check read the store.");
        RejectionsFor(userId).ShouldBeEmpty();
    }

    [Fact]
    public async Task Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore()
    {
        var interval = SessionOptions.RevalidationInterval;

        // So that cap - 1 s falls after the last renewal, at cap - interval + 1 s.
        interval.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(3), ConditionNotMet);

        var email = Email("at-cap");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);
        var cap = signedInAt + SessionOptions.AbsoluteLifetime;

        // The last renewal at cap - interval + 1 s, so the cookie is next due at cap + 1 s: neither
        // request below is due, and only the per-request local check can tell them apart.
        var keepAlive = await KeepAliveAsync(client, reads, signedInAt, SessionOptions.AbsoluteLifetime - interval + OneSecond);
        _host.Clock.GetUtcNow().ShouldBe(cap - interval + OneSecond);

        AdvanceTo(cap - OneSecond);

        using (var beforeTheCap = await client.GetAsync(StaticAssetPath))
        {
            beforeTheCap.StatusCode.ShouldBe(HttpStatusCode.OK);
            ClearsTheAuthCookie(beforeTheCap).ShouldBeFalse("The cookie was rejected one second before the cap.");
        }

        RejectionsFor(userId).ShouldBeEmpty("The cookie was rejected one second before the cap.");
        reads.CallCount.ShouldBe(keepAlive, "A request that was not due read the store.");

        AdvanceTo(cap);

        using var atTheCap = await client.GetAsync(StaticAssetPath);

        atTheCap.StatusCode.ShouldBe(HttpStatusCode.OK);
        ClearsTheAuthCookie(atTheCap).ShouldBeTrue("The cookie was accepted at the cap.");

        var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
        record.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));
        reads.CallCount.ShouldBe(keepAlive, "The request at the cap read the store.");
    }

    [Fact]
    public async Task Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored()
    {
        var email = Email("idle");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        var cookie = await CookieAuthHelper.SignInForAuthCookieAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);
        var idleTimeout = SessionOptions.IdleTimeout;

        // Control: one second inside the idle timeout the same cookie is still alive, and due.
        AdvanceTo(signedInAt + idleTimeout - OneSecond);

        using (var client = CookieAuthHelper.CreateClientWithAuthCookie(_host.Factory, cookie))
        using (var alive = await client.GetAsync(StaticAssetPath))
        {
            alive.StatusCode.ShouldBe(HttpStatusCode.OK);
            RenewsTheAuthCookie(alive).ShouldBeTrue("Control: the cookie must still be accepted inside its idle timeout.");
        }

        reads.CallCount.ShouldBe(1);

        // The original cookie, one second past its idle expiry: the renewal above went to a
        // response this client never replays.
        AdvanceTo(signedInAt + idleTimeout + OneSecond);

        using var idleClient = CookieAuthHelper.CreateClientWithAuthCookie(_host.Factory, cookie);
        using var response = await idleClient.GetAsync(PagePath);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
        AsksForTheNotice(response).ShouldBeTrue("The login page will not say why it comes.");
        reads.CallCount.ShouldBe(1, "An idled-out cookie reached the session check.");
        RejectionsFor(userId).ShouldBeEmpty("An idled-out cookie reached the session check.");
    }

    [Fact]
    public async Task Cookie_WhenTheStoreHangs_ShouldBeRejectedAtTheDeadline()
    {
        var email = Email("hang");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(PastTheInterval);
        reads.Hang(observeToken: false);

        try
        {
            var sending = client.GetAsync(PagePath);
            await reads.WaitForCallAsync(1);

            _host.Clock.Advance(SessionOptions.ValidationDeadline);

            using var response = await sending.WaitAsync(RealTimeBound);

            response.StatusCode.ShouldBe(HttpStatusCode.Found);
            CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
            ClearsTheAuthCookie(response).ShouldBeTrue("The cookie whose check missed its deadline was not cleared.");

            var warning = await _host.Logs.WaitForAsync(DeadlineExceededEventId, userId);
            warning.Level.ShouldBe(LogLevel.Warning);

            var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task Cookie_WhenTheCheckIsDue_ShouldHandTheStoreATokenCancelledAtTheDeadline()
    {
        var email = Email("token");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(PastTheInterval);
        reads.Hang(observeToken: false);

        try
        {
            var sending = client.GetAsync(StaticAssetPath);
            var read = await reads.WaitForCallAsync(1);

            read.Token.CanBeCanceled.ShouldBeTrue("The store was handed a token nothing can cancel.");
            read.Token.IsCancellationRequested.ShouldBeFalse();

            _host.Clock.Advance(SessionOptions.ValidationDeadline - OneSecond);
            read.Token.IsCancellationRequested.ShouldBeFalse("The store's token was cancelled before the deadline.");

            _host.Clock.Advance(OneSecond);
            read.Token.IsCancellationRequested.ShouldBeTrue("The store's token was not cancelled at the deadline.");

            using var response = await sending.WaitAsync(RealTimeBound);

            ClearsTheAuthCookie(response).ShouldBeTrue("The cookie whose check missed its deadline was not cleared.");
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task Cookie_WhenTheStoreThrows_ShouldRejectTheSessionAndStillServeTheErrorPage()
    {
        var email = Email("store-throws");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var cookie = await CookieAuthHelper.SignInForAuthCookieAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);
        var injected = new InvalidOperationException("Injected store failure.");

        _host.Clock.Advance(PastTheInterval);
        reads.Throw(injected);

        using (var client = CookieAuthHelper.CreateClientWithAuthCookie(_host.Factory, cookie))
        using (var page = await client.GetAsync(PagePath))
        {
            page.StatusCode.ShouldBe(HttpStatusCode.Found);
            CookieAuthHelper.GetRedirectPath(page).ShouldBe(CookieAuthHelper.LoginPath);
            ClearsTheAuthCookie(page).ShouldBeTrue("The cookie whose check failed was not cleared.");
        }

        var error = await _host.Logs.WaitForAsync(StoreFailedEventId, userId);
        error.Level.ShouldBe(LogLevel.Error);
        error.Exception.ShouldBeSameAs(injected);

        var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
        record.Message.ShouldContain(nameof(SessionVerdict.StoreFailed));

        // The old cookie is still due and the store still throws: the failure is a verdict, so the
        // error page still serves rather than the request ending in a bare 500.
        using var errorClient = CookieAuthHelper.CreateClientWithAuthCookie(_host.Factory, cookie);
        using var errorPage = await errorClient.GetAsync(ErrorPagePath);

        errorPage.StatusCode.ShouldBe(HttpStatusCode.OK);
        reads.CallCount.ShouldBe(2, "Control: the error page's request must have been due and have met the throwing store.");
    }

    [Fact]
    public async Task Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession()
    {
        var email = Email("aborted");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var cookie = await CookieAuthHelper.SignInForAuthCookieAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(PastTheInterval);
        reads.Hang(observeToken: true);

        using var client = CookieAuthHelper.CreateClientWithAuthCookie(_host.Factory, cookie);
        using var cancellation = new CancellationTokenSource();

        try
        {
            var sending = client.GetAsync(StaticAssetPath, cancellation.Token);
            var read = await reads.WaitForCallAsync(1);

            read.Token.IsCancellationRequested.ShouldBeFalse("Control: the store's token must be live before the abort.");

            await cancellation.CancelAsync();

            var exception = await Record.ExceptionAsync(() => sending.WaitAsync(RealTimeBound));
            exception.ShouldNotBeNull("The client's request did not end cancelled.");
            exception.ShouldBeAssignableTo<OperationCanceledException>("The client's request did not end cancelled.");

            // The read honours its token, so it ends only once the request's abort has reached it.
            var outcome = await read.Completion.WaitAsync(RealTimeBound);

            read.Token.IsCancellationRequested.ShouldBeTrue("The request's abort did not reach the store's token.");
            outcome.ShouldNotBeNull("The read ended otherwise than on its cancelled token.");
            outcome.ShouldBeAssignableTo<OperationCanceledException>("The read ended otherwise than on its cancelled token.");

            // An aborted request is not a verdict: nothing rejects the session or reports the store.
            // Checked once the read has ended; a cancelled client has no response to await the
            // server's pipeline through.
            RejectionsFor(userId).ShouldBeEmpty("The aborted request rejected the session.");
            _host.Logs.WithEventId(StoreFailedEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("The aborted request was reported as a store failure.");
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal()
    {
        var services = _host.Factory.Services;
        var userId = await EnsureClassUserAsync(services);
        var reads = _host.Reader.For(userId);

        // Validated one interval ago, in whole seconds: due now, and well inside its cap.
        var now = _host.Clock.GetUtcNow();
        var validatedAt = SessionTimes.FloorToSecond(now - SessionOptions.RevalidationInterval);
        var principal = await SessionPrincipalFactory.CreateAsync(services, ClassUserEmail, validatedAt, validatedAt);

        // The real cookie scheme and its named options. Every events instance the scheme's
        // AddCookie callback assigns has the same method as its OnValidatePrincipal, so the call
        // below reaches the scheme's session check.
        var scheme = (await services.GetRequiredService<IAuthenticationSchemeProvider>()
            .GetSchemeAsync(EnvanexAuthenticationSchemes.Cookie))
            .ShouldNotBeNull("Control: the host must register the cookie scheme.");
        var options = services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(EnvanexAuthenticationSchemes.Cookie);

        using var scope = services.CreateScope();
        using var abort = new CancellationTokenSource();

        // No HTTP request: the context carries what this path reads, the request's services and
        // its abort token, and the ticket carries the principal.
        var httpContext = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            RequestAborted = abort.Token,
        };
        var context = new CookieValidatePrincipalContext(
            httpContext,
            scheme,
            options,
            new AuthenticationTicket(principal, scheme.Name));
        var builtWith = context.Principal;

        reads.Hang(observeToken: true);

        try
        {
            var validating = options.Events.ValidatePrincipal(context);
            var read = await reads.WaitForCallAsync(1);

            await abort.CancelAsync();

            // Every check below follows the event's own task, so whatever this path logs has been
            // logged by then.
            var exception = await Record.ExceptionAsync(() => validating.WaitAsync(RealTimeBound));

            exception.ShouldNotBeNull("The event did not end with the request's cancellation.");
            exception.ShouldBeAssignableTo<OperationCanceledException>("The event did not end with the request's cancellation.");
            read.Token.IsCancellationRequested.ShouldBeTrue("The request's abort did not reach the store's token.");
            RejectionsFor(userId).ShouldBeEmpty("The aborted check rejected the session.");
            _host.Logs.WithEventId(StoreFailedEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("The aborted check was reported as a store failure.");
            context.Principal.ShouldNotBeNull("The aborted check rejected the principal.");
            context.Principal.ShouldBeSameAs(builtWith, "The aborted check replaced the principal.");
            context.ShouldRenew.ShouldBeFalse("The aborted check asked for the cookie to be renewed.");
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce()
    {
        var userId = await EnsureClassUserAsync(_host.Factory.Services);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, ClassUserEmail, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(PastTheInterval);

        using (var first = await client.GetAsync(StaticAssetPath))
        {
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
            RenewsTheAuthCookie(first).ShouldBeTrue("The first due request did not renew the cookie.");
        }

        // The cookie container replays the renewed cookie, which is not due again for an interval.
        for (var request = 0; request < 3; request++)
        {
            _host.Clock.Advance(OneSecond);

            using var next = await client.GetAsync(StaticAssetPath);

            next.StatusCode.ShouldBe(HttpStatusCode.OK);
            ClearsTheAuthCookie(next).ShouldBeFalse();
        }

        reads.CallCount.ShouldBe(1, "A request carrying the renewed cookie read the store again.");
        RejectionsFor(userId).ShouldBeEmpty();
    }

    [Fact]
    public async Task Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore()
    {
        const int parallelRequests = 4;

        var userId = await EnsureClassUserAsync(_host.Factory.Services);
        var cookie = await CookieAuthHelper.SignInForAuthCookieAsync(_host.Factory, ClassUserEmail, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(PastTheInterval);
        reads.SnapshotAndHold();

        var clients = new List<HttpClient>();
        var responses = new List<HttpResponseMessage>();

        try
        {
            for (var index = 0; index < parallelRequests; index++)
            {
                clients.Add(CookieAuthHelper.CreateClientWithAuthCookie(_host.Factory, cookie));
            }

            var sending = clients.Select(client => client.GetAsync(StaticAssetPath)).ToList();

            // Every read is held, so call 4 arriving proves four reads in flight at once.
            await reads.WaitForCallAsync(parallelRequests);
            reads.Reads.ShouldAllBe(read => !read.Completion.IsCompleted, "A read ended before the release.");

            await reads.ReleaseAsync();

            responses.AddRange(await Task.WhenAll(sending).WaitAsync(RealTimeBound));

            foreach (var response in responses)
            {
                response.StatusCode.ShouldBe(HttpStatusCode.OK);
                RenewsTheAuthCookie(response).ShouldBeTrue("A parallel due request did not renew its own response.");
            }

            reads.CallCount.ShouldBe(parallelRequests);
        }
        finally
        {
            await reads.ReleaseAsync();

            foreach (var response in responses)
            {
                response.Dispose();
            }

            foreach (var client in clients)
            {
                client.Dispose();
            }
        }
    }

    [Fact]
    public async Task Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass()
    {
        // A host of its own: the re-executed page renders for an accepted principal, and nothing
        // advances this host's clock after the render.
        await using var host = await SessionTestHost.StartAsync(_fixture.ConnectionString);
        var userId = await EnsureClassUserAsync(host.Factory.Services);
        using var client = await CookieAuthHelper.SignInAsync(host.Factory, ClassUserEmail, Password);

        host.Clock.Advance(host.Options.RevalidationInterval + OneSecond);

        using var response = await client.GetAsync(UnmatchedPagePath);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain(NotFoundPageMarker);
        host.Reader.For(userId).CallCount.ShouldBe(2, "One read per authentication pass: the request's and its re-execution's.");
    }

    [Fact]
    public async Task Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass()
    {
        // A host of its own, as for the status-code pages: /Error renders for an accepted principal.
        await using var host = await SessionTestHost.StartAsync(_fixture.ConnectionString);
        var userId = await EnsureClassUserAsync(host.Factory.Services);
        using var client = await CookieAuthHelper.SignInAsync(host.Factory, ClassUserEmail, Password);

        host.Clock.Advance(host.Options.RevalidationInterval + OneSecond);

        using var response = await client.GetAsync(ThrowingPath);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync()).ShouldContain(ErrorPageMarker);
        host.Reader.For(userId).CallCount.ShouldBe(2, "One read per authentication pass: the request's and its re-execution's.");
    }

    [Fact]
    public async Task Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater()
    {
        var email = Email("stamp-after-read");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);
        var interval = SessionOptions.RevalidationInterval;

        _host.Clock.Advance(interval);
        var checkStart = _host.Clock.GetUtcNow();
        reads.SnapshotAndHold();

        try
        {
            var sending = client.GetAsync(StaticAssetPath);
            await reads.WaitForCallAsync(1);

            // The read has its snapshot; the revocation lands after it and before the verdict.
            _host.Clock.Advance(OneSecond);
            await WithUserAsync(email, async (userManager, user) =>
                (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());
            AdvanceTo(checkStart + SessionOptions.ValidationDeadline - OneSecond);

            await reads.ReleaseAsync();

            using var response = await sending.WaitAsync(RealTimeBound);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            var ticket = CookieAuthHelper.ReadAuthTicket(_host.Factory, response);

            SessionTimes.TryRead(ticket.Principal, out var times).ShouldBeTrue("The renewed cookie carries no readable session times.");
            times.ValidatedAt.ShouldBe(checkStart, "The renewal stamped a validation later than the read that produced it.");
            times.StartedAt.ShouldBe(signedInAt);
        }
        finally
        {
            await reads.ReleaseAsync();
        }

        reads.Pass();

        AdvanceTo(checkStart + interval - OneSecond);

        using (var notDue = await client.GetAsync(StaticAssetPath))
        {
            notDue.StatusCode.ShouldBe(HttpStatusCode.OK);
            ClearsTheAuthCookie(notDue).ShouldBeFalse("The cookie was rejected before it fell due again.");
        }

        reads.CallCount.ShouldBe(1, "A request before the renewed cookie fell due read the store.");
        RejectionsFor(userId).ShouldBeEmpty("The cookie was rejected before it fell due again.");

        AdvanceTo(checkStart + interval);

        using var due = await client.GetAsync(StaticAssetPath);

        ClearsTheAuthCookie(due).ShouldBeTrue("The stamp change was not caught one interval after the check's start.");
        reads.CallCount.ShouldBe(2);

        var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
        record.Message.ShouldContain(nameof(SessionVerdict.StampChanged));
    }

    [Fact]
    public async Task Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject()
    {
        var untilTheCap = WholeSecondsBelowTheDeadline();
        var email = Email("spans-cap");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);
        var interval = SessionOptions.RevalidationInterval;
        var cap = signedInAt + SessionOptions.AbsoluteLifetime;

        // The last renewal at cap - k - interval, so the request at cap - k is due and finds the
        // cookie alive.
        var keepAlive = await KeepAliveAsync(client, reads, signedInAt, SessionOptions.AbsoluteLifetime - interval - untilTheCap);
        _host.Clock.GetUtcNow().ShouldBe(cap - untilTheCap - interval);

        AdvanceTo(cap - untilTheCap);
        reads.Hang(observeToken: false);

        try
        {
            var sending = client.GetAsync(PagePath);

            // The due request's own read, the call after the keep-alive's.
            var read = await reads.WaitForCallAsync(keepAlive + 1);
            read.Token.IsCancellationRequested.ShouldBeFalse("Control: the store's token must be live before the cap.");

            AdvanceTo(cap);

            using var response = await sending.WaitAsync(RealTimeBound);

            response.StatusCode.ShouldBe(HttpStatusCode.Found);
            CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
            ClearsTheAuthCookie(response).ShouldBeTrue("The cookie whose check spanned the cap was not cleared.");
            read.Token.IsCancellationRequested.ShouldBeTrue("The store's token was not cancelled at the cap.");

            var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));
        }
        finally
        {
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession()
    {
        var untilTheCap = WholeSecondsBelowTheDeadline();
        var email = Email("valid-at-cap");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);
        var interval = SessionOptions.RevalidationInterval;
        var cap = signedInAt + SessionOptions.AbsoluteLifetime;

        var keepAlive = await KeepAliveAsync(client, reads, signedInAt, SessionOptions.AbsoluteLifetime - interval - untilTheCap);
        _host.Clock.GetUtcNow().ShouldBe(cap - untilTheCap - interval);

        AdvanceTo(cap - untilTheCap);
        reads.SnapshotAndHold();

        try
        {
            var sending = client.GetAsync(PagePath);

            // Armed only once the due request's own read has its snapshot, so that the advance
            // cannot fall on the validator's first clock read.
            await reads.WaitForCallAsync(keepAlive + 1);
            _host.TimeProvider.AdvanceOnNextRead(cap - _host.Clock.GetUtcNow());

            await reads.ReleaseAsync();

            using var response = await sending.WaitAsync(RealTimeBound);

            _host.Clock.GetUtcNow().ShouldBe(cap, "Control: the armed advance to the cap was not taken.");
            response.StatusCode.ShouldBe(HttpStatusCode.Found);
            CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
            ClearsTheAuthCookie(response).ShouldBeTrue("A Valid applied at the cap was accepted.");

            var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
            record.Message.ShouldContain(nameof(SessionVerdict.LifetimeExceeded));

            // No deadline fired, so the check that made the read decided Valid, and the
            // validator's application-time read refused it.
            _host.Logs.WithEventId(DeadlineExceededEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("The check stopped at its deadline, so the branch under test did not run.");
            reads.CallCount.ShouldBe(keepAlive + 1);
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
        }
    }

    [Fact]
    public async Task Cookie_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldRejectTheSessionWithDeadlineExceeded()
    {
        var interval = SessionOptions.RevalidationInterval;
        var deadline = SessionOptions.ValidationDeadline;

        // So that the check's ApplyBefore, t0 + deadline, falls before the cap.
        (interval + deadline).ShouldBeLessThan(SessionOptions.AbsoluteLifetime, ConditionNotMet);

        var email = Email("valid-at-deadline");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        var signedInAt = _host.Clock.GetUtcNow();
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);
        var reads = _host.Reader.For(userId);

        _host.Clock.Advance(interval);
        var checkStart = _host.Clock.GetUtcNow();
        var applyBefore = checkStart + deadline;

        checkStart.ShouldBe(signedInAt + interval);
        applyBefore.ShouldBeLessThan(signedInAt + SessionOptions.AbsoluteLifetime);

        reads.SnapshotAndHold();

        try
        {
            var sending = client.GetAsync(PagePath);

            // Armed only once the request's read has its snapshot, so that behaviour 4's
            // application-time read is the one that takes it.
            await reads.WaitForCallAsync(1);
            _host.TimeProvider.AdvanceOnNextRead(applyBefore - _host.Clock.GetUtcNow());

            await reads.ReleaseAsync();

            using var response = await sending.WaitAsync(RealTimeBound);

            _host.Clock.GetUtcNow().ShouldBe(applyBefore, "Control: the armed advance to the deadline was not taken.");
            response.StatusCode.ShouldBe(HttpStatusCode.Found);
            CookieAuthHelper.GetRedirectPath(response).ShouldBe(CookieAuthHelper.LoginPath);
            ClearsTheAuthCookie(response).ShouldBeTrue("A Valid applied at the deadline was accepted.");

            var record = await _host.Logs.WaitForAsync(RejectedEventId, userId);
            record.Level.ShouldBe(LogLevel.Information);
            record.Message.ShouldContain(nameof(SessionVerdict.DeadlineExceeded));

            // No deadline fired, so the check that made read 1 decided Valid, and the validator's
            // application-time read refused it.
            _host.Logs.WithEventId(DeadlineExceededEventId).Where(log => Carries(log, userId))
                .ShouldBeEmpty("The check stopped at its deadline, so the branch under test did not run.");
            reads.CallCount.ShouldBe(1);
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
        }
    }

    [Theory]
    [InlineData("POST", "/_blazor/negotiate?negotiateVersion=1")]
    [InlineData("GET", "/_blazor?id=00000000000000000000000000000000")]
    public async Task BlazorHubRequest_WithARevokedSessionPastTheInterval_ShouldReachTheHubAnonymous(string method, string path)
    {
        var email = Email("hub");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());
        _host.Clock.Advance(PastTheInterval);

        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Found, $"{method} {path} was redirected to the login page.");
        response.Headers.Location.ShouldBeNull();
        ClearsTheAuthCookie(response).ShouldBeTrue("The hub request's revoked cookie was not cleared.");
        _host.Reader.For(userId).CallCount.ShouldBeGreaterThan(0, "The hub request's cookie never reached the session check.");
    }

    [Fact]
    public async Task StaticAssetRequest_WithARevokedSessionPastTheInterval_ShouldServeTheAssetAndClearTheCookie()
    {
        var email = Email("static-asset");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());
        _host.Clock.Advance(PastTheInterval);

        using var response = await client.GetAsync(StaticAssetPath);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ClearsTheAuthCookie(response).ShouldBeTrue("The asset request's revoked cookie was not cleared.");
        _host.Reader.For(userId).CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task CookieLogs_ShouldCarryTheUserIdAndNeverTheEmail()
    {
        var email = Email("logs");
        var userId = await RecreateUserAsync(email, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_host.Factory, email, Password);

        await WithUserAsync(email, async (userManager, user) =>
            (await userManager.UpdateSecurityStampAsync(user)).Succeeded.ShouldBeTrue());
        _host.Clock.Advance(PastTheInterval);

        using (var response = await client.GetAsync(PagePath))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Found);
        }

        await _host.Logs.WaitForAsync(RejectedEventId, userId);

        var categories = new[] { typeof(SessionCookieValidator).FullName, typeof(SessionVerdictService).FullName };
        var records = _host.Logs.Records.Where(record => categories.Contains(record.Category)).ToList();

        records.ShouldContain(
            record => record.EventId.Id == RejectedEventId && Carries(record, userId),
            "No 3101 record carries the user id.");

        foreach (var record in records)
        {
            record.Message.ShouldNotContain(email, Case.Insensitive);
            (record.Exception?.Message ?? string.Empty).ShouldNotContain(email, Case.Insensitive);
        }
    }

    private static string Email(string name) => EmailPrefix + name + EmailDomain;

    private static bool Carries(CapturedLog record, Guid userId)
        => record.Message.Contains(userId.ToString(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Exactly one auth <c>Set-Cookie</c>, carrying a value.</summary>
    private static bool RenewsTheAuthCookie(HttpResponseMessage response)
    {
        var headers = CookieAuthHelper.GetAuthCookieHeaders(response);

        return headers.Count == 1 && !IsClearing(headers[0]);
    }

    /// <summary>An auth <c>Set-Cookie</c> with an empty value: the cookie's deletion.</summary>
    private static bool ClearsTheAuthCookie(HttpResponseMessage response)
        => CookieAuthHelper.GetAuthCookieHeaders(response).Any(IsClearing);

    /// <summary>A redirect to the login page that has it say that a session has ended.</summary>
    private static bool AsksForTheNotice(HttpResponseMessage response)
        => response.Headers.Location?.OriginalString.EndsWith($"&{Login.NoticeParameter}={Login.SessionEndedNotice}", StringComparison.Ordinal) == true;

    private static bool IsClearing(string setCookieHeader)
    {
        var valueStart = CookieAuthHelper.AuthCookieName.Length + 1;
        var valueEnd = setCookieHeader.IndexOf(';', valueStart);

        return (valueEnd < 0 ? setCookieHeader.Length : valueEnd) == valueStart;
    }

    private static long WholeSeconds(TimeSpan span)
    {
        (span.Ticks % TimeSpan.TicksPerSecond).ShouldBe(0, $"{span} is not a whole number of seconds; the keep-alive assumes it is.");

        return span.Ticks / TimeSpan.TicksPerSecond;
    }

    /// <summary>
    /// The class's own user, in <see cref="EnvanexRoles.Viewer"/>, created if another class's reset
    /// deleted it.
    /// </summary>
    private static async Task<Guid> EnsureClassUserAsync(IServiceProvider services)
    {
        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);
        var userId = await IdentitySeeder.EnsureUserAsync(services, ClassUserEmail, Password);
        await IdentitySeeder.EnsureUserInRoleAsync(services, ClassUserEmail, EnvanexRoles.Viewer);

        return userId;
    }

    /// <summary>
    /// The keep-alive: requests after the sign-in at <paramref name="signedInAt"/>, each due and each
    /// finding the cookie alive, ending with a last renewal at <c>signedInAt + span</c>. It sends
    /// <c>n = ⌊span / RevalidationInterval⌋</c> requests to <see cref="StaticAssetPath"/>, whose
    /// gaps differ by at most one second and sum to <paramref name="span"/>, so every gap is at
    /// least the interval; its condition is <c>n &gt;= 1</c> and a longest gap of at most
    /// <c>IdleTimeout - 1 s</c>. Each request is asserted by its renewing <c>Set-Cookie</c>.
    /// </summary>
    /// <returns><c>n</c>, the reads the keep-alive made for the user.</returns>
    private async Task<int> KeepAliveAsync(HttpClient client, UserReadControl reads, DateTimeOffset signedInAt, TimeSpan span)
    {
        var intervalSeconds = WholeSeconds(SessionOptions.RevalidationInterval);
        var idleSeconds = WholeSeconds(SessionOptions.IdleTimeout);
        WholeSeconds(SessionOptions.AbsoluteLifetime);
        WholeSeconds(SessionOptions.ValidationDeadline);
        var spanSeconds = WholeSeconds(span);

        var count = spanSeconds / intervalSeconds;
        count.ShouldBeGreaterThanOrEqualTo(1, ConditionNotMet);

        var shortGap = spanSeconds / count;
        var longGaps = spanSeconds % count;
        var longestGap = longGaps > 0 ? shortGap + 1 : shortGap;
        longestGap.ShouldBeLessThanOrEqualTo(idleSeconds - 1, ConditionNotMet);

        _host.Clock.GetUtcNow().ShouldBe(signedInAt, "The keep-alive must start at the sign-in instant.");
        var readsBefore = reads.CallCount;

        for (var index = 0L; index < count; index++)
        {
            _host.Clock.Advance(TimeSpan.FromSeconds(index < longGaps ? shortGap + 1 : shortGap));

            using var response = await client.GetAsync(StaticAssetPath);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            RenewsTheAuthCookie(response).ShouldBeTrue(
                $"Keep-alive request {index + 1} of {count} did not renew the cookie.");
        }

        _host.Clock.GetUtcNow().ShouldBe(signedInAt + span);
        reads.CallCount.ShouldBe(readsBefore + (int)count, "Each keep-alive request is due and reads the store once.");

        return (int)count;
    }

    /// <summary>
    /// <c>k</c>: a whole number of seconds, at least one and below <c>ValidationDeadline</c>, about a
    /// third of it. Its condition is <c>ValidationDeadline &gt;= 2 s</c>.
    /// </summary>
    private TimeSpan WholeSecondsBelowTheDeadline()
    {
        var deadline = SessionOptions.ValidationDeadline;

        deadline.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(2), ConditionNotMet);

        var span = TimeSpan.FromSeconds(Math.Max(1, Math.Floor(deadline.TotalSeconds / 3)));

        span.ShouldBeLessThan(deadline, ConditionNotMet);

        return span;
    }

    private void AdvanceBy(TimeSpan span)
    {
        span.ShouldBeGreaterThanOrEqualTo(TimeSpan.Zero, "The clock only moves forward.");

        if (span > TimeSpan.Zero)
        {
            _host.Clock.Advance(span);
        }
    }

    private void AdvanceTo(DateTimeOffset instant) => AdvanceBy(instant - _host.Clock.GetUtcNow());

    private IReadOnlyList<CapturedLog> RejectionsFor(Guid userId)
        => [.. _host.Logs.WithEventId(RejectedEventId).Where(record => Carries(record, userId))];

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
                await WithUserAsync(email, async (userManager, user) =>
                    (await userManager.DeleteAsync(user)).Succeeded.ShouldBeTrue());
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(revocation), revocation, "Not a revocation this test knows.");
        }
    }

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
