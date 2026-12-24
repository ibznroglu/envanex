Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..072fd8d03bb1a33e53a2c0a70b20266493c4da2d
Head: 072fd8d03bb1a33e53a2c0a70b20266493c4da2d

## Findings

`plan:N` is line N of `thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md` at `072fd8d`.
I read the whole plan, including its slicing rationale. I also read the eight input files and every
source and test file the plan names. I have no shell, so nothing was built, run or queried. Any claim
about framework or runtime behaviour that the advisor records do not settle is marked UNVERIFIED, with
the command or test that would settle it. Where an advisor record or a corrections file differs from
its research file, the record wins. OQ-1 to OQ-12 and the moved items are reviewed as proposals. I do
not choose between options.

The plan's line anchors into `src/`, `tests/`, the roadmap and ADR 0008 match the files at HEAD. I
checked every one the plan cites.

### The eight questions

**Q1. Repeated reconnects can postpone the circuit's verdict indefinitely. The plan does not guarantee
that the latest verdict time stays fixed.**

- These lines combine:
  - B1 (plan:596-598): every state set cancels the running run and starts a new one.
  - B2 (plan:599-600): an overdue principal is checked at once.
  - plan:329-334: each `EvaluateAsync` call measures `ValidationDeadline` from its own start
    (`new CancellationTokenSource(deadline, timeProvider)`, `WaitAsync(deadline, …)`).
- The effect:
  - A state set during an in-flight check abandons that check (B4 and B5 discard it), and the new
    run's check gets a fresh deadline.
  - Suppose sets arrive more often than `ValidationDeadline` and carry the same principal, or any
    principal without a newer `validated_at`. Then no check ever finishes, no verdict is applied, and
    the circuit stays authenticated for as long as the sets continue.
- A non-cooperative store is not needed for this. A slow cooperative store is enough, because each set
  cancels the read before it returns. With a non-cooperative store, abandoned reads also accumulate,
  and each one holds its own scope and connection until it ends (plan:327-328).
- B9 (plan:614-617) assumes that the check due at `V + RevalidationInterval` is never superseded. Its
  "however many reconnects or new circuits came between" therefore does not follow.
- No planned test sets the state more than once during one check (plan:639-655).
- One fact limits the exposure but is not a guarantee: in the real hub, a reconnect's `Context.User`
  passes the cookie validator on its HTTP request (R2:189-194, plan:537-540). However:
  - the plan states the contract at the provider;
  - the provider tests only simulate the hub's calls (plan:886-887);
  - AR-K1 (advisor record :139-141) also names `SetAuthenticationState` calls made by the application.

**Q2. ValidatedAt is taken when the verdict is applied, so the stated bound
`RevalidationInterval + ValidationDeadline` is not kept.**

- The plan never defines `ValidatedAt` or "the principal's last validation". All three places that
  set it read `now` once the verdict exists:
  - sign-in applies `SessionTimes(now, now)` after the claims factory's reads (plan:195-197);
  - the cookie renewal applies `SessionTimes(StartedAt, now)`, and plan:503 does not say whether
    `now` is read before or after the store read;
  - the circuit schedules its next check from `now` after a `Valid` verdict (plan:601).
- B9's proof (plan:614-616: "V is earlier than R (else it would have failed)") holds only if V is no
  later than the moment the store state was read.
- Counter-example, with δ = `ValidationDeadline` and I = `RevalidationInterval`:
  - A check starts at t0, and the reader reads a valid state at t0.
  - The revocation R happens at t0 + 1 s.
  - The result is returned at t0 + δ − 1 s. plan:332-334 accepts it, because it is still inside the
    deadline.
  - Cookie path: V = t0 + δ − 1 s, which is later than R. Requests are accepted without a check until
    V + I, which is about R + I + δ − 2 s. Acceptance therefore runs up to δ past the bound, and the
    first refusal comes at about R + I + 2δ.
  - Circuit path: the next check is at V + I. The verdict comes by about R + I + 2δ.
- The absolute lifetime has the same gap. `CheckLocally` runs before the read (plan:304, :326, :500).
  So a check that spans `StartedAt + AbsoluteLifetime` can still return `Valid`:
  - the cookie path then serves that request and renews it (plan:503);
  - the circuit stays authenticated until the next check that B2 triggers.

  Both paths can therefore pass the cap by up to δ. plan:273-277 says nothing about the moment a
  verdict is applied.
- The fixture cannot produce this case. A released hung read "continues to the real store"
  (plan:415), so it reads the state at release time. A snapshot taken early and returned late is
  impossible, and no planned test covers it.

**Q3. A partial demo creation fails every later boot, and the rollback notes offer a non-fix.**

- The four steps are separate writes: `CreateAsync`, then the marker, then lockout, then `Viewer`
  (plan:716). An unmarked account at `Demo:Email` is refused with `DemoAccount.NotMarked`, and nothing
  is written (plan:719).
- The plan adds `DemoAccount.MarkFailed`, but it does not say what that failure leaves behind
  (plan:725-727).
- plan:679-681 and OQ-9 (plan:882-883) extend today's "heals on restart" to the new writes. Today's
  healing rests on two facts:
  - the loser of a race commits nothing (DemoAccountSeeder.cs:23-24);
  - the next boot converges an existing account with no role (DemoAccountSeeder.cs:85, :113-120).
- Phase 4 removes the second fact for unmarked accounts. So if `CreateAsync` succeeds and then
  `AddClaimAsync` fails (`MarkFailed`), throws, or the process stops, an unmarked account sits at
  `Demo:Email`. Every later enabled boot then refuses with `DemoAccount.NotMarked`.
- A seeding failure stops the host from starting (IdentitySeedingExtensions.cs:23-27, ADR
  0008:129-130). The whole app stays down until someone deletes the account by hand.
- This is a failure of a single seeder. It is not the seeder-against-seeder race that OQ-9 defers to
  (c).
- The later steps do heal. A marked account with no role or with lockout on is converged by the
  plan:717 row.
- Unmarked account left by today's seeder: plan:854-855 offers "set `Demo:Enabled=false`" as a fix.
  - The disabled path deletes only marked accounts (plan:722), and plan:744 pins that behaviour in a
    test.
  - The old unmarked demo account therefore keeps its password and still signs in through both
    doors. That is the opposite of the goal at plan:71-72.
- plan:851-853 says that after a rollback an enabled boot creates the account unmarked. It does not
  say that the next roll-forward then refuses that account with `NotMarked`.

**Q4. Roadmap row :175 would be written as fully closed while its circuit verification is still
pending.**

- plan:789-793 rewrites roadmap :175 as "Closed in PR 7 (a)", with the closes-in cell
  "PR 7 (a) — closed". The row states the bound for deletion, stamp change, role change and demo
  disable.
- The rest of the plan leaves that verification open:
  - plan:19-23 and :43 put the live-circuit, dropped-transport, reload and new-tab checks and the
    invoker in (b);
  - OQ-11 (plan:886-887) says the provider tests only simulate the hub's calls (AR-C6).
- In (a), the cookie path is tested end to end. The circuit path is tested only at provider level.

**Q5. "At most one store read per cookie per interval" is stated without its scope, and the 15-minute
access token is stated as a fixed property.**

- The claim appears at plan:96 (the db-reviewer row) and plan:536 (a test name).
- The validator decides "due" from the request's own ticket (plan:501-502), and nothing coordinates
  concurrent requests. So N requests in flight with the same due cookie each read the store, for
  example:
  - a page and its assets;
  - an enhanced-navigation fetch together with a `/_blazor` reconnect;
  - several tabs.
- Re-executed requests may also read twice. `UseStatusCodePagesWithReExecute` (Program.cs:171, with
  `createScopeForStatusCodePages: true`) and `UseExceptionHandler` (Program.cs:152, with
  `createScopeForErrors: true`) re-run `UseAuthentication` (:186) in a new scope. UNVERIFIED. To settle
  it, count reads for one due request to an unmatched page path.
- The plan signs these tests in through `CookieAuthHelper`'s client (plan:519-520), so the plan:536
  test's requests go one after another through one cookie container. It proves only the sequential
  case.
- Access token, plan:69 "(at most 15 minutes)":
  - the value is `Jwt:AccessTokenMinutes`, 15 in src/Envanex.Web/appsettings.json:19;
  - the test factory pins 15 (EnvanexWebApplicationFactory.cs:63);
  - JwtOptionsGuard.cs:30 checks only that it is positive;
  - `ClockSkew` is zero (JwtAuthenticationExtensions.cs:100).
- The same fixed figure appears at plan:112 (ADR item), plan:750-751 (test) and plan:796 (roadmap
  :174 text).
- The plan:750 test is named "…ShouldStillReadUntilItExpires" but runs on the real clock, so it cannot
  observe the expiry.

**Q6. The branch base is stated wrongly and the PR base is not stated.**

- plan:51 says "from `main`" and names no PR base. The evidence says otherwise:
  - The caller's range starts at 1286ea1.
  - The advisor record calls 1286ea1 main and says that "chore/pr7-research adds only research files"
    (advisor record :10-11).
  - The research files name chore/pr7-research as their branch (R2:13-14, R3:14-15, corrections
    :11-12).
- `/pr` opens the PR against main (pr SKILL.md:102). The gate's files list is
  `git diff --name-only main...HEAD` (gate.sh:206).
- As planned, the PR therefore carries chore/pr7-research's commits into the squash commit titled
  `feat(auth)`.
- `/pr` forbids force-push (pr SKILL.md:115-117). If chore/pr7-research merges first, this branch can
  only take main by a merge.
- UNVERIFIED. To settle it, run `git merge-base main HEAD`, `git log --oneline main..HEAD` and
  `git branch -a --contains 259b12b`.

**Q7. After (a) merges, the roadmap would be inconsistent.**

- Rows :174, :175 and :204 would cite "PR 7 (a)" (plan:789-799), and nothing in the roadmap defines
  that label:
  - the PR table has a single row 7 (roadmap:62);
  - earlier split PRs are recorded as their own rows 5a, 5b, 6a and 6b (roadmap:54-57).
- roadmap:73-74 says that PR 7 starts with a design phase, and :210 says "PR 7 — design phase first".
  But (a) would merge first, with no design phase.
- :173, :205 and :209 would still say only "PR 7", without saying which slice closes them.
- To be consistent, Phase 5 would have to record three things:
  - what PR 7 (a) is, as a row or a sentence in the PR 7 section;
  - the order change, amending :73-74 and :210;
  - which slice closes the remaining blocker rows.
- That conflicts with the non-goal at plan:79-80 and with the check at plan:820.
- Under OQ-12's current assumption, Phase 5 must not use the undefined label and must not contradict
  :73-78 or :210. Whether to record the split is the human's decision.

**Q8. The lock's kind is not named, nothing says no await happens inside it, and re-entry is not
handled.**

- B4 (plan:605-606) says only "under one lock".
- AR-C5 (advisor record :78-79): `SetAuthenticationState` raises `AuthenticationStateChanged`
  synchronously. B1 (plan:596-598) handles that event in the provider itself.
- So when B3 or B4 sets the anonymous state, the B1 handler and every other subscriber run inside the
  lock:
  - With `System.Threading.Lock` or a monitor, the handler re-enters the lock. Learn's Lock page says
    a thread "can enter a lock multiple times before exiting it, such as recursively". The handler
    then changes the generation and the run's cancellation source while B4's own sequence is still
    running.
  - With `SemaphoreSlim`, which has no owning thread, the handler would deadlock the thread. This is
    by reading and UNVERIFIED; a test that applies an anonymous verdict under such a lock would show
    it.
- Learn's Lock page also requires that no `await` falls between enter and exit.
- The base class writes its state field before it raises the event (AR-C5). A hub-side set
  (`SetCircuitUser`, AR-C6) writes that field outside the provider's lock, and only then does its B1
  handler wait for the lock.
- A run that holds the lock during that window still sees its generation as current. It then
  overwrites the newer state with an anonymous one.
- So K1's false sign-out after a reconnect (R3 question 10) survives, in a narrower window.

### Slicing rationale: each moved item against what it cites

- **Supported:**
  - forwarded-headers trust (T1:577-584: only the real host settles the address form and the header
    shape);
  - limiter partitions "designed with L1" (R2:45);
  - the 429 page class (R2:44);
  - the 429 hub and asset class (R2:863);
  - the error pipeline (decision 3 at R2:31, roadmap:201 "when the UI gets its second screen", R3
    question 34);
  - the key ring (R2:477-482, R2 question 9);
  - CSP (R2:1106-1114, R3 U9 and U10);
  - the live verification of S2 (R2:294-295, :396-400);
  - the invoker in (b) (R3:49);
  - rationale (1) (ADR 0008:195-200, roadmap:175);
  - rationale (3) (T1:650-665, R3 U9).
- **plan:38 (retry and boot resilience).** ADR 0008:212-213 says boots need the database "with no
  retry policy". It does not say that the budget depends on the hosting candidate. That dependency is
  stated at R2:700-708, R2:972-980, T1:336-346 and in AR-C8 (advisor record :114-124).
- **plan:41 (rotation).** The dependency on the password decision is supported (visual note :84-86,
  R2:634-636). "Ships with the one-click form" is in none of the cited files. It is a proposal and is
  not marked as one.
- **plan:34 ("sized on (b)'s request profile").** R2:801-803 names three inputs. One of them, the
  traffic profile, is the human's input, not (b)'s (C3.6, corrections :368-369).
- **plan:42 (D3 to (c)).** Deferring the race is supported (R2:43, T1:540-563). But its premise,
  "heals on restart", does not hold for Phase 4's new writes (Q3).
- **plan:9.** "decision 1" there is T1's #16 decision (T1:31). Everywhere else the plan uses
  "decision 1" for R2's lockout decision (R2:29).

### Other findings

- **F1. On the shared session host, tests can pass or fail because of another code path.**
  - One set of counters covers every reader call on the host: `CallCount`, `LastToken`, the numbered
    `WaitForCallAsync` and `LastReadCompletion` (plan:407-418). The clock is shared and only moves
    forward (plan:441-443).
  - Several other code paths can bump those counters and overwrite `LastToken`:
    - a provider whose scope an earlier test left undisposed, whose timer fires when a later test
      advances the clock;
    - a hung read that `Reset()` releases to the real store (plan:415, :417);
    - concurrent cookie requests.
  - Affected are the "reads once" and "does not read" assertions (plan:522-523, :528, :536, :633,
    :647-648) and the token assertions (plan:382-383, :533, :654).
  - Phase 4 makes every `Demo:Enabled=false` boot delete marked accounts (plan:721-722). Every test
    host pins `Demo:Enabled=false` (EnvanexWebApplicationFactory.cs:76), and the session host boots
    lazily on first use (plan:208-210).
  - So in a `DemoDisableRevocationTests` case, the session host's first boot can delete the demo
    account that the case just enabled. The refusal tests (plan:764-766) would then pass because of
    that boot, not because of the test's own disable. None of plan:762-766 names a positive control.
  - Identity stamps lockouts on the system clock (IdentityServiceTests.cs:105-106,
    IdentitySeeder.cs:139-141). A decision-1 case locks its user for 15 real minutes, so a later case
    that reuses that user fails to sign in.
- **F2. The plan prescribes a deadline timer that is registered after the read starts.**
  - `WaitAsync(deadline, timeProvider, …)` (plan:332-333) can only be called on the read's task, so
    its timer starts after the reader has been invoked.
  - On the HTTP and circuit paths, a test thread that waits for the read call (plan:414) and then
    calls `Clock.Advance(ValidationDeadline)` can advance before that timer exists. A non-cooperative
    read then never reaches its deadline, and the test hangs or fires late.
  - Measuring the deadline from a later instant than the check's start is the same anchoring problem
    as in Q1.
  - UNVERIFIED at run time. To settle it, run the plan:531 cookie deadline test in a loop.
- **F3. Developer-local configuration can reach the test hosts.**
  - The factory pins `Demo:Enabled` because the Development host loads user-secrets
    (EnvanexWebApplicationFactory.cs:73-76, Envanex.Web.csproj:26,
    DevelopmentEndpointExemptionTests.cs:23, :39). It pins `Jwt:*` so the factory cannot change the
    lifetimes (:56-65).
  - The plan pins no `Auth:Session` key, so by reading:
    - an `Auth:Session` user-secret reaches the Development host, and an invalid pair stops it at the
      guard (plan:251-254);
    - an `Auth__Session__*` environment variable reaches every host. That includes the session host,
      whose tests hard-code offsets that assume a 30-minute interval (plan:639-645).
  - UNVERIFIED. To settle it, set `Auth__Session__RevalidationInterval=00:01:00` in the shell and read
    `IOptions<EnvanexSessionOptions>` from the session host in a test.
- **F4. The plan:545 test is not a protecting test where the plan puts it.**
  - `CookieSchemeOptionsTests` uses the shared host (CookieSchemeOptionsTests.cs:63-68), whose
    `TimeProvider` is `TimeProvider.System` (IdentityInfrastructureExtensions.cs:33-34).
  - `AuthenticationSchemeOptions.TimeProvider` is a nullable property, "Used for testing" (Learn).
    Whether the framework fills it from DI is UNVERIFIED. So whether the shared-host case goes red
    when plan:473's line is removed depends on unread framework code.
  - Run on the session host, the case protects either way.
- **F5. M6 (plan:838) is not caught by the test plan:838 names.**
  - plan:528-529 sends a request every half interval, so renewals fall at S + 30k minutes. The first
    request past the 12-hour cap, at S + 720, is therefore due.
  - `EvaluateAsync` then runs its own `CheckLocally` (plan:304) and returns `LifetimeExceeded`
    without a read. That happens whether or not the per-request `CheckLocally` exists, so M6
    survives.
- **F6. Branches with no test that reaches them.**
  - B6 and EventId 3201 (plan:610-611). `EvaluateAsync` turns every store outcome into a verdict
    (plan:304-306), and plan:656 reaches `StoreFailed`, a B3 verdict. Nothing in the plan makes an
    exception escape a check, and "fails closed" is undefined if `SetAuthenticationState` is what
    threw.
  - The aborted-request cancellation that propagates (plan:510).
  - `MarkFailed`, `LockoutUpdateFailed` and `DeleteFailed` (plan:726-727). ADR 0008:225 records the
    same gap for `AddToRoleFailed`.
  - A superseded run that receives `Valid` must not schedule another check (plan:606-607 "whatever it
    is"). plan:652 covers only the late `Valid` after the deadline.
  - B7's unsubscribe (plan:612).
  - The log contracts: EventIds 3001, 3002 and 3003 (plan:334-340), 3101 (plan:508) and 3201, "no
    Error log" (plan:608-609), and "user id only" (plan:341). `SessionTestHost` has no log sink
    (plan:393-405), and the existing capture records no EventId (IdentityServiceTests.cs:269, :315).
  - Static assets. With a revoked, due cookie, the validator now reads the store and signs out on an
    asset request (plan:96), so the asset surface changes behaviour (R2:47 framework). The
    plan:537-540 Theory covers only `/_blazor`.
- **F7. The verdict for a cooperative store at the deadline is unspecified.**
  - At the deadline, the deadline-linked token cancels the real command (plan:331). The reader then
    throws an `OperationCanceledException`, which is "a reader exception other than the caller's
    cancellation", so the verdict would be `StoreFailed` with Error 3002.
  - That races `WaitAsync`'s own timeout, which gives `DeadlineExceeded` with Warning 3001.
  - The plan does not say which outcome wins, and no test uses `Hang(observeToken: true)` (plan:412).
    Which wins at run time is UNVERIFIED; such a test would settle it.
- **F8. plan:97 says the circuit's read frequency is unchanged. It is not.**
  - B2 reads at once whenever an overdue principal is set (plan:599-600). The base class waited a full
    interval after every restart (advisor record :82-83).
  - The premise for "db-reviewer not required" is therefore wrong.
- **F9. Index coverage for `GetUsersForClaimAsync` (plan:98) is not stated.**
  - `ClaimType` and `ClaimValue` are `nvarchar(max)`, and the only index is `IX_AspNetUserClaims_UserId`
    (InitialIdentitySchema.cs:89-90, :190-192).
  - So every boot scans `auth.AspNetUserClaims`, with the demo on or off. The plan does not say it
    accepts this scan.
- **F10. Assumptions the plan follows but does not state:**
  - `IdleTimeout` applies only to the cookie (plan:471), and the verdict has no idle term
    (plan:60-61). An open circuit therefore stays signed in up to `AbsoluteLifetime` after the cookie
    has idled out. OQ-8 (plan:881) covers only the absolute lifetime.
  - Deletion against a process that is still serving (R2:664): a login between the credential check
    and `IssueAsync` hits the foreign key and gets a 500. OQ-6 and OQ-9 do not mention it.
  - The OQ-3 and OQ-4 rationale (plan:867-873) leaves out a consequence on candidate (b), the pausing
    database. Fail-closed signs an idle circuit out at its next check, and a cookie that returns
    during a resume is rejected (corrections :217-228, R2:254, :342).
  - Under OQ-5, adding a role also signs the user out (plan:375). `SecurityStampValidator` would
    refresh the roles instead (R2:202, :310).
  - R3 question 10 (is AR-K1's false denial fixed or accepted?) is answered by B4 without an OQ.
- **F11. Vague enough that the coder would have to guess:**
  - plan:201: `services.Configure<EnvanexSessionOptions>(...)` without its argument. If the section is
    bound again, `IOptions` can differ from the instance the guard checked and that plan:471 used.
  - plan:716-717 say "none or `Viewer`-only", while plan:722 says "`Viewer`-only or no role". It is
    unclear whether an enabled boot deletes another marked account that holds no role.
  - plan:716 does not order "delete the others" relative to the creation.
- **F12. `/pr` would not enforce the planned db-reviews.** plan:90 answers the "Touches schema?"
  question with "No schema change and no migration", while plan:95-98 require db-reviewer for three
  phases. pr SKILL.md:61-65 requires db-review files only when that answer is yes, or when a changed
  path is under `db/`, `Migrations/` or `Persistence/`. This plan touches only `Identity/`.

## Required changes

1. **Q1, the circuit verdict deadline.**
   - Guarantee that the latest moment by which a verdict is applied for a principal never moves
     later. This must hold across any number of state sets that carry no newer `validated_at`. The
     plan chooses the mechanism.
   - Restate B2 and B9 to match.
   - Add a deterministic test, for example
     `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline`:
     - fake clock, and the reader in `Hang(observeToken: false)`;
     - set an overdue principal at T, then set it again at T + δ/3 and T + 2δ/3, calling
       `WaitForCallAsync` before each set;
     - advance to T + δ;
     - assert the state is anonymous by T + δ, and that the number of outstanding reads is the bound
       the plan states.
   - Add the same case with a slow cooperative store.
2. **Q2, the meaning of ValidatedAt.**
   - Define `ValidatedAt` and "last successful check" as the instant the check began, captured before
     the store read starts and floored to the second.
   - Pin plan:196, :503 and :601 to that instant.
   - State the absolute-lifetime precision for each path: re-check `HasOutlived` when a verdict is
     applied, or state the δ slack.
   - Add a `SessionReaderControl` mode that reads the real store at once and holds the result until
     released.
   - Add three tests:
     - cookie: change the stamp between the read and a release at δ − 1 s. `ReadAuthTicket` shows
       ValidatedAt = check start, and a request at check start + I is checked and refused;
     - circuit: the next read comes at check start + I, and the circuit is anonymous by check start
       + I + δ;
     - a check that spans the absolute cap.
3. **Q3, partial creation.**
   - Make the four creation writes atomic, or give a recovery path that can never adopt an account
     the seeder did not create. One option is one transaction on the scope's
     `EnvanexIdentityDbContext`. Note that a later retrying strategy must wrap that transaction
     (R2:990-996).
   - Fail each step by an `IdentityResult` failure and by an exception, through a test-only
     `UserManager` subclass in `DemoSeederProvider` (the `CountingUserManager` pattern). The steps are
     `AddClaimAsync`, `SetLockoutEnabledAsync`, `AddToRoleAsync`, and the deletion of other marked
     accounts.
   - Each such test asserts that no unmarked account remains and that the next normal enabled boot
     converges.
   - Add those files to Phase 4's Files list.
   - Restrict the race OQ-9 accepts, and the rewritten remarks at plan:679-681, to seeder against
     seeder.
4. **Q3, existing accounts.**
   - Replace plan:854-855 with an explicit migration procedure for an unmarked demo account:
     - how it is identified (the account at `Demo:Email`, holding `Viewer` or no role);
     - how it is deleted, with its roles, claims and refresh tokens removed by cascade;
     - then an enabled boot.
   - State that `Demo:Enabled=false` leaves such an account live.
   - Add the rollback-then-roll-forward consequence to plan:851-853.
5. **Q4, roadmap :175.** Rewrite plan:789-793 so that :175 separates three things:
   - what (a) implements and tests: the cookie end to end, the circuit at provider level;
   - what (b) must still verify (plan:19-23), with its tests named;
   - a closes-in cell that stays open for the pending part.
6. **Q5, reads per cookie.**
   - Either add coordination of concurrent reads with its own concurrency test, or restate plan:96 and
     rename the plan:536 test with the true scope.
   - Add a test that sends N parallel requests with one due cookie and asserts the count the plan
     states.
   - Settle and state the re-execution case.
7. **Q5, the access token.**
   - Write the token lifetime as `Jwt:AccessTokenMinutes`, 15 in appsettings.json:19 today, at
     plan:69, :112, :750-751 and :796.
   - Rename the plan:750 test, or define how it shows the expiry.
8. **Q6, branch and PR base.** At plan:51, state:
   - the real base: chore/pr7-research at its SHA;
   - the PR base: main;
   - how the research commits reach main: either merged first, after which main is merged into this
     branch with no force-push, or carried in this PR and said so in the PR body and in the
     whole-branch review's range.
9. **Q7, roadmap consistency.** For each answer to OQ-12, give Phase 5's text, Files list, non-goal
   (plan:79-80) and validation (plan:820), so that the roadmap stays consistent after (a) merges. As it
   stands, Phase 5 must not use an undefined "PR 7 (a)" label, and it must not contradict roadmap
   :73-78 or :210.
10. **Q8, the lock.**
    - Name the lock's kind, and state that nothing awaits inside it.
    - Specify the order of field updates, so that the re-entrant B1 call is safe and starts no run for
      the anonymous state.
    - State how an external `SetAuthenticationState` is ordered against B4.
    - Test the re-entrant application of an anonymous verdict: no deadlock, no run started,
      `CurrentRun` completes, and a later state set starts a run.
    - Test the external-writer race. If no deterministic test exists, record the race as argued, not
      tested.
11. **Rationale citations.**
    - Fix the citations at plan:38, :34 and :41: cite R2:700-708 and the other dependency sources for
      plan:38, credit the traffic profile to the human at plan:34, and mark "ships with the one-click
      form" as a proposal at plan:41.
    - Correct plan:42's premise to match change 3.
    - Disambiguate "decision 1" at plan:9.
12. **F1, isolation on the shared host.**
    - Record reads per call, keyed by user id, and make each assertion filter on its own user.
    - Make every test dispose its provider scopes.
    - Make `ResetControls` wait for released reads to finish.
    - Boot the session host inside `GetSessionHost()`, before any test writes.
    - Give the demo-disable tests a positive control between enable and disable: sign-in works,
      refresh answers 200, the cookie is accepted and the circuit is authenticated.
    - Give each lockout case its own user.
13. **F2, the deadline timer.**
    - Require one absolute deadline, captured before the reader is invoked, with every timer
      registered before the read starts.
    - Update M2 accordingly.
14. **F3, test configuration.**
    - Add `tests/Envanex.IntegrationTests/Fixtures/EnvanexWebApplicationFactory.cs` to Phase 1's Files,
      pinning the four `Auth:Session` keys at the shipped values. The overrides stay last.
    - State that the tests take their times from `host.Options`.
15. **F4, the TimeProvider test.**
    - Run plan:545 on the session host, asserting reference equality with `host.Clock`.
    - Add a mutation row that removes plan:473's line.
16. **F5, M6.** Pin plan:528-529's schedule, so that the first probe past the cap comes less than one
    interval after the last renewal.
17. **F6, untested branches.**
    - Name a test, or record "unreached" as ADR 0008:225 does, for each branch listed.
    - Add a log sink that records EventIds to `SessionTestHost`, and add it to Phase 1's Files.
18. **F7, the cooperative store.**
    - Classify a reader cancellation caused by the deadline as `DeadlineExceeded`.
    - Add `EvaluateAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded`.
19. **F8, Phase 3's query frequency.** Correct plan:97, and state whether db-reviewer runs on Phase 3.
20. **F9, the claims scan.** State the `auth.AspNetUserClaims` scan at plan:98 as accepted and
    explain why.
21. **F10, unstated assumptions.**
    - State the five assumptions listed in F10 as OQs, or extend the existing OQs to cover them.
    - Add the candidate (b) consequence to OQ-3 and OQ-4.
22. **F11, vague specification.** Specify plan:201's argument, plan:716-717's wording about accounts
    with no role, and the order of the deletion at plan:716.
23. **F12, the db-review gate.** Answer the "Touches schema?" question at plan:88-91 so that /pr's
    precondition 7 requires the db-review files the phase table requires.
