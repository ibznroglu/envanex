## Slicing rationale

1. (a) before (b). Cookie revalidation must exist before data sits behind the cookie (ADR 0008:195-200,
   roadmap :175); (b)'s Products grid puts it there. The circuit verdict, deadline, late-result rule and
   anchored clock (AR-C5, C6, K1, K2) must exist before any circuit, so none runs on main with the K1
   overwrite. (b)'s login-card states (session ended, demo) and demo badge build on (a).
2. (b) before (c). Limiter limits and exemptions need (b)'s request profile (R2 L2, R3 U10); CSP
   acceptance needs (b)'s flows (U9); the collation is chosen in (b) before (c) creates the database
   (topic-3 record §2); #16's evidence needs the final package graph (decision 1), so it runs in (c),
   after the shells decision and the last package change.
3. Host facts (L1 address form, HSTS, ICU, CSP delivery, WebSockets per tier, key-ring path) exist only
   on the restricted deploy; verifying them is (c)'s named steps before the public opening.
Verdict: the candidate fits; only items move (next section). The phase rule shapes plans, not slices:
(b) and (c) each need two consecutive plans inside their slice.
U1 with S2. (a) adds no interactive component; (b) adds the first, on the Products page (visual decision
5) under whichever U1 option is chosen, with the Playwright harness. In (a), CircuitSessionRevalidationTests
prove the verdict, deadline, token, late-result discard and the clock anchored to the principal's last
validation, through the calls the hub makes on start, reconnect and resume (AR-C6), on a fake clock;
CookieSessionRevalidationTests prove /_blazor requests pass the cookie validator. (b)'s live tests must
show a revocation reaching an open circuit within RevalidationInterval + ValidationDeadline, also after a
dropped transport and after a reload or new tab, and the invoker denying after the flip. Not verifiable
before that component: that the hub makes those calls in this app, the visible flip, the reconnect UI,
the invoker in a live circuit, the transport on the target (C1.4).
Order change: roadmap :73-78 and R3's draft order put design and shell first. (a) goes first because of
(1); the visual design is decided (2026-11-07), only its implementation waits, and (a) needs none of it.

## Where the moved items go

Relative to the candidate's topic-based split. Everything else stays in its topic's slice.

| Item | Source | Candidate | Goes to | Why |
|---|---|---|---|---|
| Forwarded-headers trust, tripwire deletion | R2 L1 | (a) | (c) | The trust model rests on real-host evidence (T1:577-584); real-path verification is a restricted-deploy step (condition) |
| Global limiter partitions and exemptions | R2 L2 | (a) | (c) | Designed with L1 (framework) and sized on (b)'s request profile |
| 429 page/form class content | R2 L3 | (a) | (b) | It is the login card's state (framework) |
| 429 hub/asset class | R2 L3 | (a) | (c) | Decided with L2's exemptions |
| Error pipeline: API ProblemDetails, bodiless 4xx, `/status/{0}`, Turkish `/Error` | R2 E1, R3 U7 | (a) | (b) | One error-handling phase holds decision 3's criterion beside the pages it renders (roadmap :201) |
| Retry strategy, boot resilience | R2 E2, T1 H3 | (a) | (c) | Budget depends on the hosting candidate; ADR 0008:212-213 |
| Data Protection key ring | R2 S5 | (a) | (c) | Depends on OS and candidate |
| CSP | R2 H1 | (a) | (b) | Needs Radzen's facts (U10) and browser acceptance (U9) |
| Rotating an existing demo account's password | R2 D2 | (a) | (b), gated on OQ-1 | Depends on the password decision; ships with the one-click form |
| Demo seeder-against-seeder convergence | R2 D3 | (a) | (c) | The framework ties it to the restart model (T1 H9) |
| Live-circuit verification of S2 | R2 S2 | (a) | (b) | Needs the first interactive component and a browser |

The invoker (R3 U2) stays in (b), first among its grid phases (R3 framework: before the grid).

---

# Plan: PR 7 (a) — session and demo security

Branch `feat/pr7-session-security` from `main`. Suggested PR title:
`feat(auth): revalidate cookie and circuit sessions and drive the demo account lifecycle`.
Inputs: the eight files the brief names. Code facts below were read at HEAD `5a3c14c`.

## Goal

Close the code of the cookie blocker (roadmap :175) and the password-independent part of the demo
blocker (roadmap :174) before any data sits behind the cookie:

- One session verdict, shared by both paths: the user exists, its security stamp and its role set are
  unchanged, and the session is inside its absolute lifetime.
- The cookie enforces it on its own clock (`validated_at` claim); the circuit enforces it on a clock
  anchored to the principal's last validation, not to circuit start, so the bound holds across a
  reconnect and a new circuit.
- Each check runs under a deadline and a cancellation token, fails closed, and a late result is
  discarded.
- Decision 4's bound, as the record states it: a deletion, stamp change, role change or demo disable
  reaches every cookie request and every circuit within `RevalidationInterval + ValidationDeadline`.
  An issued access token stays valid to its expiry (at most 15 minutes): a limit, not revocation.
- Decision 1: a lockout from failed sign-ins ends no session, and tests say so.
- The demo account is the account carrying a marker claim. It is never locked out. `Demo:Enabled=false`
  deletes it, so both doors, its refresh tokens, its cookies and its circuits refuse it afterwards. A
  wrong `Demo:Email` can neither adopt nor delete another account.

## Non-goals

- No render mode, interactive component, invoker, Radzen setup, Playwright or login-card change ((b)).
- No forwarded headers, limiter change, key-ring persistence, retry strategy or deploy work ((c)).
- No change to roadmap rows :173, :205, :206, :209 or to the PR 7 paragraph :68-78: no deploy gate is
  loosened, #16's runtime verification included.
- No demo password rotation, one-click form, README text or change to the boot password guard
  (OQ-1). An existing demo account's password stays as it is today (DemoAccountSeeder.cs:113-116).
- No administrative disable and no sign-out everywhere (framework: they arrive with their feature).
- No schema change, no migration, no change to refresh-token rotation, JWT lifetimes or bearer
  validation. No `ReturnUrl`, no `WWW-Authenticate`.
- No new test project and no new package.

## Touches schema? (yes/no — db-reviewer required if yes)

No schema change and no migration, so the LF/BOM normalisation step does not apply. New production
queries: yes.

| Phase | Schema | Migration | Production queries | db-reviewer |
|---|---|---|---|---|
| 1 | no | no | **yes**: `SessionStateReader`, one `AsNoTracking` read of a user's stamp and role names | **required** |
| 2 | no | no | **yes**: a new recurring call path, Phase 1's read at most once per cookie per interval, on any cookie request (pages, assets, `/_blazor`) | **required** |
| 3 | no | no | no new query: the circuit's read moves from `UserManager` to Phase 1's reader, frequency unchanged | not required |
| 4 | no | no | **yes**: `GetUsersForClaimAsync` on `auth.AspNetUserClaims`; `DeleteAsync` cascading `auth.AspNetUserRoles`, `auth.AspNetUserClaims`, `auth.RefreshTokens`; `AddClaimAsync`, `SetLockoutEnabledAsync` writes | **required** |
| 5 | no | no | no | not required |

## ADR needed? (title, or "no")

Yes. Decision 1 puts the formal record in this, the session PR. Phase 5 creates the file with its
title only; the human writes it:
`docs/adr/0009-session-revalidation-and-the-demo-account-lifecycle.md`,
**"0009 — Session revalidation for the cookie and the circuit, and the demo account's lifecycle"**.

It must cover: why a custom `OnValidatePrincipal` and not `SecurityStampValidator` (AR-C1); the
shared verdict; the anchored clock and decision 4's bound with its exact wording; the per-path,
per-kind failure policy (AR-K2); how lockout, administrative lock (`LockoutEnd`), disable, deletion
and revoking open sessions differ (decision 1, R2 S4); demo identity by marker, disable by deletion,
lockout off; the accepted seeding race; the access-token limit; and the relation to ADR 0008's
public-password premise once OQ-1 is answered.

## Conditions carried from review

| Condition | Applied in (a) | Carried by |
|---|---|---|
| CanRead is checked on every read | (a) adds no operation. It keeps the state a check reads current within the bound (Phases 2, 3) | (b): the invoker evaluates `CanRead` on every call; tests anonymous, no role, after revalidation (framework) |
| Time bound across a reconnect and a new circuit | Phase 3: due time from the principal's `validated_at`; reconnect, new-circuit and bound tests. Phase 2: `/_blazor` requests pass the validator | (b): live-circuit tests |
| A late validation result is handled safely | Phase 3: generation check, two late-result tests. Phase 1: an abandoned read owns its scope, is read-only and is observed | (b): out-of-order `LoadData` results |
| Token and deadline are separate items, each tested | Phases 1, 2, 3: one token test and one deadline test per path | (b): the invoker's per-operation token and deadline (R3 q12) |
| Proxy trust with spoofed headers; real path in the restricted deploy | Not in scope | (c) |
| No deploy gate loosened, #16 included | Rows :173, :205, :206, :209 untouched; :174 stays open (Phase 5) | (c) |
| Visual decisions approve neither the demo's security nor hosting | The demo lifecycle follows R2 D1-D3's criteria, not the visual note; no one-click form here | (b): the one-click form after OQ-1, reviewed on its own terms; (c): hosting |

## The demo password: open decision for the human

The one-click offer (visual decision 3) decides nothing about publishing the password. ADR 0008
assumes a public password (:132-136), and roadmap :204 rests on it ("Its password is public, so
lockout protects nothing on it").

| Option | What it means | Consequences |
|---|---|---|
| P1. Publish it (README, REST use) | One-click posts it server-side; anyone can also type it or use it on `/api/auth/login` | ADR 0008 and :204's premise hold. REST demo access exists, bounded by `Viewer` and the limiter. A rotation needs a published change and should rotate the stamp and revoke families, or old clients stay signed in (R2 D2) |
| P2. Keep it secret (host configuration only) | One-click reads `Demo:Password` on the server; nothing publishes it; no REST demo | ADR 0008's premise changes. :204's justification changes: lockout would now guard a secret, but on a shared account whose email is public (appsettings.json:25) it lets anyone lock the one-click door for 15 minutes; brute force rests on the password policy and the login limiter. Rotation is a secret change only |
| P3. No password | One-click signs the marked account in with no credential check; no REST demo | `Demo:Password`, its boot guard (DemoAccountSeeder.cs:135-166) and ADR 0008's "never committed" text are superseded; the one-click door needs its own abuse control; D2's rotation question disappears |
| P4. Publish for REST only | UI uses one-click; README carries the password for API use | As P1 |

Planned here because it holds under every option: marker identity; refusal to adopt an unmarked
account; disable by deletion of marked accounts only; retiring a marked account left by a changed
`Demo:Email`; lockout off (the email is public and the account shared under every option); the
revalidation that makes disable effective.

Marked as depending on it, and not planned here: whether an enabled boot sets or rotates the
configured password on an existing account (roadmap :174's "must set the configured password"), and
whether rotation rotates the stamp and revokes families (R2 q14); the boot password guard's future;
the one-click mechanism ((b)); README and REST publication ((c)); the ADR 0008 premise and :204's
wording (ADR 0009, by the human).

## Pipeline and order

1. Plan review.
2. Phase 1: coder, human commit, code-reviewer, human commits the review, db-reviewer, tester. Then
   mutation step S1 (rows M1-M3).
3. Phase 2, the same cycle with db-reviewer. Then S2 (M4-M6).
4. Phase 3, the same cycle without db-reviewer. Then S3 (M7, M8).
5. Phase 4, the same cycle with db-reviewer. Then S4 (M9-M11).
6. Phase 5 (docs only, a separate docs commit), code-reviewer, tester.
7. Explainer, the human writes ADR 0009, then the PR-end sequence. `/security-review` is not skipped:
   `src/` changes.

Suggested commit subjects (the human commits):
- Phase 1: `feat(auth): add the shared session verdict and stamp session times at sign-in`
- Phase 2: `feat(auth): revalidate the cookie session on an interval with a deadline`
- Phase 3: `feat(auth): revalidate circuits on a clock anchored to the last validation`
- Phase 4: `feat(auth): identify the demo account by a marker, disable it by deletion, never lock it`
- Phase 5: `docs(roadmap): record the session and demo blockers' state after PR 7 (a)`

Every test phase needs Docker running (Testcontainers). Every full `dotnet test` records the
`Envanex.IntegrationTests.dll` summary time, roadmap :207's metric. This PR adds about 85 test
methods to `Envanex.IntegrationTests`, more cases through theories. If the median reaches 1 m, :207's
follow-up applies. That step is not part of this plan.

---

## Phase 1: Session times, options and the shared verdict

### Files

- `src/Envanex.Application/Abstractions/Authentication/ISessionStateReader.cs` — created.
- `src/Envanex.Application/Authentication/Models/SessionUserState.cs` — created.
- `src/Envanex.Infrastructure/Identity/SessionStateReader.cs` — created. One query on
  `EnvanexIdentityDbContext`: `Users.AsNoTracking()` filtered by `Id`, projecting `SecurityStamp` and
  the role names through `UserRoles` joined to `Roles`; `ct` reaches the terminal operator; no
  `UserManager`. db-reviewer checks the emitted SQL.
- `src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs` — modified:
  `services.AddScoped<ISessionStateReader, SessionStateReader>();` after `IIdentityService` (:59).
- `src/Envanex.Web/Authentication/EnvanexSessionOptions.cs` — created.
- `src/Envanex.Web/Authentication/EnvanexSessionOptionsGuard.cs` — created.
- `src/Envanex.Web/Authentication/EnvanexSessionClaimTypes.cs` — created.
- `src/Envanex.Web/Authentication/SessionTimes.cs` — created.
- `src/Envanex.Web/Authentication/SessionVerdict.cs` — created.
- `src/Envanex.Web/Authentication/SessionVerdictService.cs` — created.
- `src/Envanex.Web/Authentication/CookieSignInService.cs` — modified. Takes `TimeProvider`. After
  the claims factory (:78), applies `new SessionTimes(now, now)` before `SignInAsync` (:80). The
  comment at :76-77 names the session claims and `SessionVerdictService` as the comparer.
- `src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs` — modified. Binds `Auth:Session` to
  `EnvanexSessionOptions`, runs `EnvanexSessionOptionsGuard.ThrowIfInvalid` at registration, next to
  `CookieSecurePolicyResolver.Resolve` (:38-39), then calls
  `services.Configure<EnvanexSessionOptions>(...)` and `services.AddSingleton<SessionVerdictService>()`.
- `src/Envanex.Web/appsettings.json` — modified. Adds
  `"Auth": { "Session": { "RevalidationInterval": "00:30:00", "ValidationDeadline": "00:00:15", "IdleTimeout": "08:00:00", "AbsoluteLifetime": "12:00:00" } }`.
- `tests/Envanex.IntegrationTests/Fixtures/SessionTestHost.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/SessionReaderControl.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/ControllableSessionStateReader.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/SessionPrincipalFactory.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/SqlServerFixture.cs` — modified. `GetSessionHost()` creates
  the shared `SessionTestHost` on first use; `DisposeAsync` (:228-236) disposes it before the
  container.
- `tests/Envanex.IntegrationTests/Fixtures/CookieAuthHelper.cs` — modified: adds `ReadAuthTicket`.
- `tests/Envanex.IntegrationTests/DependencyInjectionTests.cs` — modified: one line in
  `AllRegisteredServices_ShouldResolve` (:62-86) for `ISessionStateReader`.
- The test classes below — created.

### Signatures

```csharp
// Application
namespace Envanex.Application.Abstractions.Authentication;
public interface ISessionStateReader
{
    // The user's current security stamp and role names, or null when no user has this id.
    Task<SessionUserState?> ReadAsync(Guid userId, CancellationToken ct);
}

namespace Envanex.Application.Authentication.Models;
public sealed record SessionUserState(string? SecurityStamp, IReadOnlyList<string> Roles);

// Infrastructure
namespace Envanex.Infrastructure.Identity;
internal sealed class SessionStateReader : ISessionStateReader
{
    public SessionStateReader(EnvanexIdentityDbContext context);
    public Task<SessionUserState?> ReadAsync(Guid userId, CancellationToken ct);
}

// Web
namespace Envanex.Web.Authentication;
public sealed class EnvanexSessionOptions
{
    public const string SectionName = "Auth:Session";
    public TimeSpan RevalidationInterval { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan ValidationDeadline { get; set; } = TimeSpan.FromSeconds(15);
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromHours(8);
    public TimeSpan AbsoluteLifetime { get; set; } = TimeSpan.FromHours(12);
}

internal static class EnvanexSessionOptionsGuard
{
    // Throws InvalidOperationException naming "Auth:Session:<Property>" when a value is not
    // positive, when ValidationDeadline >= RevalidationInterval, when RevalidationInterval >
    // IdleTimeout, or when IdleTimeout > AbsoluteLifetime.
    public static void ThrowIfInvalid(EnvanexSessionOptions options);
}

public static class EnvanexSessionClaimTypes
{
    public const string StartedAt = "envanex:session:started_at";
    public const string ValidatedAt = "envanex:session:validated_at";
}

internal readonly record struct SessionTimes(DateTimeOffset StartedAt, DateTimeOffset ValidatedAt)
{
    // True only for exactly one claim of each type, each a whole-second Unix time
    // (ClaimValueTypes.Integer64, invariant culture), with ValidatedAt >= StartedAt.
    public static bool TryRead(ClaimsPrincipal principal, out SessionTimes times);

    // A copy whose primary identity carries exactly one claim of each type with these values and
    // keeps its authentication type and its name and role claim types.
    public ClaimsPrincipal ApplyTo(ClaimsPrincipal principal);

    // min(ValidatedAt + RevalidationInterval, StartedAt + AbsoluteLifetime).
    public DateTimeOffset NextCheckAt(EnvanexSessionOptions options);

    // now >= StartedAt + AbsoluteLifetime.
    public bool HasOutlived(DateTimeOffset now, EnvanexSessionOptions options);
}

internal enum SessionVerdict
{
    Valid,
    PrincipalUnreadable,
    LifetimeExceeded,
    UserMissing,
    StampChanged,
    RolesChanged,
    DeadlineExceeded,
    StoreFailed,
}

internal sealed partial class SessionVerdictService
{
    public SessionVerdictService(
        IServiceScopeFactory scopeFactory,
        IOptions<IdentityOptions> identityOptions,
        IOptions<EnvanexSessionOptions> sessionOptions,
        TimeProvider timeProvider,
        ILogger<SessionVerdictService> logger);

    // No store access. PrincipalUnreadable, LifetimeExceeded, or Valid.
    public SessionVerdict CheckLocally(ClaimsPrincipal principal);

    // CheckLocally first; then the store, under ValidationDeadline. Throws OperationCanceledException
    // only when cancellationToken itself is cancelled; every other outcome is a verdict.
    public Task<SessionVerdict> EvaluateAsync(ClaimsPrincipal principal, CancellationToken cancellationToken);
}

public sealed class CookieSignInService
{
    public CookieSignInService(
        IIdentityService identityService,
        UserManager<EnvanexUser> userManager,
        IUserClaimsPrincipalFactory<EnvanexUser> claimsPrincipalFactory,
        TimeProvider timeProvider);
    // SignInAsync and SignOutAsync keep their signatures.
}
```

`SessionVerdictService` contract:

- `ThrowIfNull(principal)`, a caller bug (the null-versus-invalid rule).
- `PrincipalUnreadable`: not authenticated; no `UserIdClaimType` claim holding a `Guid`; no
  `SecurityStampClaimType` claim; or `SessionTimes.TryRead` is false. Claim types come from
  `IdentityOptions.ClaimsIdentity`, as the provider reads them today (provider :76).
- `LifetimeExceeded`: `HasOutlived(now)`. Neither local verdict reads the store.
- The read runs in its own async scope, and the scope belongs to the read: it is disposed when the
  read ends, even after the deadline has passed.
- Token: the reader gets a token cancelled at `ValidationDeadline`
  (`new CancellationTokenSource(deadline, timeProvider)`) or by `cancellationToken`, whichever
  comes first. The real store therefore stops its command at the deadline.
- Deadline: the wait ends at `ValidationDeadline` through
  `WaitAsync(deadline, timeProvider, cancellationToken)`, whether or not the reader honours its token.
  The result is `DeadlineExceeded`, logged as a Warning with EventId 3001.
- A reader exception other than the caller's cancellation gives `StoreFailed`, logged as an Error
  with EventId 3002 and the exception. A fault of an abandoned read is observed and changes no verdict.
- `null` state gives `UserMissing`. An ordinal stamp mismatch gives `StampChanged`. An ordinal
  role-set difference, in either direction, gives `RolesChanged`. Otherwise `Valid`. Lockout is not
  read (decision 1).
- Every non-`Valid` verdict that reached the store is logged at Information with EventId 3003.
- Logs carry the user id only.

### Tests to add

- `tests/Envanex.IntegrationTests/Sessions/EnvanexSessionOptionsGuardTests.cs` (no database):
  - `ThrowIfInvalid_WithTheShippedDefaults_ShouldNotThrow`
  - `ThrowIfInvalid_WithANonPositiveValue_ShouldThrowNamingTheKey` (Theory: each property, zero and negative)
  - `ThrowIfInvalid_WhenTheDeadlineIsNotShorterThanTheInterval_ShouldThrow`
  - `ThrowIfInvalid_WhenTheIntervalExceedsTheIdleTimeout_ShouldThrow`
  - `ThrowIfInvalid_WhenTheIdleTimeoutExceedsTheAbsoluteLifetime_ShouldThrow`
- `tests/Envanex.IntegrationTests/Sessions/SessionTimesTests.cs` (no database):
  - `ApplyTo_ThenTryRead_ShouldRoundTripToTheSecond`
  - `ApplyTo_OnAPrincipalThatAlreadyCarriesSessionTimes_ShouldLeaveExactlyOneClaimOfEachType`
  - `ApplyTo_ShouldKeepTheIdentitysAuthenticationTypeAndClaimTypes`
  - `TryRead_WhenAClaimIsMissingMalformedOrDuplicated_ShouldReturnFalse` (Theory)
  - `TryRead_WhenValidatedAtPrecedesStartedAt_ShouldReturnFalse`
  - `NextCheckAt_ShouldBeTheEarlierOfTheRevalidationAndTheAbsoluteLimit` (Theory, both orders)
- `tests/Envanex.IntegrationTests/Configuration/SessionAppSettingsTests.cs`:
  - `AppSettings_SessionSection_ShouldBindToTheCodeDefaults` (the JwtAppSettingsTests pattern)
  - `Host_WithAnInvalidSessionSetting_ShouldNotStart` (override
    `Auth:Session:ValidationDeadline=00:31:00`; an `InvalidOperationException` naming that key is in
    the exception chain, as in DemoAccountSeederTests.cs:167-194)
- `tests/Envanex.IntegrationTests/Identity/SessionStateReaderTests.cs`:
  - `ReadAsync_ForAUserInARole_ShouldReturnItsStampAndRoles`
  - `ReadAsync_ForAUserInNoRole_ShouldReturnAnEmptyRoleList`
  - `ReadAsync_ForAnUnknownId_ShouldReturnNull`
  - `ReadAsync_ShouldNotTrackTheUser`
  - `ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException`
- `tests/Envanex.IntegrationTests/Sessions/SessionVerdictServiceTests.cs` (shared session host):
  - `Host_ShouldResolveTheSessionVerdictServiceAsASingleton`
  - `EvaluateAsync_ForAFreshlySignedInPrincipal_ShouldBeValid` (control)
  - `EvaluateAsync_AfterTheSecurityStampChanges_ShouldBeStampChanged`
  - `EvaluateAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged` (asserts first that
    the stamp did not move: the case the old provider misses, R2 S2, AR-C4)
  - `EvaluateAsync_AfterARoleIsAdded_ShouldBeRolesChanged`
  - `EvaluateAsync_AfterTheUserIsDeleted_ShouldBeUserMissing`
  - `EvaluateAsync_AfterFailedSignInsLockTheUserOut_ShouldStayValid` (decision 1: five wrong passwords)
  - `EvaluateAsync_PastTheAbsoluteLifetime_ShouldBeLifetimeExceededWithoutReadingTheStore`
  - `EvaluateAsync_ForAPrincipalWithoutSessionTimes_ShouldBePrincipalUnreadableWithoutReadingTheStore`
  - `EvaluateAsync_WhenTheStoreIgnoresItsTokenAndHangs_ShouldReturnDeadlineExceededAtTheDeadline`
    (deadline item: incomplete at `deadline - 1 s`, `DeadlineExceeded` after `+ 1 s`)
  - `EvaluateAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` (token item: the recorded
    token is live before the deadline and cancelled after it)
  - `EvaluateAsync_WhenTheCallersTokenIsCancelled_ShouldThrowOperationCanceledException`
  - `EvaluateAsync_WhenTheStoreThrows_ShouldReturnStoreFailedAndLogTheError`
  - `EvaluateAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope`
- `tests/Envanex.IntegrationTests/Sessions/CookieSignInSessionTimesTests.cs` (shared session host):
  - `SignIn_ShouldStampStartedAtAndValidatedAtWithTheCurrentTime` (via `ReadAuthTicket`)

Fixture signatures (test-only; nothing in `src/` gains a seam for them):

```csharp
internal sealed class SessionTestHost : IAsyncDisposable
{
    // new EnvanexWebApplicationFactory(connectionString).WithWebHostBuilder(... ConfigureTestServices ...):
    // TimeProvider -> FakeTimeProvider started at UtcNow truncated to whole seconds;
    // ISessionStateReader -> ControllableSessionStateReader over the real SessionStateReader.
    public static SessionTestHost Create(string connectionString);
    public WebApplicationFactory<Program> Factory { get; }
    public FakeTimeProvider Clock { get; }
    public SessionReaderControl Reader { get; }
    public EnvanexSessionOptions Options { get; }
    public void ResetControls();
    public ValueTask DisposeAsync();
}

internal sealed class SessionReaderControl
{
    public int CallCount { get; }
    public CancellationToken LastToken { get; }
    public void Pass();
    public void Hang(bool observeToken);
    public void Throw(Exception exception);
    public Task WaitForCallAsync(int callNumber);   // real-time timeout of 10 s
    public void ReleaseHungReads();                 // a released read continues to the real store
    public Task<Exception?> LastReadCompletion { get; }
    public void Reset();                            // Pass, counters cleared, hung reads released
}

internal sealed class ControllableSessionStateReader : ISessionStateReader
{
    public ControllableSessionStateReader(SessionStateReader inner, SessionReaderControl control);
    public Task<SessionUserState?> ReadAsync(Guid userId, CancellationToken ct);
}

internal static class SessionPrincipalFactory
{
    // The claims factory CookieSignInService uses, then SessionTimes.ApplyTo.
    public static Task<ClaimsPrincipal> CreateAsync(
        IServiceProvider services, string email, DateTimeOffset startedAt, DateTimeOffset validatedAt);
}

// SqlServerFixture
internal SessionTestHost GetSessionHost();

// CookieAuthHelper: unprotects the auth cookie on the response with the scheme's TicketDataFormat;
// throws when the cookie is absent or chunked.
public static AuthenticationTicket ReadAuthTicket(WebApplicationFactory<Program> factory, HttpResponseMessage response);
```

Classes on the shared session host call `ResetControls()` in `InitializeAsync`, ensure their own
users and roles (other classes' `ResetIdentityAsync` deletes them), and compute every time from
`Clock.GetUtcNow()`. The clock only moves forward.

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.SessionStateReaderTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Configuration.SessionAppSettingsTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.DependencyInjectionTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Blazor
dotnet format --verify-no-changes
dotnet test
```

Every run reports `Failed: 0`. `LoginPageTests` and `SignOutPageTests` stay green unchanged.

---

## Phase 2: Cookie revalidation

### Files

- `src/Envanex.Web/Authentication/SessionCookieValidator.cs` — created.
- `src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs` — modified. `Cookie` (:49-52)
  adds `OnValidatePrincipal = ValidateCookiePrincipalAsync`. The class summary (:10-17) also names
  the per-request session check.
- `src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs` — modified:
  - `cookie.ExpireTimeSpan = sessionOptions.IdleTimeout;` in the `AddCookie` callback (:66-81);
    `SlidingExpiration` stays true (:70);
  - `services.AddOptions<CookieAuthenticationOptions>(EnvanexAuthenticationSchemes.Cookie).Configure<TimeProvider>((cookie, timeProvider) => cookie.TimeProvider = timeProvider);`
    so the ticket's `IssuedUtc`/`ExpiresUtc` and the validator read one clock (R2 S3);
  - `services.AddSingleton<SessionCookieValidator>();`.
- `tests/Envanex.IntegrationTests/Sessions/CookieSessionRevalidationTests.cs` — created.
- `tests/Envanex.IntegrationTests/Blazor/CookieSchemeOptionsTests.cs` — modified (two cases).

### Signatures

```csharp
internal sealed partial class SessionCookieValidator
{
    public SessionCookieValidator(
        SessionVerdictService verdicts,
        IOptions<EnvanexSessionOptions> options,
        TimeProvider timeProvider,
        ILogger<SessionCookieValidator> logger);

    public Task ValidatePrincipalAsync(CookieValidatePrincipalContext context);
}

// EnvanexAuthenticationEvents
private static Task ValidateCookiePrincipalAsync(CookieValidatePrincipalContext context);
// resolves SessionCookieValidator from context.HttpContext.RequestServices
```

Behaviour, per request:

1. `CheckLocally` on every request, with no store access. A non-`Valid` verdict rejects.
2. Not due (`now < ValidatedAt + RevalidationInterval`): accept. No store read, no renewal.
3. Due: `EvaluateAsync(principal, HttpContext.RequestAborted)`.
   - `Valid`: `ReplacePrincipal(new SessionTimes(StartedAt, now).ApplyTo(principal))` and
     `ShouldRenew = true`. The renewal moves `IssuedUtc` and `ExpiresUtc` (AR-C3); the idle timeout
     slides, and the absolute cap rides on `StartedAt`, not on `ExpiresUtc` (AR-K3).
   - Any other verdict rejects.
4. Reject means `RejectPrincipal()`, then `SignOutAsync(EnvanexAuthenticationSchemes.Cookie)`, then an
   Information log with EventId 3101. The request continues anonymous: the fallback policy answers
   302 to `/login` on a page, and anonymous-open endpoints still serve.
5. An `OperationCanceledException` from an aborted request propagates. A store failure is a verdict,
   never an exception, so it cannot reach `UseExceptionHandler` and `/Error` stays reachable. That
   closes the bare-500 path (R2 S1).
6. Failure policy, every kind, this path: transient, deadline and unexpected all reject (fail closed);
   cancellation by the request propagates. The bound is unchanged: access is lost early, never late
   (R2 S2 table, row 1).

### Tests to add

`CookieSessionRevalidationTests` (shared session host; sign-in through the real form via
`CookieAuthHelper.SignInAsync(host.Factory, ...)`; "past the interval" = `RevalidationInterval + 1 s`):

- `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie`
- `Cookie_OnceTheIntervalElapsesForAValidUser_ShouldReadOnceAndRenewWithAFreshValidatedAt`
- `Cookie_AfterTheSecurityStampChanges_ShouldRedirectToLoginAndClearTheCookieWithinTheInterval`
- `Cookie_AfterARoleIsRemoved_ShouldRedirectToLoginAndClearTheCookieWithinTheInterval`
- `Cookie_AfterTheUserIsDeleted_ShouldRedirectToLoginAndClearTheCookieWithinTheInterval`
- `Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid` (decision 1: five wrong `POST /api/auth/login` from another client)
- `Cookie_PastTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` (kept active by a request
  every half interval until past the cap)
- `Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored`
- `Cookie_WhenTheStoreHangs_ShouldBeRejectedAtTheDeadline` (deadline item: non-cooperative read,
  request in flight, `Clock.Advance(ValidationDeadline)`, then 302 and the cookie cleared)
- `Cookie_WhenTheCheckIsDue_ShouldHandTheStoreATokenCancelledAtTheDeadline` (token item)
- `Cookie_WhenTheStoreThrows_ShouldRejectTheSessionAndStillServeTheErrorPage` (no 500 on a page;
  `/Error` answers 200)
- `Cookie_RequestsWithinOneInterval_ShouldReadTheStoreAtMostOnce`
- `BlazorHubRequest_WithARevokedSessionPastTheInterval_ShouldReachTheHubAnonymous` (Theory:
  `POST /_blazor/negotiate?negotiateVersion=1`, `GET /_blazor?id=00000000000000000000000000000000`;
  the store was read and the auth cookie cleared; no 302. The HTTP half of "a new circuit starts from
  a validated principal")

`CookieSchemeOptionsTests` additions:

- `TestHost_CookieOptions_ShouldExpireAfterTheIdleTimeoutAndSlide`
- `TestHost_CookieOptions_ShouldUseTheInjectedTimeProvider`

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Blazor
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Api.AnonymousExemptionTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Api.AuthPipelineTests
dotnet format --verify-no-changes
dotnet test
```

---

## Phase 3: Circuit revalidation on an anchored clock

### Files

- `src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs` — rewritten.
  The base class becomes `ServerAuthenticationStateProvider`; the class becomes `internal`; it runs
  its own revalidation. The stale remark about lockout (:16-18, R2 S4) and the
  `ValidateSecurityStampAsync` seam (:55-80) go.
- `src/Envanex.Web/Program.cs` — modified: comment at :52-53 only. Registration :55 unchanged.
- `tests/Envanex.IntegrationTests/Blazor/SecurityStampRevalidationTests.cs` — deleted. Its two cases
  move into the class below.
- `tests/Envanex.IntegrationTests/Sessions/CircuitSessionRevalidationTests.cs` — created.

### Signatures

```csharp
internal sealed partial class RevalidatingIdentityAuthenticationStateProvider
    : ServerAuthenticationStateProvider, IDisposable
{
    public RevalidatingIdentityAuthenticationStateProvider(
        SessionVerdictService verdicts,
        IOptions<EnvanexSessionOptions> options,
        TimeProvider timeProvider,
        ILogger<RevalidatingIdentityAuthenticationStateProvider> logger);

    // The run started for the current state, or a completed task when that state starts none.
    // Internal for the integration tests (Envanex.Web.csproj:4), as ValidateSecurityStampAsync was.
    internal Task CurrentRun { get; }

    public void Dispose();
}
```

Behaviour contract (each item is tested):

- **B1.** The provider subscribes to its own `AuthenticationStateChanged`, as the base class did
  (AR-C5). Every state set, by the hub on start, reconnect or resume (AR-C6) or by static rendering,
  cancels the previous run and starts a new one. An unauthenticated state starts none.
- **B2.** A run's first check is due at `SessionTimes.NextCheckAt` of its principal, not a full
  interval after the state was set. An overdue principal is checked at once. After `Valid`, the next
  check is at `min(now + RevalidationInterval, StartedAt + AbsoluteLifetime)`. Delays use
  `Task.Delay(TimeSpan, TimeProvider, CancellationToken)`.
- **B3.** At each check: `EvaluateAsync(principal, runToken)`. `Valid` schedules the next check. Any
  other verdict makes the provider set an anonymous state; then the run ends.
- **B4.** A verdict is applied only while its run is still current. The generation check and the
  state change it guards happen under one lock. A superseded or disposed run discards its verdict,
  whatever it is (K1).
- **B5.** Cancellation of the run's token, by supersede or dispose, ends the run quietly: no state
  change, no Error log.
- **B6.** Any exception escaping a check while the run is current is logged as an Error with EventId
  3201, and the circuit fails closed. A run never faults.
- **B7.** `Dispose` cancels the current run and unsubscribes. No verdict is applied afterwards.
- **B8.** The run's token is the token the verdict service receives, and through it the store.
- **B9.** The bound. After a revocation at R, the principal's last validation V is earlier than R
  (else it would have failed). Every circuit carrying it checks by `V + RevalidationInterval`, so it
  is anonymous by `R + RevalidationInterval + ValidationDeadline`, however many reconnects or new
  circuits came between. AR-K2's sum collapses to one interval and one deadline.

Failure policy, every kind, this path: transient, deadline and unexpected all fail closed; the run's
own cancellation is quiet. This matches today's base class for transient and unexpected failures
(AR-C5) and fixes its non-quiet cancellation path (AR-C5, K1).

### Tests to add

`CircuitSessionRevalidationTests` (shared session host). Providers are resolved from
`host.Factory.Services.CreateScope()`. Principals come from `SessionPrincipalFactory` with chosen
times. A state is set through `SetAuthenticationState`, the call `SetCircuitUser` makes (AR-C6). A
"reconnect" is a second call on the same provider; a "new circuit" is a provider from a new scope. A
flip is awaited through `AuthenticationStateChanged`; "nothing applied" is asserted after awaiting
`CurrentRun`.

- `AuthenticationStateProvider_ShouldBeTheRevalidatingIdentityProvider` (moved)
- `Provider_BeforeTheCheckIsDue_ShouldNotReadTheStore`
- `Provider_AfterTheSecurityStampChanges_ShouldSignTheCircuitOutWithinTheInterval` (moved and extended)
- `Provider_AfterARoleIsRemoved_ShouldSignTheCircuitOutWithinTheInterval`
- `Provider_AfterTheUserIsDeleted_ShouldSignTheCircuitOutWithinTheInterval`
- `Provider_AfterFailedSignInsLockTheUserOut_ShouldKeepTheCircuitSignedIn` (decision 1)
- `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachSuccess`
- `Provider_OnReconnectWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime` (T0; at
  `T0 + interval - 1 min` set the same principal again; one read at `T0 + interval`, not
  `T0 + 2 × interval - 1 min`)
- `Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime`
- `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`
  (validated at T0, revoked at `T0 + 10 min`, new circuit at `T0 + 29 min`; anonymous by
  `T0 + interval`, which is before `R + interval + deadline`: B9)
- `Provider_ForAnOverduePrincipal_ShouldCheckAtOnce`
- `Provider_ForAPrincipalWithoutSessionTimes_ShouldSignTheCircuitOutWithoutReadingTheStore`
- `Provider_AtTheAbsoluteLifetime_ShouldSignTheCircuitOutWithoutReadingTheStore`
- `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (K1: read A hangs;
  the state is set again; A is released with the user deleted; after `await` of run A the newer
  principal is still the state)
- `Provider_WhenALateValidResultArrivesAfterTheDeadline_ShouldStaySignedOut`
- `Provider_WhenTheStoreHangs_ShouldSignTheCircuitOutAtTheDeadline` (deadline item, non-cooperative read)
- `Provider_ShouldHandTheStoreTheRunsTokenAndCancelItWhenTheStateIsSuperseded` (token item)
- `Provider_WhenDisposedDuringACheck_ShouldCancelTheStoresTokenAndApplyNoVerdict`
- `Provider_WhenTheStoreThrows_ShouldSignTheCircuitOutAndLogTheError`
- `Provider_ForAnAnonymousState_ShouldStartNoRun`

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Blazor
dotnet format --verify-no-changes
dotnet test
```

`AuthenticatedShellTests` stays green: static rendering sets the state, a run starts, and the request
scope's disposal cancels it before anything is due.

---

## Phase 4: The demo account — marker, lockout off, disable by deletion

### Files

- `src/Envanex.Infrastructure/Identity/DemoAccountMarker.cs` — created.
- `src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs` — modified. Signature unchanged. The
  remarks (:9-27) are rewritten for the marker, deletion and lockout; the accepted race now covers
  the new writes too; the password line notes it is pending OQ-1.
- `src/Envanex.Infrastructure/Identity/IdentityService.cs` — modified: the condition at :82 becomes
  `user.LockoutEnabled && user.LockoutEnd > _timeProvider.GetUtcNow()`. `AccessFailedAsync` still
  writes `LockoutEnd` on a non-lockable user (AR-C4), so without this EventId 1002 claims a lockout
  that `IsLockedOutAsync` denies (R2 S4).
- `tests/Envanex.IntegrationTests/Fixtures/DemoSeederProvider.cs` — created: the provider-building
  helper now private at DemoAccountSeederTests.cs:274-297, shared.
- `tests/Envanex.IntegrationTests/Identity/DemoAccountSeederTests.cs` — modified: uses the helper; new cases.
- `tests/Envanex.IntegrationTests/Identity/IdentityServiceTests.cs` — modified: two cases.
- `tests/Envanex.IntegrationTests/Sessions/DemoDisableRevocationTests.cs` — created.

### Signatures

```csharp
public static class DemoAccountMarker
{
    public const string ClaimType = "envanex:demo_account";
    public const string ClaimValue = "true";
    public static Claim CreateClaim();
}

// unchanged
public static Task<Result> SeedAsync(IServiceProvider services, CancellationToken ct = default);

internal static class DemoSeederProvider
{
    public static ServiceProvider Build(string connectionString, bool enabled, string email, string password);
}
```

Behaviour. Every refusal comes before any write, roles included, as today
(`SeedAsync_WhenTheDemoAccountAlreadyHoldsAnotherRole_ShouldFailAndLeaveItsRolesUnchanged`).

| `Demo:Enabled` | Account at `Demo:Email` | Other marked accounts | Outcome |
|---|---|---|---|
| true | absent | none or `Viewer`-only | Create, add the marker, `SetLockoutEnabledAsync(false)` (after `CreateAsync`, which sets it true, AR-C4), add `Viewer`; delete the others |
| true | marked, `Viewer` or no role | none or `Viewer`-only | Ensure `Viewer`, ensure lockout off; password unchanged (OQ-1); delete the others |
| true | holds another role | any | `DemoAccount.HasOtherRoles` (existing code), nothing written |
| true | unmarked, `Viewer` or no role | any | `DemoAccount.NotMarked` (new), nothing written |
| true | — | one holds another role | `DemoAccount.HasOtherRoles` naming it, nothing written |
| false | never read | none | Roles only (today's outcome) |
| false | never read | `Viewer`-only or no role | Roles, then delete each |
| false | never read | one holds another role | `DemoAccount.HasOtherRoles`, nothing written |

New codes, inline `Error`s as today (never mapped to HTTP; boot converts them to exceptions,
IdentitySeedingExtensions.cs:23-27): `DemoAccount.NotMarked`, `DemoAccount.MarkFailed`,
`DemoAccount.LockoutUpdateFailed`, `DemoAccount.DeleteFailed`. Messages name the email and the
Identity codes, never the password.

Whether the claims factory copies the marker into a cookie principal is UNVERIFIED (R2 D1).
`DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie` settles it, because (b)'s
demo badge reads the marker there. If that test is red, the coder stops and reports: where the badge
reads the demo state then becomes a question for (b).

### Tests to add

`DemoAccountSeederTests` (existing cases stay):

- `SeedAsync_WhenDemoIsEnabled_ShouldCreateTheAccountMarkedAndWithLockoutDisabled`
- `SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailAndChangeNothing` (Theory: no role, `Viewer`)
- `SeedAsync_WhenTheMarkedAccountExists_ShouldConvergeItToViewerWithLockoutDisabled`
- `SeedAsync_WhenTheMarkedAccountExists_ShouldLeaveItsPasswordUnchanged` (pins today's behaviour pending OQ-1)
- `SeedAsync_WhenDemoIsDisabled_ShouldDeleteTheMarkedAccount`
- `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail`
- `SeedAsync_WhenDemoIsDisabledAndTheMarkedAccountHoldsAnotherRole_ShouldFailAndDeleteNothing`
- `SeedAsync_WhenDemoIsDisabledAndNoMarkedAccountExists_ShouldSucceed`
- `SeedAsync_WhenDemoEmailChanged_ShouldCreateTheNewAccountAndDeleteThePreviousOne`
- `SeedAsync_WhenAPreviousMarkedAccountHoldsAnotherRole_ShouldFailAndChangeNothing`
- `DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn` (demo-enabled host, real clock; roadmap :204)
- `DemoAccount_AccessTokenIssuedBeforeDisable_ShouldStillReadUntilItExpires` (real clock; the
  15-minute limit written as a limit)
- `DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie` (via `ReadAuthTicket`)

`IdentityServiceTests`:

- `ValidateCredentialsAsync_FiveWrongPasswordsOnALockoutDisabledUser_ShouldNotLogLockedOut`
- `ValidateCredentialsAsync_AfterFiveWrongPasswordsOnALockoutDisabledUser_ShouldAcceptTheRightPassword`

`DemoDisableRevocationTests` (shared session host; the demo is enabled and disabled by calling
`DemoAccountSeeder.SeedAsync` on `DemoSeederProvider.Build(...)`, which is what the next boot does):

- `DemoDisable_ShouldRejectTheDemoCookieWithinTheInterval` (deciding test, cookie)
- `DemoDisable_ShouldSignTheDemoCircuitOutWithinTheInterval` (deciding test, circuit, provider level)
- `DemoDisable_ShouldRefuseTheDemoRefreshToken` (`POST /api/auth/refresh` answers 401)
- `DemoDisable_ShouldRefuseNewSignInsThroughBothDoors` (API 401; the form answers 200 with `#login-error`)
- `Deletion_ShouldRefuseTheUsersRefreshToken` (the framework's deletion case for the refresh token)

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.DemoAccountSeederTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.IdentityServiceTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Configuration.DemoAppSettingsTests
dotnet format --verify-no-changes
dotnet test
```

---

## Phase 5: Records

Documentation only, its own commit.

### Files

- `docs/roadmap.md` — modified, rows rewritten in place so (c)'s gate can still read them:
  - :175 → "Closed in PR 7 (a)". It states: the validator and its per-request checks; fail closed;
    `IdleTimeout` and `AbsoluteLifetime`; decision 1 (a failed-sign-in lockout ends no live session,
    by decision of 2026-10-23); the bound `RevalidationInterval + ValidationDeadline` for deletion,
    stamp change, role change and demo disable; the three test classes; ADR 0009. "Closes in":
    `PR 7 (a) — closed`.
  - :174 → keeps **BLOCKER** and **Must be closed before the demo goes public**. It records what
    closed: marker identity, disable by deletion, the doors, refresh families by cascade, cookies and
    circuits within the bound, the access-token limit. It names what is open: password rotation,
    pending OQ-1; the live-circuit proof, in PR 7 (b).
  - :204 → "Closed in PR 7 (a): lockout off for the demo account, and no false EventId 1002". The
    premise sentence ("Its password is public") is marked pending OQ-1.
- `docs/adr/0009-session-revalidation-and-the-demo-account-lifecycle.md` — created with the single
  line `# 0009 — Session revalidation for the cookie and the circuit, and the demo account's lifecycle`.
  The human writes the body.

### Signatures

None.

### Tests to add

None; no behaviour changes.

### Validation

```
dotnet build -warnaserror
dotnet format --verify-no-changes
dotnet test
```

`git diff --stat` lists only the two files above. Grep finds no change to :173, :205, :206 or :209.
Both files are LF without a BOM.

---

## Mutation proofs

Each step runs against the phase's committed code, through `/mutate` (the human, or a coder turn the
human starts for it). Logs go to `TestResults/feat-pr7-session-security/mutations/<ID>.txt`. Rules as
`.claude/skills/mutate/SKILL.md`. "Observed" stays `pending` until a log exists.

| ID | Step | File | Mutation | Expected red | Observed |
|---|---|---|---|---|---|
| M1 | S1 | `SessionVerdictService.cs` | Drop the role-set comparison | `EvaluateAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged`, `..._AfterARoleIsAdded_...` | pending |
| M2 | S1 | `SessionVerdictService.cs` | Await the read without `WaitAsync` | `EvaluateAsync_WhenTheStoreIgnoresItsTokenAndHangs_...` | pending |
| M3 | S1 | `SessionVerdictService.cs` | Hand the reader the caller's token, not the deadline-linked one | `EvaluateAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` | pending |
| M4 | S2 | `SessionCookieValidator.cs` | Remove the not-due early return | `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie` | pending |
| M5 | S2 | `SessionCookieValidator.cs` | Accept every verdict | the stamp, role and deletion cookie cases | pending |
| M6 | S2 | `SessionCookieValidator.cs` | Remove the per-request `CheckLocally` | `Cookie_PastTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` | pending |
| M7 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Remove the generation check before applying a verdict | `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` | pending |
| M8 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | First check at `now + interval` instead of `NextCheckAt` | the reconnect, new-circuit and bound cases | pending |
| M9 | S4 | `DemoAccountSeeder.cs` | Disabled path deletes the account at `Demo:Email`, ignoring the marker | `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail` | pending |
| M10 | S4 | `DemoAccountSeeder.cs` | Remove `SetLockoutEnabledAsync(false)` | `..._ShouldCreateTheAccountMarkedAndWithLockoutDisabled`, `DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn` | pending |
| M11 | S4 | `IdentityService.cs` | Restore `user.LockoutEnd > now` at :82 | `ValidateCredentialsAsync_FiveWrongPasswordsOnALockoutDisabledUser_ShouldNotLogLockedOut` | pending |

## Rollback notes

- No schema and no migration: each phase reverts with its own commit, in reverse order.
- Cookies issued before Phase 1 carry no session claims. From Phase 2 on, they are rejected once and
  the user signs in again. Nothing is deployed, so only developer browsers see it. After a rollback,
  old code ignores the extra claims.
- Phase 4 deletes marked accounts on disabled boots. A rollback restores today's seeder: an enabled
  boot then finds no account and creates one, unmarked. Marker rows left behind are harmless. Unmarked
  accounts are never touched by any phase.
- A developer database holding an unmarked demo account from an older build fails an enabled boot with
  `DemoAccount.NotMarked` after Phase 4. Fix: delete that account, or set `Demo:Enabled=false`.
- `Auth:Session` in appsettings.json is ignored by code that predates Phase 1.

## Open questions

Each states the option this plan assumes and why.

- **OQ-1** Demo password handling, P1-P4 above (human; affects ADR 0008's premise and roadmap :204).
  Assumed: none. Dependent work is marked and left out.
- **OQ-2** Cookie validator (R2 q1). Assumed: a custom `OnValidatePrincipal` over a shared verdict.
  Why: `SecurityStampValidator`'s rejection path signs out of two schemes this host does not register
  and throws (AR-C1), and one verdict keeps cookie and circuit decisions structurally equal.
- **OQ-3** Values (R2 q3, q4). Assumed: interval 30 min, deadline 15 s, idle 8 h, absolute 12 h, one
  interval for both paths. Why: 30 min keeps today's circuit cost; 15 s matches SqlClient's default
  connect timeout; idle and absolute fit a working day.
- **OQ-4** Failure policy (R2 q2, q6; AR-K2). Assumed: fail closed on every non-cancellation failure,
  both paths. Why: the only policy that keeps the bound at interval + deadline with no tolerance
  parameter, and it never reaches the bare-500 path. A bounded tolerance is (c)'s, with E2 and the
  candidate.
- **OQ-5** Role change (R2 q5). Assumed: reject the cookie and sign the circuit out, rather than
  rebuild the principal. Why: structural equality and no in-place `SetAuthenticationState` (AR-K1).
- **OQ-6** Demo disable method and identity (R2 q12, q13). Assumed: deletion plus a marker claim.
  Why: no schema; deletion must be tested anyway (framework); the marker stops a wrong `Demo:Email`
  from adopting or deleting another account and finds accounts left by an email change.
- **OQ-7** Unmarked account at `Demo:Email` on an enabled boot. Assumed: refuse, do not adopt. Why:
  adoption is the takeover R2 D2 describes.
- **OQ-8** The absolute lifetime also ends circuits. Assumed: yes. Why: one verdict.
- **OQ-9** The seeder-against-seeder race for the new writes (R2 q16). Assumed: accepted as today
  (the loser's boot fails and heals on restart), decided in (c) with the restart model.
- **OQ-10** Roadmap rows closed by this PR are rewritten in place rather than removed. Assumed: so
  (c)'s gate check still reads them.
- **OQ-11** AR-C6 (the hub calls `SetAuthenticationState` on start, reconnect and resume) is advisor
  reading. The provider-level tests simulate it; (b)'s live tests are what confirm it.
- **OQ-12** Recording the (a)/(b)/(c) split and the order change in `docs/roadmap.md`'s PR 7 section.
  Assumed: not in this PR; the human approves the slicing first, then a docs change records it.
