Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1
Range: 503cd552d49056449f075a4ccda35f5adf807cce..94981320ce63718910df47f35cba19ede700d992
Head: 94981320ce63718910df47f35cba19ede700d992

## Findings

### How this review was done

- `plan:N` is line N of the plan at blob `da84b6a` (as given by the caller). `I`, `d` and `L` are the plan's
  interval, deadline and absolute lifetime; `t_c` is a check's start.
- Read with the Read tool:
  - Phase 1 (plan:645-1175), the Session bound and Session policy (plan:467-531), H11-H17 (plan:112-139,
    :265-280), the mutation table (plan:2419-2458) and the twelfth plan re-review;
  - all 33 paths of the phase in full (the 27 of the Files list and the 6 test classes);
  - the neighbours the plan or the code relies on: Program.cs, IdentityService.cs, JwtOptionsGuard.cs,
    EnvanexIdentityDbContext.cs, IdentityDbContextOptionsExtensions.cs, IdentitySeeder.cs,
    DemoAccountSeederTests.cs:166-194, JwtAppSettingsTests.cs, .editorconfig, Directory.Build.props, the
    Web, Infrastructure and IntegrationTests csproj files.
- Learn pages read: `CancellationTokenSource(TimeSpan, TimeProvider)`; EF Core "Tracking vs. No-Tracking
  Queries"; the C# compiler messages for `lock` (CS9216, CS9217); the `lock` statement; What's new in C# 13
  (ref struct locals in async methods); the `Lock` class; CA1510.
- I have no shell. I built, ran, diffed and mutated nothing. Every claim below about the commit's path list,
  compilation, emitted SQL, test outcomes or mutation outcomes is UNVERIFIED unless the code I read or a Learn
  page settles it, and each says what settles it.
- H1 to H17 bind as the plan records them. Nothing in this commit loosens `I + d`, the absolute lifetime or
  G = 0 (F3, F4).

### Summary

The production code, the tests and the fixtures implement Phase 1 as the plan specifies. The verdict service
meets C1 to C11, including the three points left to code review. All 45 planned tests exist under their names
and are not weakened. Each of M1 to M6 would, by reading, turn its named test red. One required change: a
comment in `CookieSignInService` credits `SessionVerdictService` with a check it does not make (F1, R1). It is
a comment-only fix. The rest are observations.

### F1 - CookieSignInService.cs:88-91 - the comparer comment credits SessionVerdictService with the interval check - low, required (R1)

- The comment reads: "SessionVerdictService is the comparer: it checks the stamp and the role set against the
  store, and the session times against the interval and the absolute lifetime."
- `SessionVerdictService` never reads `RevalidationInterval`. A Grep for `RevalidationInterval|DueAt|
  LatestVerdictAt|IdleTimeout` in SessionVerdictService.cs finds nothing.
- What it actually checks:
  - against the check's start: a future session time is `PrincipalUnreadable` (:64-66);
  - against the absolute lifetime: `EndsAt` (:71, :108);
  - its wait is bounded by `t_c + ValidationDeadline` for the cookie, or by the caller's `latestVerdictAt`
    (:109).
- When a session is due for a check is the caller's decision: Phase 2's validator for the cookie (plan:1239),
  and Phase 3's anchor for the circuit (plan:1507-1510). This comment sits on the cookie path, where the
  service has nothing to do with the interval.
- Why this is required: the plan scoped this comment (plan:669-670), H13 is itself a correction of a
  misleading comment in this file, and the caller asked for this file's comments to be checked. The
  branch-review precedent (`2026-10-30_fix-numeric-bounds-code-review-branch.md`) treats a factual error in
  prose as a required change.

### F2 - Scope (caller's item 1) - info, UNVERIFIED

- All 33 paths exist with the content the plan describes:
  - src: 14 (plan:649-683);
  - tests/Fixtures plus DependencyInjectionTests: 13 (plan:684-704);
  - test classes: 6 (plan:885-958).
- Glob's modification-time ordering lists exactly these 33 as the newest files under:
  - `src/Envanex.Web`;
  - `src/Envanex.Infrastructure/Identity`;
  - `src/Envanex.Application`;
  - `tests/Envanex.IntegrationTests`.
  `Program.cs` and `RevalidatingIdentityAuthenticationStateProvider.cs` are older.
- `InternalsVisibleTo` (Web.csproj:4, Infrastructure.csproj:3) and `Microsoft.Extensions.TimeProvider.Testing`
  (IntegrationTests.csproj:10) are used by tests that predate the phase: `RefreshTokenService` and
  `IdentityService` are internal, and `IdentityServiceTests` uses `FakeTimeProvider`. So by reading, neither is
  new. No new package.
- src gains no test-facing member or seam. Every public or internal member added is in the plan's signatures:
  `CheckLocally` is public by plan:813. The only additions beyond the signatures are private helpers and
  private static fields.
- UNVERIFIED: modification times are not git. `git diff --name-only 503cd55..9498132` settles the path list.

### F3 - SessionVerdictService against C1-C11 (caller's item 2) - no defect

| Rule | Where | Assessment |
|---|---|---|
| C1 | :60, :93 | `ThrowIfNull(principal)` in both methods |
| C2 | :97-98 | The first act after the guard is the one clock read. `validatedAt = FloorToSecond(t_c)` is returned on every path (:105, :115, :121, :131, :186, :194, :208) |
| C3 | :64-71 | Pure. Future time uses `>` (unreadable); the cap uses `t_c >= EndsAt` |
| C4 | :108-122 | `applyBefore = min(latestVerdictAt ?? t_c + d, cap)`. A tie is classified as the cap (:110), so it yields `LifetimeExceeded`. With a local `Valid`, the `applyBefore <= t_c` branch can only be the deadline, so it yields `DeadlineExceeded` with no read |
| C5 | :127-151 | The second clock read is at registration (:127). A non-positive delay is treated as C4 (:129-132). `new CancellationTokenSource(applyBefore - now, timeProvider)` (:134) and the linked source (:139) are both created before the reader is invoked (:151 -> :253-255), and only on the path that reads. The deadline is absolute. The only `WaitAsync` in src is the `CancellationToken` overload (:157; Grep) |
| C6 | :244-262 | The read owns its `await using` scope, and its `finally` disposes the linked source, then the deadline source, after the scope. The tokens are captured at :148-149, before the read can dispose them. The reader gets the linked token. `CheckAsync` never disposes what it handed over, so there is a single owner. `ObserveFault` (:233-238) is attached on every exception path (:163) |
| C7 | :157-195, :214-231 | Classification order: (1) caller cancelled, so an OCE is rethrown, and anything else is wrapped in a new OCE carrying the caller's token; (2) the deadline token's state, whatever was thrown, with Warning 3001; (3) Error 3002 with the exception; (4) null is `UserMissing`, an ordinal stamp mismatch (a null store stamp mismatches) is `StampChanged`, an ordinal set difference in either direction is `RolesChanged`. Lockout is not read |
| C8 | - | `_timeProvider` is read only at :97 and :127 |
| C9 (as the human fixed it) | :184, :192, :205 | 3003 is written after 3001, after 3002 and after a store-answered non-Valid verdict. None is written on :105, :115, :121, :131 or on the caller-cancel throw |
| C10 | :265-281 | Templates carry `{UserId}` (and `{Verdict}`); 3002 carries the exception. EventIds 3001-3003 collide with nothing in src (Grep) |
| C11 | :178-208 | After classification there are only log calls and the return, and 3003 is the last act before each return |

### F4 - Signatures, values, guard, CookieSignInService, registration, query (caller's item 3) - no defect beyond F1

- Signatures: every type and member matches plan:709-829 in name, accessibility, parameter order and return
  type. `SessionVerdictService`'s constructor takes the five dependencies of plan:805-810.
- H17's values appear in three places:
  - EnvanexSessionOptions.cs:19, :24, :29, :34 (15 min, 15 s, 8 h, 12 h);
  - appsettings.json:28-35;
  - SessionSettingPins.cs:17-23.
  `AppSettings_SessionSection_ShouldShipTheDecidedValues` asserts them as literals.
- The guard's four rules:
  - positivity of each value, naming its key (EnvanexSessionOptionsGuard.cs:20-23);
  - `ValidationDeadline >= RevalidationInterval` (:27);
  - `RevalidationInterval > IdleTimeout` (:37);
  - `IdleTimeout > AbsoluteLifetime` (:46).
  Each cross-field message names both keys. The guard has the shape of `JwtOptionsGuard`.
- CookieSignInService:
  - The first statement after the null guards (:57-59) is the clock capture (:63), before
    `ValidateCredentialsAsync` (:65).
  - The session times are floored through `SessionTimes.FloorToSecond` and applied (:95-96) after the claims
    factory (:92) and before `SignInAsync` (:98).
  - The H13 comment (:73-79) carries each element of plan:670-673:
    - the tracked entity;
    - "(not verified)";
    - a deletion can still yield a cookie;
    - its content depends on when the deletion lands;
    - it is rejected at the first due request.
  - The null branch stays (:81-86).
- JwtAuthenticationExtensions.cs:42-48:
  - one binding, the guard on that instance, `AddSingleton(Options.Create(sessionOptions))`,
    `AddSingleton<SessionVerdictService>()`;
  - Grep finds no other binding of `EnvanexSessionOptions` in src.
- SessionStateReader.cs:27-40, the one LINQ query:
  - `AsNoTracking`, filtered by `Id`;
  - projects `SecurityStamp` and the non-null role names through `UserRoles` joined to `Roles`;
  - ends in `FirstOrDefaultAsync(ct)`; no `UserManager`.
  - It is registered at IdentityInfrastructureExtensions.cs:60, after `IIdentityService` (:59).
  - `UseEnvanexIdentitySqlServer` configures no split query, so EF's default single-query mode applies. That
    it emits one statement is UNVERIFIED; the db-reviewer's SQL capture settles it.
- Dependency rule: the two Application files reference only Application types. No Infrastructure type appears
  in an Application signature.

### F5 - The 45 tests and M1-M6 (caller's item 4) - no defect

- Count: 5 + 7 + 4 + 5 + 23 + 1 = 45. Every name matches plan:885-958, and there is no extra test method.
- Each test tests what its plan entry says. The entries with specific requirements:
  - Role removal: the stamp is asserted unmoved before the verdict (SessionVerdictServiceTests.cs:186-188).
  - Lockout: `MaxFailedAccessAttempts` wrong passwords on a user of its own, with a lockout control
    (:241-251).
  - Floored start: fractional clock, `SnapshotAndHold`, a 10 s advance after the call, then release, then a
    whole-second realignment in `finally` (:326-348), as plan:934-936.
  - Hang (:352), token (:444), anchored (:476) and spans-cap (:532): each is incomplete one second before
    `ApplyBefore` and done at it. The hang and spans-cap tests also assert 3001 and 3003.
  - Cooperative reader (:389): a control that the reader itself ended with an OCE, and no 3002 for the user.
  - Clock in the reader call (:419): no further advance, and a 10 s real-time bound.
  - Store throws (:603): Error 3002 is the same exception instance, followed by 3003.
  - Unreadable principal (:284): no read, and no record from the service category at all.
  - Host refusal (SessionAppSettingsTests.cs:82-107): the deadline is overridden with
    `SessionSettingPins.RevalidationInterval`, and an `InvalidOperationException` naming the key is in the
    chain, as DemoAccountSeederTests.cs:166-194 does.
- Mutations, by reading. UNVERIFIED until S1's logs exist under
  `TestResults/feat-pr7-session-security/mutations/`.
  - M1 (drop the role-set comparison): the role-removed (:175) and role-added (:196) cases get `Valid`, not
    `RolesChanged`.
  - M2 (deadline source after the reader, relative `d`): the reader advances `d` inside its call and hangs, so
    the source fires at `t_c + 2d`, which the test never reaches. `WaitAsync(RealTimeBound)` fails (:432-433).
  - M3 (the caller's token to the reader): the case passes `CancellationToken.None`, so
    `read.Token.CanBeCanceled` is false (:458).
  - M4 (swap clauses 2 and 3): the cooperative case gets `StoreFailed` (:406-407).
  - M5 (`ValidatedAt` from a read after the store answers): it becomes `signedInAt + 10 s` (:341-342).
  - M6 (ignore `latestVerdictAt`): the wait runs to `t_c + 15 s`, the 5 s advance does not end it, and
    `WaitAsync(RealTimeBound)` fails (:500). `ApplyBefore` would also differ (:503).

### F6 - Fixtures (caller's item 5) - no defect

- Every fixture type and member of plan:963-1077 exists with its signature. The extras are internal plumbing
  (`BlockedClockRead.Block`, `UserReadControl.ReadAsync`) or private.
- Releases complete through `RunContinuationsAsynchronously` sources (SessionReaderControl.cs:368;
  SessionTimeProvider.cs:200-201). A blocked clock read waits on its own thread, so a release runs no code
  under test inline.
- SessionTestHost (:66-110):
  - the clock starts at `UtcNow` floored;
  - `TimeProvider`, `ISessionStateReader` (over the real scoped `SessionStateReader`) and `ILoggerProvider` are
    replaced;
  - the host is booted through `Factory.Server`;
  - `Options` is the resolved instance.
  `ResetAsync` (:117-122) runs in the plan's order.
- Pins:
  - EnvanexWebApplicationFactory.cs:79, before the overrides loop (:82-85);
  - RateLimited :52 and LoginRateLimited :51, after their `Demo:Enabled` pins (:49, :48).
- SqlServerFixture:
  - boots the shared host on first use (:238-239);
  - disposes it before the shared factory and the container (:244-254).
- `ReadAuthTicket` (CookieAuthHelper.cs:207-242) throws when the cookie is absent, repeated, cleared or
  chunked, or when it does not unprotect.
- The DependencyInjectionTests line is :74.
- Rules for the shared session host:
  - The three classes on the host call `ResetAsync` in `InitializeAsync`.
  - Emails are unique per class, and the lockout case has a user of its own.
  - Instants come from `host.Clock` and spans from `host.Options`. The literals 500 ms, 750 ms and 10 s are
    the plan's own.
  - Read assertions filter on `Reader.For(userId)`.
  - Fractional cases realign in `finally`.
  - No request renders a component for a signed-in principal: the cookie test's `GET` and `POST /login` are
    anonymous.

### F7 - Choices the plan left open (caller's item 6) - each accepted

- **`RecordedRead` field order under CA1068** (SessionReaderControl.cs:376-380): accepted.
  - The suppression is scoped to the type and justified, in the repository's existing form (RateLimiterTests.cs:15,
    DatabaseCollection.cs:6).
  - Reordering would break plan:1044.
- **No null guard on the `Lock` parameters** (SessionTimeProvider.cs:119, :135, :149): accepted for an internal
  test-only type.
  - Learn says the compiler warns when a `Lock` "converts its type to something else" (CS9216). Learn rates
    CA1510 "Enabled by default in .NET 10: As suggestion".
  - Whether `ThrowIfNull(Lock)` actually raises CS9216, and whether `latest-recommended` raises CA1510 to a
    warning, are UNVERIFIED. A scratch build with each form settles them.
  - The cost of having no guard is diagnosability: a null lock surfaces in Phase 3 as a
    `NullReferenceException` inside `GetUtcNow`.
- **`Disarm`** (SessionTimeProvider.cs:168-192): accepted, and better than the plan's literal order.
  - It clears every armed action and collects the blocked reads in one critical section, then releases them.
  - "Release, then clear" would leave a window in which a read takes a still-armed block after the release and
    stays blocked.
  - Releasing an untaken armed block is harmless: once it is cleared, no read can take it.
  - `RecordReadsUnder` starts a new recording (:149-157), which keeps sequence numbers per case. Records stay
    readable after `Disarm`.
- **`WaitForCallAsync` signals `SnapshotAndHold` only after the snapshot** (SessionReaderControl.cs:317-322):
  accepted. A store change made once the call has arrived cannot race the snapshot.
- **`SessionTestHost.DisposeAsync` disarms and resets first** (:124-133): accepted. Disposal cannot hang on a
  blocked clock read or a hung read.
- **`TryRead`'s parsing and range check; `ApplyTo` across identities** (SessionTimes.cs:17-19, :129-138,
  :63-67): accepted.
  - The range check keeps `FromUnixTimeSeconds` from throwing (the `StartedAtOutOfRange` row covers it).
  - A leading sign admits pre-1970 values, which `CheckLocally` then judges.
  - Removing the claims from every identity matches `TryRead`'s principal-wide "exactly one" rule, because
    `ClaimsPrincipal.FindAll` spans all identities. See O6 for the missing test.
- **`PrincipalUnreadable`'s `ApplyBefore` is the check start** (SessionVerdictService.cs:105): accepted. An
  applier's `now < ApplyBefore` is false from the start on, so it fails closed, and the verdict is not `Valid`
  anyway. See O1 for the comment beside it.
- **Positivity first; both keys in each cross-field message**: accepted. The non-positive theory pins the
  order: with a zero interval, a cross-field rule checked first would name the deadline instead.
- **`FirstOrDefaultAsync`**: accepted on a primary-key filter. `TOP(1)` rather than `SingleOrDefault`'s
  `TOP(2)`. The SQL is the db-reviewer's.
- **Control assertions in planned tests**: they strengthen, never weaken. The unreadable case's assertion that
  the service wrote no record at all (SessionVerdictServiceTests.cs:309) is sound in Phase 1:
  - `ResetAsync` clears the logs;
  - the collection is serial;
  - nothing else calls the service yet.
  From Phase 3 on, the run-await rule keeps it sound.
- **The human's three points:**
  - C9 as fixed: agreed. Every read-backed non-Valid outcome ends in one terminal record, which is the signal
    C11 and H15 give Phase 3, and no-read verdicts stay silent.
  - `ClaimValueTypes.Integer64` required: agreed. A string-typed or untyped claim fails closed. That the
    cookie's ticket keeps the value type is UNVERIFIED by me. `SignIn_ShouldStamp...` settles it at runtime,
    since it reads the ticket through that `TryRead`.
  - The null-branch comment kept: agreed. It states when the branch is reached (a read that went to the
    database) and does not contradict the H13 comment above it.

### Observations (no change required)

- **O1 - SessionVerdictService.cs:104 - loose comment.**
  - "No session times, so no cap and no deadline" covers the common case: an old cookie with no session
    times.
  - `PrincipalUnreadable` also comes from a principal whose times were read but lie in the future (C3), and
    from one rejected before its times were read (no user id, no stamp, not authenticated).
  - "No readable session, so ..." would be exact. Optional; it could go with R1.
- **O2 - CookieSignInService.cs:78-79 - forward-looking sentence.** "the session check rejects that cookie at
  its first due request" describes Phase 2's validator, which this commit does not contain. plan:672-673
  prescribes it, and it becomes true with Phase 2.
- **O3 - The guard has no upper bound** (it has the plan's four rules).
  - Learn: `CancellationTokenSource(TimeSpan, TimeProvider)` throws `ArgumentOutOfRangeException` when the
    delay's `TotalMilliseconds` exceeds `UInt32.MaxValue - 1` (about 49.7 days).
  - `StartedAt + AbsoluteLifetime` throws past `DateTimeOffset.MaxValue`.
  - So an effective deadline over about 49.7 days (SessionVerdictService.cs:134), or an absurd lifetime
    (:71, :108), makes the service throw instead of returning a verdict.
  - H17's values are far below this. Bounding the values is the planner's call, not a Phase 1 change.
- **O4 - JwtAuthenticationExtensions.cs:47 registers only `IOptions<EnvanexSessionOptions>`.** Nothing calls
  `Configure<EnvanexSessionOptions>`. So `IOptionsMonitor<>` or `IOptionsSnapshot<>` of this type would
  resolve through the open-generic options services to an unbound instance carrying the code defaults.
  UNVERIFIED; resolving `IOptionsMonitor<EnvanexSessionOptions>` from the host settles it. No consumer exists
  today. Phase 2 should keep reading `IOptions` or the bound instance, as plan:680 says.
- **O5 - `ReadAsync_ShouldNotTrackTheUser` (SessionStateReaderTests.cs:67-77) passes with or without
  `AsNoTracking`.**
  - Learn: "If the result set doesn't contain any entity types, then no tracking is done."
  - It guards against a rewrite that returns entities, not against removing the call.
  - The plan asks for both, so no change.
- **O6 - Branches with no test, none named by the plan.**
  - `SessionPrincipal.TryRead`'s not-authenticated clause (SessionPrincipal.cs:31).
  - `ApplyTo`'s removal from non-primary identities (SessionTimes.cs:63-67).
  - `TryRead`'s lower range bound (:132).
  - `CheckAsync`'s non-positive delay at registration (SessionVerdictService.cs:129-132). No Phase 1 fixture
    reaches it: `AdvanceOnNextRead` is taken by the check's first read (:97), and nothing can advance the
    clock between :97 and :127. Row 17 (F6) says every branch is named or listed as unreached; this one is
    neither. That is a plan gap, for the planner.
  - A "NotAuthenticated" row in the `CheckLocally` theory and a second-identity case in the `ApplyTo` duplicate
    test would cover the first two without new test names.
- **O7 - SessionVerdictServiceTests.cs:344-348 - realignment can be skipped.** If `ReleaseAsync` throws at its
  10 s bound, `AdvanceToTheNextWholeSecond` does not run. The shared clock then stays fractional for every
  later test. A nested `finally` would keep a failure to its own case. Robustness only.
- **O8 - The cooperative case does not separate classification by token state from classification by
  exception type.**
  - By reading, the deadline cancels the linked token, and `WaitAsync`'s own registration completes the wait.
    So `CheckAsync` most likely catches a `TaskCanceledException` from `WaitAsync`, not the reader's
    exception. UNVERIFIED: it depends on callback order.
  - The case still kills M4 as written.
  - A type-based variant ("an OCE is a deadline, anything else is `StoreFailed`") would survive it.
  - The code classifies by the deadline token, which is what F7 wants.

### UNVERIFIED claims and what settles each

- The commit changes exactly the 33 paths: `git diff --name-only 503cd55..9498132`.
- It compiles. Learn's compiler-messages page lists CS9217 ("cannot be used in async methods") for a `lock`
  on `System.Threading.Lock`, and this phase has such locks inside `async` methods:
  - SessionReaderControl.cs:47, :167, :192, :217;
  - CapturingLoggerProvider.cs:45.
  Learn's C# 13 notes allow ref struct locals in async methods when they are not used across an `await`, and
  the `Lock` class remarks describe entering a `Lock` in an async method. `dotnet build -warnaserror` settles
  it. The coder's completed turn implies it passed; the tester's gate records it.
- One SQL statement with `TOP(1)` and a `LEFT JOIN` of the roles: the db-reviewer's SQL capture (phase 1
  db-review).
- `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope` can tell a
  disposed scope apart. This rests on EF raising `ObjectDisposedException` while it builds the query (through
  `_context.Users`'s provider) before the terminal operator observes the cancelled token. Reading EF Core
  10.0.11's `InternalDbSet` and `DbContext.ContextServices` settles it, or running the case against a mutation
  in which `CheckAsync` owns the scope.
- M1 to M6 turn their named tests red: S1's mutation logs.
- CS9216 and CA1510 levels for a guarded `Lock` parameter: a scratch build with each form.
- The value type survives the cookie ticket: `SignIn_ShouldStampStartedAtAndValidatedAtWithTheSignInInstantFlooredToTheSecond`
  in the tester's run.

## Required changes

- **R1 - CookieSignInService.cs:88-91.** Correct the last clause so that the comment no longer says
  `SessionVerdictService` checks the session times "against the interval".
  - It checks them against the check's start (a future time is unreadable) and the absolute lifetime, and it
    bounds its wait by the check's deadline.
  - When a session is due for a check is decided by its caller, not by the service.
  - One possible wording: "SessionVerdictService is the comparer: it checks the stamp and the role set against
    the store, and the session times against the clock and the absolute lifetime; when a session is due for
    that check is its caller's decision."
  - Comment only: no code, test or fixture changes. O1's one-line wording fix may go in the same turn.
  - A re-review (r1) needs to read only that hunk, and O1's if taken.
