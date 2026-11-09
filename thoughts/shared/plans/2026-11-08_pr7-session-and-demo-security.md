## Slicing rationale

Labels: (a), (b) and (c) in the research, the advisor records and the plan review are the roadmap rows
7a, 7b and 7c that Phase 5 adds (H7). This plan uses 7a, 7b and 7c.

1. 7a before 7b. Cookie revalidation must exist before data sits behind the cookie (ADR 0008:195-200,
   roadmap :175); 7b's Products grid puts it there. The circuit's one write point, verdict, deadline,
   late-result rule and anchored clock (AR-C5, AR-C6, AR-K1, AR-K2) must exist before any circuit, so
   none runs on `main` with the K1 overwrite. 7b's login-card states (session ended, demo) and demo badge
   build on 7a.
2. 7b before 7c. Limiter limits and exemptions take 7b's request profile among their inputs (R2 L2,
   R3 U10); CSP acceptance needs 7b's flows (U9); the collation is chosen in 7b before 7c creates the
   database (topic-3 record §2); #16's evidence needs the final package graph (T1 decision 1, T1:31), so
   it runs in 7c, after the shells decision and the last package change. In this plan "the lockout
   decision" always means R2 decision 1 (R2:29), never T1's decision 1.
3. Host facts (L1 address form, HSTS, ICU, CSP delivery, WebSockets per tier, key-ring path) exist only
   on the restricted deploy; verifying them is 7c's named steps before the public opening.

Verdict: the candidate fits; only items move (next section). The phase rule shapes plans, not slices:
7b and 7c each need two consecutive plans inside their slice.

U1 with S2. 7a adds no interactive component; 7b adds the first, on the Products page (visual decision
5) under whichever U1 option is chosen, with the Playwright harness. In 7a, `CircuitSessionRevalidationTests`
and `CircuitStateWriteTests` prove, at provider level on a fake clock, the verdict, the deadline, the
token, the late-result discard, the clock anchored to the session's last validation and the one write
point, through the call the hub and static rendering make,
`IHostEnvironmentAuthenticationStateProvider.SetAuthenticationState` (AR-C6; H2, advisor reading not yet
in a record); `CookieSessionRevalidationTests` prove that `/_blazor` requests pass the cookie validator.
7b's live tests must show a revocation reaching an open circuit within
`RevalidationInterval + ValidationDeadline`, also after a dropped transport and after a reload or a new
tab, the hub setting the state through the provider on start, reconnect and resume, and the invoker
denying after the flip. They are named here so 7b's plan inherits them; 7b may refine a name, never drop
a case:

- `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline` (Theory: stamp change,
  role removal, role addition, deletion, demo disable)
- `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`
- `LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound`
- `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider`
- `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall`

Not verifiable before that component: that the hub makes those calls in this app, the visible flip, the
reconnect UI, the invoker in a live circuit, the transport on the target (C1.4).

Order change: roadmap :73-78 and R3's draft order put design and shell first. 7a goes first because of
(1); the visual design is decided (2026-11-07), only its implementation waits, and 7a needs none of it.
Phase 5 records the split and this order in the roadmap (H7).

## Where the moved items go

Relative to the candidate's topic-based split. Everything else stays in its topic's slice.

| Item | Source | Candidate | Goes to | Why |
|---|---|---|---|---|
| Forwarded-headers trust, tripwire deletion | R2 L1 | 7a | 7c | The trust model rests on real-host evidence (T1:577-584); real-path verification is a restricted-deploy step (condition) |
| Global limiter partitions and exemptions | R2 L2 | 7a | 7c | Designed with L1 (R2:45). Its numbers need three inputs (R2:801-803): Radzen's asset count, from 7b; the transport per OS, from topic 1 and 7c's host; and the traffic profile, which the human supplies (C3.6, corrections :368-369) |
| 429 page/form class content | R2 L3 | 7a | 7b | It is the login card's state (framework) |
| 429 hub/asset class | R2 L3 | 7a | 7c | Decided with L2's exemptions (R2:863) |
| Error pipeline: API ProblemDetails, bodiless 4xx, `/status/{0}`, Turkish `/Error` | R2 E1, R3 U7 | 7a | 7b | One error-handling phase holds decision 3's criterion beside the pages it renders (roadmap :201) |
| Retry strategy, boot resilience | R2 E2, T1 H3 | 7a | 7c | The budget depends on the hosting candidate (R2:700-708, R2:972-980, T1:336-346, AR-C8). ADR 0008:212-213 records only that boots run with no retry policy |
| Data Protection key ring | R2 S5 | 7a | 7c | Depends on OS and candidate (R2:477-482, R2 q9) |
| CSP | R2 H1 | 7a | 7b | Needs Radzen's facts (U10) and browser acceptance (U9) |
| Rotating an existing demo account's password | R2 D2 | 7a | 7b, gated on OQ-1 | Depends on the password decision (visual note :84-86, R2:634-636). That it ships with the one-click form is this plan's proposal, not a cited fact |
| Demo seeder-against-seeder race | R2 D3 | 7a | 7c | Deferring it is supported (R2:43, T1:540-563): its handling depends on the restart model. Premise corrected: the loser's lifecycle transaction rolls back and its boot fails, and the next boot converges (Phase 4, H3). A single seeder's partial writes are not this item; Phase 4's one transaction closes them |
| A refresh rotation racing its user's deletion | R2 D3 (seeder against the serving process), H10 | 7a | 7c | Which failure EF Core reports is UNVERIFIED, and the window belongs to 7c's restart model and retry strategy (section Deletion while serving) |
| Live-circuit verification of S2 | R2 S2 | 7a | 7b | Needs the first interactive component and a browser (R2:294-295, :396-400) |

The invoker (R3 U2) stays in 7b, first among its grid phases (R3 framework: before the grid).

## Review response

Answers `thoughts/shared/reviews/2026-11-08_feat-pr7-session-security-plan-review.md` (NEEDS_REVISION on
`072fd8d`), one row per required change, in the review's order. "Governs" names the human's decision of
2026-11-08 (H1 to H10) or "planner".

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| 1 | Q1: the circuit's latest verdict moment never moves later across state sets; restate B2, B9; repeated-set tests | H1 | met | Session bound (latest verdict moment; the pending-task bullet); Phase 3, B2, B3, B8, B9 | Phase 3: `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline`, `Provider_WhenTheStateIsSetRepeatedlyDuringASlowCooperativeCheck_ShouldStillSignOutByTheFirstChecksDeadline`, and B2's pending-task cases (`Provider_WhenAPendingStateTaskCompletesAfterItsLatestVerdictMoment_ShouldStayAnonymous` and the four beside it); M13, M14, M26 | As suggested. The mechanism is the anchor: a generation's latest verdict moment is its principal's `ValidatedAt + I + δ`, never the time of the set, so a set may start a read but cannot move the moment; B8 states the outstanding-read bound the test asserts. A state task that has not completed at the set grants nothing, so the moment cannot depend on when a task completes |
| 2 | Q2: `ValidatedAt` is the check start, floored; pin sign-in, renewal, circuit; absolute-lifetime precision per path; hold mode; three tests | H1 | met; the cap part differently | Session bound; Phase 1, C2, C4, C8 and `CookieSignInService`; Phase 2, behaviour 3-4; Phase 3, B3-B4; fixture `SnapshotAndHold` | Phase 1 `CheckAsync_ShouldReportTheCheckStartFlooredToTheSecondAsValidatedAt`; Phase 2 `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater`, `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject`, `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession`; Phase 3 `Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval`, `Provider_WhenACheckSpansTheAbsoluteLifetime_ShouldSignTheCircuitOutAtTheCap`, `Provider_WhenAValidVerdictIsAppliedAtTheCap_ShouldSignTheCircuitOutInstead`; M5, M10, M17 | The review offered "re-check `HasOutlived` when a verdict is applied, or state the δ slack". H1 excludes the slack and holds that an application-time re-check alone is not enough: the circuit signs out at the cap without waiting, an in-flight check stops waiting at the earlier of its deadline and the cap, and a Valid at or after the cap is refused on both paths |
| 3 | Q3: atomic creation, or a non-adopting recovery; fail each step both ways; next boot converges; OQ-9 narrowed | H3 | met | Phase 4, Lifecycle transaction; Phase 4 Files (`FailingDemoUserManager`, `DemoSeederFailure`); OQ-9 | Phase 4 theories `SeedAsync_WhenAnEnabledBootFailsAtAStep_ShouldRollBackEveryWriteAndARetryShouldConverge` (5 steps x 2 kinds), `SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge` (2 kinds); `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext`; M21 | The review's option (one transaction on the scope's context), widened: the deletions of other marked accounts and the disabled boot's deletions are lifecycle writes too, so they are in the transaction and in the failure theory |
| 4 | Q3: procedure for an unmarked account; `Demo:Enabled=false` leaves it live; rollback then roll forward | H4 | met differently | Phase 4, Unmarked accounts; Rollback notes | `SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailWithNotMarkedAndChangeNothing`, `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail`; M18, M19 | The review described how such an account is deleted. H4: no code path adopts or deletes it; the procedure verifies it by its Id and deletes it only with the human's separate approval at that time; this plan grants no permission to delete data. The 7c precondition is added |
| 5 | Q4: roadmap :175 separates 7a's tested part, 7b's pending tests and an open closes-in cell | H7 | met | Phase 5, row :175 | Phase 5 Validation (Grep checks) | — |
| 6 | Q5: reads per cookie: coordinate or restate; N parallel requests; re-execution settled | H8 | met differently | DB review, Phase 2 row; Phase 2, Read guarantee | `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce`, `Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore`, `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass`, `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass` | H8 rules out a shared cache and coordination, so the guarantee is restated per authentication pass, with both re-execution paths tested |
| 7 | Q5: the token lifetime as `Jwt:AccessTokenMinutes`; the plan:750 test | planner | met | Goal; Session bound, "Not covered"; ADR coverage; Phase 4 test; Phase 5 row :174 | `DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime` | Renamed and redesigned: it shows the token still reads after the disable and that `exp - iat` equals the host's `Jwt:AccessTokenMinutes`; the expiry itself is `AuthPipelineTests.ProtectedEndpoint_WithAnExpiredBearerToken_ShouldReturn401ProblemJson` (AuthPipelineTests.cs:92). Observing the expiry on a fake clock would need bearer validation on the host's `TimeProvider`, out of scope |
| 8 | Q6: the real base, the PR base, how the research commits reach `main` | H6 | met | Plan header; Pipeline and order, step 7 | The human runs `git merge-base main HEAD` (expected `1286ea1`) before the PR-end sequence | H6 chooses the review's second option: carried in this PR, said in the PR body and in the whole-branch review's range |
| 9 | Q7: Phase 5 keeps the roadmap consistent; non-goal and check rewritten | H7 | met | Phase 5 (Files, texts); Non-goals; Phase 5 Validation | Phase 5 Grep checks | Phase 5 records the split as rows 7a, 7b and 7c and the order change; the label "PR 7 (a)" is never written |
| 10 | Q8: lock kind, no await, field order, external writer, re-entrant test, race test | H2 | met differently | Phase 3, B1, B2, B4, B10, B11, B12; Phase 3 Files (Program.cs: no interface registration); Fixtures `SessionTimeProvider` (`BlockNextReadUnder`, `RecordReadsUnder`, `AdvanceOnNextReadUnder`) and `ProviderLockProbe` | Phase 3 `CircuitStateWriteTests` (eight cases, each with the evidence standard stated there); `StaticRender_ShouldWriteTheAuthenticationStateOnce`, `TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider`; M15, M16, M24, M25, M27 | Under H2 the provider owns `SetAuthenticationState` and does not subscribe to its own event, so the re-entrant B1 call of the review no longer exists. The races are tested deterministically without a seam in `src/`: the test finds the provider's lock by reflection; the test clock blocks or advances only a read made while the reading thread holds that lock and records every such read in order; a writer runs on a dedicated thread observed in a blocked wait state; the test holds the lock itself to place a write at a delivery's exit. B10 now separates what the write order and the notification order guarantee and claims only what the delivery loop supports. The interface registration is removed, because static rendering would then write the state twice (advisor reading). The one test-facing member is `CurrentRun` (B12), justified there |
| 11 | Citations at plan:38, :34, :41; plan:42's premise; "decision 1" at plan:9 | planner; plan:42 under H3 | met | Slicing rationale (2); Where the moved items go, rows "Global limiter", "Retry strategy", "Rotating", "Demo seeder-against-seeder race" | — | — |
| 12 | F1: isolation on the shared session host | planner | met | Phase 1, Fixtures and the shared-host rules; Phase 4, `DemoDisableRevocationTests` | Fixture contract (per-user records, `ResetAsync` awaits released reads, host booted in `GetSessionHostAsync`); a positive control in every demo-disable case; one user per lockout case | — |
| 13 | F2: one absolute deadline, every timer registered before the read | H1 | met | Phase 1, C4-C5 | `CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded`; M2 | M2 rewritten for the new rule |
| 14 | F3: pin the four `Auth:Session` keys; tests take their times from `host.Options` | planner | met, wider | Phase 1 Files (`SessionSettingPins` and three factories); shared-host rules | `SessionAppSettingsTests.TestHost_SessionOptions_ShouldEqualTheShippedValues` | The review named `EnvanexWebApplicationFactory`; `RateLimitedWebApplicationFactory` and `LoginRateLimitedWebApplicationFactory` are separate `WebApplicationFactory<Program>` subclasses (RateLimitedWebApplicationFactory.cs:11-50, LoginRateLimitedWebApplicationFactory.cs:14-49) that an `Auth__Session__*` variable would reach as well |
| 15 | F4: the `TimeProvider` test on the session host; a mutation removing plan:473's line | planner | met differently | Phase 2 Files (contingency); Mutation proofs M11 | `CookieOptions_ShouldUseTheHostsTimeProvider` | Learn states the scheme options' `TimeProvider` "can be set directly or by registering a provider in the dependency injection container" (ISystemClock is obsolete, ASP.NET Core 8 breaking change). plan:473's line is therefore dropped, and a mutation that removes it would survive by design. M11 sets the option to `TimeProvider.System` instead, the regression that splits the clocks. If the test is red without the line, the coder adds it in the exact form given and reports |
| 16 | F5: pin the cap test's schedule | H1 | met | Phase 2, the cap test | `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore`; M9 | — |
| 17 | F6: a named test, or "unreached" with its reason, per branch; an EventId sink | planner | met | Phase 1 Fixtures (`CapturingLoggerProvider`); each phase's tests; Phase 1 C6; Phase 3 B6 (its two sources) and "Unreached or argued" | Named per branch in Phases 1-4; B6's sources: `Provider_WhenTheStateTaskIsFaultedOrCancelledAtTheSet_ShouldPublishAnonymousAndLogTheError`, `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun` | — |
| 18 | F7: a reader cancellation caused by the deadline is `DeadlineExceeded` | H1 | met | Phase 1, C7 (classification order) | `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded`; M4 | — |
| 19 | F8: Phase 3's query frequency; db-reviewer on Phase 3 | H5 | met | DB review, Phase 3 row | `db-review-phase3` file | — |
| 20 | F9: the `auth.AspNetUserClaims` scan accepted, with its reason | H5 | met | DB review, Phase 4 row | `db-review-phase4` file | Accepted under the current demo scale, subject to the db-reviewer's evaluation |
| 21 | F10: the five unstated assumptions; candidate (b) in OQ-3 and OQ-4 | H9, H10 | met; one part deferred | Session policy; Deletion while serving (every row); OQ-3, OQ-4, OQ-5, OQ-8, OQ-11 | Role-addition cases (Phases 1-3); Phase 4 `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`, `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`, `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldShowTheLoginErrorAndSetNoCookie`, `LoginApi_WhenTheUserIsDeletedInsideTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`, `LoginForm_WhenTheUserIsDeletedInsideTheCredentialCheck_ShouldShowTheLoginErrorAndSetNoCookie` | The credential check's own writes are closed in this slice, tested through a test-only `UserManager` that deletes the user just before each write. Deferred to 7c: the refresh rotation that races a deletion. Reason: which failure EF Core reports is UNVERIFIED, and the window belongs to 7c's restart model and retry strategy. Closing verification: the interceptor test named in Deletion while serving. Phase 5 adds its known-gap row |
| 22 | F11: plan:201's argument; the no-role wording; the deletion order | H3; planner for plan:201 | met | Phase 1 Files (`JwtAuthenticationExtensions`); Phase 4, Outcome table and Order | `SessionAppSettingsTests`; `SeedAsync_WhenAPreviousMarkedAccountHoldsNoRole_ShouldDeleteIt` | Deletions run first, then the configured account, inside one transaction: the order changes no end state, and deleting first frees any unique name an old account still holds |
| 23 | F12: answer Touches schema? so `/pr` precondition 7 gates the db-reviews | H5 | met differently | Touches schema?; DB review; Phase 5 known-gap row | The human's PR-end DB check (section DB review) | H5 keeps "No" and adds the manual check and a recorded gap instead of answering yes |

---

# Plan: PR 7a — session and demo security

Branch `feat/pr7-session-security`, created from `chore/pr7-research` at `072fd8d`. PR base `main`;
`git merge-base main HEAD` is `1286ea1` (H6; the human settles it with that command before the PR-end
sequence). The research, notes, plan and review commits of `chore/pr7-research` (`1286ea1..072fd8d`)
reach `main` through this PR's squash commit; the PR body says so, and the whole-branch review's `Range:`
starts at `1286ea1`. gate.sh's files list is `git diff --name-only main...HEAD` (gate.sh:206), so it
includes those `thoughts/` files.

Suggested PR title: `feat(auth): revalidate cookie and circuit sessions and drive the demo account lifecycle`.
Inputs: the eight files the brief names and the plan review above. Code facts are read at HEAD `ece0277`.

## Goal

Close the code of the cookie blocker (roadmap :175) and the password-independent part of the demo
blocker (roadmap :174) before any data sits behind the cookie:

- One session verdict, shared by both paths: the user exists, its security stamp and its role set are
  unchanged, and the session is inside its absolute lifetime.
- The cookie enforces it on its own clock (`validated_at` claim); the circuit enforces it on a clock
  anchored to the session's last validation, not to circuit start, through one write point for its
  authentication state, so the bound holds across any number of reconnects and new circuits.
- Every check runs under one absolute deadline and a cancellation token, fails closed, and a late result
  is discarded. `ValidatedAt` is the instant captured before the store read, floored to the second.
- Decision 4's bound, as the record states it and as section Session bound defines it: a deletion, stamp
  change, role change or demo disable reaches every cookie request and every circuit within
  `RevalidationInterval + ValidationDeadline`, with no tolerance (G = 0). An issued access token stays
  valid until its expiry, `Jwt:AccessTokenMinutes` after issue (15 in appsettings.json:19 today): a limit,
  not a revocation.
- The lockout decision: a lockout from failed sign-ins ends no session, and tests say so.
- The demo account is the account carrying a marker claim. It is never locked out. `Demo:Enabled=false`
  deletes every marked account in one transaction, so both doors, its refresh tokens, its cookies and its
  circuits refuse it afterwards. No code path adopts or deletes an unmarked account.

## Non-goals

- No render mode, interactive component, invoker, Radzen setup, Playwright or login-card change (7b).
- No forwarded headers, limiter change, key-ring persistence, retry strategy or deploy work (7c).
- No deploy gate is loosened, #16's runtime verification included. The gate sentences of the PR 7
  paragraph (roadmap :70-73, from "Three blockers" to "before the first deploy.") and of rows :173, :174,
  :175 and :209 stay verbatim. Phase 5 changes only what its Files list names.
- No demo password rotation, one-click form, README text or change to the boot password guard (OQ-1).
  An existing demo account's password stays as it is today (DemoAccountSeeder.cs:113-116).
- No code path adopts, marks or deletes an unmarked account, and this plan grants no permission to delete
  data (H4).
- No tolerance, slack or grace on any session failure (G = 0, H9).
- No administrative disable and no sign-out everywhere (framework: they arrive with their feature).
- No schema change, no migration, no change to refresh-token rotation (its deletion race is deferred to
  7c), JWT lifetimes or bearer validation. `IssueAsync` gains one failure classification (Phase 4). No
  `ReturnUrl`, no `WWW-Authenticate`.
- No change to `/pr` (Phase 5 records the precondition-7 gap, H5).
- No new test project and no new package.

## Touches schema? (yes/no — db-reviewer required if yes)

No. No schema change and no migration, so the LF/BOM normalisation step does not apply.

Production queries change in Phases 1 to 4, and db-reviewer runs on each of them (section DB review).
`/pr` precondition 7 requires db-review files only when this answer is yes or a changed path lies under
`db/`, `src/Envanex.Infrastructure/Migrations/` or `src/Envanex.Infrastructure/Persistence/`
(pr SKILL.md:61-72); this plan's queries live under `Identity/` and `Web/Authentication/`, so the human
runs that section's PR-end check by hand.

## DB review

In each file name, `YYYY-MM-DD` is the date the db-reviewer writes it (db-reviewer.md:54).

| Phase | Production query added or changed | Why db-reviewer | Expected review file | Gate |
|---|---|---|---|---|
| 1 | `SessionStateReader.ReadAsync`: one `AsNoTracking` query on `auth.AspNetUsers` by `Id`, projecting `SecurityStamp` and the non-null role names through `auth.AspNetUserRoles` joined to `auth.AspNetRoles`; `ct` reaches the terminal operator; no `UserManager` | A new query, run on every due check of both paths: the emitted SQL and whether it seeks on the user key and on `PK_AspNetUserRoles` | `thoughts/shared/reviews/YYYY-MM-DD_feat-pr7-session-security-db-review-phase1.md` | `Verdict: DB_APPROVED` before Phase 1's tester |
| 2 | No new query. A new call path: Phase 1's read once per authentication pass whose cookie is due, on pages, static assets, `/login`, `/Error` and `/_blazor`; no coordination, so N parallel requests with one due cookie read N times and a re-executed request reads once per pass (Phase 2, Read guarantee) | Frequency and fan-out on every cookie-carrying request | `thoughts/shared/reviews/YYYY-MM-DD_feat-pr7-session-security-db-review-phase2.md` | `Verdict: DB_APPROVED` before Phase 2's tester |
| 3 | The circuit's read moves from `UserManager.GetUserAsync` plus `GetSecurityStampAsync` (provider :65, :77) to Phase 1's reader, and its frequency changes: the base class read a full interval after every state set (advisor record :82-83); now the first read falls at the principal's `ValidatedAt + I`, at once for an overdue principal, one read per generation, a superseded read cancelled through its token (Phase 3, B3, B8). plan:97's "frequency unchanged" was wrong (F8) | Frequency change on every connected circuit | `thoughts/shared/reviews/YYYY-MM-DD_feat-pr7-session-security-db-review-phase3.md` | `Verdict: DB_APPROVED` before Phase 3's tester |
| 4 | `GetUsersForClaimAsync(marker)` on `auth.AspNetUserClaims`, once per boot with the demo on or off: a scan, because `ClaimType` and `ClaimValue` are `nvarchar(max)` and the only index is `IX_AspNetUserClaims_UserId` (InitialIdentitySchema.cs:89-90, :190-193). Accepted under the current demo scale (the application writes one claim row per marked account and no other user claims), subject to the db-reviewer's evaluation. The boot's lifecycle transaction on `EnvanexIdentityDbContext`: `BeginTransactionAsync`, then the `UserManager` writes `CreateAsync`, `AddClaimAsync`, `SetLockoutEnabledAsync`, `AddToRoleAsync`, `DeleteAsync` (cascading `auth.AspNetUserRoles`, `auth.AspNetUserClaims`, `auth.AspNetUserLogins`, `auth.AspNetUserTokens`, `auth.RefreshTokens`). `IssueAsync`'s foreign-key failure path | A scan, a user-initiated transaction (relevant to a later retrying strategy, R2:990-996) and cascading deletes | `thoughts/shared/reviews/YYYY-MM-DD_feat-pr7-session-security-db-review-phase4.md` | `Verdict: DB_APPROVED` before Phase 4's tester |
| 5 | None | — | — | — |

PR-end check, run by the human before `/pr` (after `/gate`):

1. Each of the four files exists, and the highest `-rN` of each kind starts with `Verdict: DB_APPROVED`.
2. For each, `git merge-base --is-ancestor <its Head> HEAD` exits 0.
3. `git diff --name-only <Head of the newest db-review> HEAD -- src/ tests/ db/` prints nothing. Anything
   it prints is a code change after the last db-review, and that phase's db-review runs again.
4. The PR body's Verdicts list cites the four files in pr SKILL.md:93's form.

Phase 5 records the automation gap as a known-gap row; fixing it is not part of this PR (H5).

## ADR needed? (title, or "no")

Yes. The lockout decision puts the formal record in this, the session PR. Phase 5 creates the file with
its title only; the human writes it:
`docs/adr/0009-session-revalidation-and-the-demo-account-lifecycle.md`,
**"0009 — Session revalidation for the cookie and the circuit, and the demo account's lifecycle"**.

It must cover: why a custom `OnValidatePrincipal` and not `SecurityStampValidator` (AR-C1); the shared
verdict; `ValidatedAt` as the floored check start; the anchored latest verdict moment, the cap rules and
decision 4's bound with its exact wording (section Session bound); the circuit provider's one write point
and its notification order (H2); G = 0 per path and per kind of failure (AR-K2, H9); a role change needs a
new sign-in; how lockout, administrative lock (`LockoutEnd`), disable, deletion and revoking open
sessions differ (the lockout decision, R2 S4); demo identity by marker, disable by deletion in one
transaction, lockout off, unmarked accounts never adopted or deleted; deletion while serving; the accepted
seeder-against-seeder race; the access-token limit as `Jwt:AccessTokenMinutes`; and the relation to ADR
0008's public-password premise once OQ-1 is answered.

## Session bound

Binding for Phases 1 to 3 (H1). All instants are read from the host's `TimeProvider`.

**Terms.** `I` = `Auth:Session:RevalidationInterval`, `δ` = `ValidationDeadline`, `L` = `AbsoluteLifetime`.
A check is one store read for one principal; its start `t_c` is captured before the reader is invoked.
`⌊t⌋` is `t` floored to the whole second.

- `StartedAt` (S) = `⌊instant captured before the sign-in's credential check⌋`.
- `ValidatedAt` (V): at sign-in, S; on a cookie renewal, `⌊t_c⌋` of the renewing check; in a circuit, the
  anchor `a` starts as the principal's V and becomes `⌊t_c⌋` of each check whose Valid is applied.
- The cap is `S + L`. A session time later than now makes the principal unreadable.
- The latest verdict moment of an anchor `a` is `a + I + δ`. A check's `ApplyBefore` is fixed before its
  read: cookie, `min(t_c + δ, cap)`; circuit, `min(a + I + δ, cap)`. No reconnect or state set moves it,
  because it depends on the anchor and never on the time of a set or of a check's start.
- A Valid is applied only when the time read immediately before applying it (in the circuit, inside the
  lock) is before `ApplyBefore`. Otherwise the session ends: the cookie is rejected, the circuit signed out.
- A circuit state task that has not completed successfully when it is set grants nothing: the provider
  publishes anonymous at once, with no run and no wait (Phase 3, B2). A principal is judged only from a
  task that is complete at its set, against its own `ValidatedAt` and `StartedAt`, so neither the latest
  verdict moment nor the cap can depend on when a task completes, and no task can grant access by
  completing later.

**The bound** (never loosened; no tolerance anywhere).

- Lemma. A validation instant that a Valid verdict produced is at or before any revocation its read did
  not see: it is `⌊t_c⌋ ≤ t_c ≤` the read, and a read at or after a revocation's commit R sees R and cannot
  be Valid.
- Cookie. A request that starts at or after `V + I` is due and is checked; `V ≤ R`, so no request that
  starts at or after `R + I` is served with the revoked principal, and a due request waits for its verdict
  at most until `min(t_c + δ, cap)`.
- Circuit. The anchor in force at R is at or before R; its check is due at `a + I`, and a Valid for it is
  applied only before `min(a + I + δ, cap)`. A later anchor comes only from a read before R, so it is also
  before R, and the chain ends at the first check whose read follows R. The circuit is anonymous by
  `R + I + δ`, however many state sets come between, because each set anchors at its principal's V, which
  the cookie lemma also places at or before R.
- Cap. The cookie rejects every request at or after the cap without a read, and an in-flight check stops
  waiting at the earlier of its deadline and the cap. The circuit signs out at the cap without waiting for
  an in-flight check, and waits for the cap when no check falls before it. A Valid at or after the cap is
  never applied, on either path.
- Not covered: an issued access token stays valid until its `exp`, `iat + Jwt:AccessTokenMinutes`
  (15 in appsettings.json:19; the test factory pins 15, EnvanexWebApplicationFactory.cs:63; `ClockSkew` is
  zero, JwtAuthenticationExtensions.cs:100; the guard checks only that the value is positive,
  JwtOptionsGuard.cs:30). A limit, not a revocation.

## Session policy

H9, recorded as decided directions; any later change is a separate human decision.

- G = 0. Every non-cancellation failure fails closed on both paths: transient, deadline and unexpected
  alike. Cancellation by the request (cookie) propagates; cancellation of a superseded or disposed run
  (circuit) is quiet. No tolerance in this PR.
- A role change, added or removed, needs a new sign-in: the cookie is rejected and the circuit signed out
  (`SecurityStampValidator` would refresh the roles instead, R2:202, :310).
- Circuits follow the absolute lifetime (OQ-8).
- The cookie's idle timeout: `ExpireTimeSpan = IdleTimeout`, sliding. Each renewal sets
  `ExpiresUtc = now + IdleTimeout`, and every request at least `I` after the last renewal is due and
  renews, so an unused cookie expires between `IdleTimeout - I` and `IdleTimeout` after its last request.
- The circuit's behaviour, assumed: an open circuit is bounded by its revalidation and the absolute
  lifetime, not by the cookie's idle timeout. A circuit can stay signed in after its cookie has idled out,
  up to the cap, and it re-reads the store every `I` meanwhile.
- R3 question 10 (is AR-K1's false denial after a reconnect accepted or fixed?) is answered: fixed, by B4
  (a verdict applies only to its own generation, before its `ApplyBefore`, under the lock) and H2 (B1, B10,
  B11: every write, the hub's included, goes through that one lock).

## Deletion while serving

H10. A demo-disable boot deletes the account while an older process may still serve (R2 D3, T1 H9). Every
request path that meets the deletion, from reading the code:

| Path | What happens when the user is deleted mid-request | Disposition | Verification |
|---|---|---|---|
| `POST /api/auth/login`, token issue | `ValidateCredentialsAsync` succeeds, then `IssueAsync` (LoginCommandHandler.cs:50) inserts a refresh-token row whose foreign key no longer resolves: an unhandled `DbUpdateException`, a 500 | Fixed in Phase 4: `IssueAsync` classifies the foreign-key failure as `AuthErrors.InvalidCredentials`, so the door answers 401 like a wrong password | `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`; `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`; M23 |
| `POST /login` (form) | `FindByIdAsync` returns null after the credential check and the service answers `InvalidCredentials` (CookieSignInService.cs:68-74); deleted after that read, the cookie is issued and is rejected at its first due request (`R ≥ V`) | No failure by reading; now tested | `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldShowTheLoginErrorAndSetNoCookie` |
| The credential check's own writes | `AccessFailedAsync` (IdentityService.cs:75, wrong password) and `ResetAccessFailedCountAsync` (:90, right password with a non-zero count) update a row that may be gone. By reading, Identity's store reports the lost update as `IdentityResult.Failed` with `ConcurrencyFailure`, which the service ignores; after a reset, `GetRolesAsync` (:96) finds no roles, the REST door meets `IssueAsync`'s foreign-key path and the form door meets the null `FindByIdAsync` | Closed in this slice (Phase 4), tested through a test-only `UserManager` that deletes the user, through a scope of its own, just before each of the two writes. Whether the store returns or throws is UNVERIFIED; the tests record what it returned. If a door answers 500 because the store threw, the coder stops and reports | `LoginApi_WhenTheUserIsDeletedInsideTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`, `LoginForm_WhenTheUserIsDeletedInsideTheCredentialCheck_ShouldShowTheLoginErrorAndSetNoCookie` (each a Theory over the two writes) |
| `POST /api/auth/refresh` | The join finds token and user (RefreshTokenService.cs:84-91), then the deletion cascades. The save holds the parent's `RowVersion` update (0 rows, `DbUpdateConcurrencyException`, handled at :157-170) and the child insert (a foreign-key failure, not handled). Which one EF Core reports is UNVERIFIED | Deferred to 7c, with the restart model and E2's retrying strategy, which changes this same save (R2:998-1016). The family is deleted with the user either way, so no access is extended; one request may answer 500 | 7c: a test whose test-only `SaveChangesInterceptor`, added through `ConfigureDbContext<EnvanexIdentityDbContext>` (UNVERIFIED API use), deletes the user just before the rotation's save, asserting 401 `InvalidRefreshToken`. Phase 5 records the known-gap row |
| `POST /api/auth/logout` | The family read finds nothing after the cascade, or its revocation save loses and retries (RefreshTokenService.cs:244-279) | No failure by reading | Existing tests of the paths it takes: `AuthApiTests.Logout_WithAnUnknownToken_ShouldReturn204`, `RefreshTokenServiceTests.RevokeFamilyAsync_UnknownToken_ShouldReturnSuccess`, `RefreshTokenRevocationRetryTests.RevokeFamilyAsync_WhenTheFinalAttemptLosesToAWriterThatRevokedTheFamily_ShouldReturnSuccess` |
| Cookie validation, circuit revalidation | Reads only: the verdict is `UserMissing` | No failure | Phases 2 and 3 deletion cases |
| Bearer-authenticated endpoints | Read no user (C3.5) | No failure; the token lives to its `exp` | `DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime` |
| The seeding boot against the serving process | The lifecycle transaction holds its row locks until commit; a serving request on those rows waits, then sees the account gone | No failure by reading | — |

## Conditions carried from review

| Condition | Applied in 7a | Carried by |
|---|---|---|
| CanRead is checked on every read | 7a adds no operation. It keeps the state a check reads current within the bound (Phases 2, 3) | 7b: the invoker evaluates `CanRead` on every call; tests anonymous, no role, after revalidation (framework). Input from B10: a security decision reads the provider's current state (`GetAuthenticationStateAsync`), never a delivered snapshot such as a cascaded task or a value kept from a notification |
| Time bound across a reconnect and a new circuit | Phase 3 anchors every generation at its principal's `ValidatedAt`; the latest verdict moment is fixed; repeated-set, reconnect, new-circuit and bound tests. Phase 2: `/_blazor` requests pass the validator | 7b: the live tests named in the Slicing rationale |
| A late validation result is handled safely | Phase 3: the generation check and the in-lock time check under the one write point; late-result tests. Phase 1: an abandoned read owns its scope and sources and is read-only | 7b: out-of-order `LoadData` results |
| Token and deadline are separate items, each tested | Phases 1, 2, 3: one token test and one deadline test per path | 7b: the invoker's per-operation token and deadline (R3 q12) |
| Proxy trust with spoofed headers; real path in the restricted deploy | Not in scope | 7c |
| No deploy gate loosened, #16 included | Gate sentences verbatim; Phase 5 names the slice of each blocker row; :174 and :175 stay open for their pending parts | 7b, 7c |
| Visual decisions approve neither the demo's security nor hosting | The demo lifecycle follows R2 D1-D3's criteria, not the visual note; no one-click form here | 7b: the one-click form after OQ-1, reviewed on its own terms; 7c: hosting |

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
account; disable by deletion of marked accounts only, in one transaction per boot; retiring a marked
account left by a changed `Demo:Email`; lockout off (the email is public and the account shared under
every option); the revalidation that makes disable effective.

Marked as depending on it, and not planned here: whether an enabled boot sets or rotates the
configured password on an existing account (roadmap :174's "must set the configured password"), and
whether rotation rotates the stamp and revokes families (R2 q14); the boot password guard's future;
the one-click mechanism (7b); README and REST publication (7c); the ADR 0008 premise and :204's
wording (ADR 0009, by the human).

## Pipeline and order

1. Plan re-review of this revision.
2. Phase 1: coder, human commit, code-reviewer, human commits the review, db-reviewer (phase 1), human
   commits it, tester. Then mutation step S1.
3. Phase 2, the same cycle with db-reviewer (phase 2). Then S2.
4. Phase 3, the same cycle with db-reviewer (phase 3). Then S3.
5. Phase 4, the same cycle with db-reviewer (phase 4). Then S4.
6. Phase 5 (docs only, a separate docs commit), code-reviewer, human commits the review, tester.
7. Explainer, the human writes ADR 0009, then the PR-end sequence: the whole-branch code-reviewer with
   `Range:` from `1286ea1`; `/security-review` (not skipped: `src/` changes); the human commits the review
   files; tester; `/gate`; the human's PR-end DB check (section DB review); `/pr`. The PR body states that
   the branch carries `chore/pr7-research`'s research, notes, plan and review commits to `main`.

Suggested commit subjects (the human commits):
- Phase 1: `feat(auth): add the shared session verdict and stamp session times at sign-in`
- Phase 2: `feat(auth): revalidate the cookie session on an interval with a deadline`
- Phase 3: `feat(auth): revalidate circuits through one write point on an anchored clock`
- Phase 4: `feat(auth): mark the demo account, disable it by deletion in one transaction, never lock it`
- Phase 5: `docs(roadmap): record the PR 7 split and the session and demo blockers' state`

Every test phase needs Docker running (Testcontainers). Every full `dotnet test` records the
`Envanex.IntegrationTests.dll` summary time, roadmap :207's metric. This PR adds about 140 test methods to
`Envanex.IntegrationTests`, about 175 cases with theories, most of them on one shared session host. The
median is likely to reach 1 m; when a `/gate` record shows it, :207's follow-up applies. That step is not
part of this plan.

---

## Phase 1: Session times, options and the shared verdict

### Files

- `src/Envanex.Application/Abstractions/Authentication/ISessionStateReader.cs` — created.
- `src/Envanex.Application/Authentication/Models/SessionUserState.cs` — created.
- `src/Envanex.Infrastructure/Identity/SessionStateReader.cs` — created. One query on
  `EnvanexIdentityDbContext`: `Users.AsNoTracking()` filtered by `Id`, projecting `SecurityStamp` and the
  non-null role names through `UserRoles` joined to `Roles`; `ct` reaches the terminal operator; no
  `UserManager`. db-reviewer checks the emitted SQL.
- `src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs` — modified:
  `services.AddScoped<ISessionStateReader, SessionStateReader>();` after `IIdentityService` (:59).
- `src/Envanex.Web/Authentication/EnvanexSessionOptions.cs` — created.
- `src/Envanex.Web/Authentication/EnvanexSessionOptionsGuard.cs` — created.
- `src/Envanex.Web/Authentication/EnvanexSessionClaimTypes.cs` — created.
- `src/Envanex.Web/Authentication/SessionTimes.cs` — created.
- `src/Envanex.Web/Authentication/SessionPrincipal.cs` — created.
- `src/Envanex.Web/Authentication/SessionVerdict.cs` — created: the enum and `SessionCheck`.
- `src/Envanex.Web/Authentication/SessionVerdictService.cs` — created.
- `src/Envanex.Web/Authentication/CookieSignInService.cs` — modified. Takes `TimeProvider`. Its first
  statement after the null guards captures `signInStartedAt` from the clock, before
  `ValidateCredentialsAsync` (:58). After the claims factory (:78) it applies
  `new SessionTimes(⌊signInStartedAt⌋, ⌊signInStartedAt⌋)` (through `SessionTimes.FloorToSecond`) before
  `SignInAsync` (:80). The comment at :76-77 names the session claims and `SessionVerdictService` as the
  comparer.
- `src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs` — modified. Next to
  `CookieSecurePolicyResolver.Resolve` (:38-39): bind once,
  `var sessionOptions = configuration.GetSection(EnvanexSessionOptions.SectionName).Get<EnvanexSessionOptions>() ?? new EnvanexSessionOptions();`,
  then `EnvanexSessionOptionsGuard.ThrowIfInvalid(sessionOptions);`, then register that instance and no
  second binding: `services.AddSingleton(Options.Create(sessionOptions));` and
  `services.AddSingleton<SessionVerdictService>();`. The instance the guard checked is the one
  `IOptions<EnvanexSessionOptions>` serves and the one Phase 2's `ExpireTimeSpan` reads (F11).
- `src/Envanex.Web/appsettings.json` — modified. Adds
  `"Auth": { "Session": { "RevalidationInterval": "00:30:00", "ValidationDeadline": "00:00:15", "IdleTimeout": "08:00:00", "AbsoluteLifetime": "12:00:00" } }`.
- `tests/Envanex.IntegrationTests/Fixtures/SessionSettingPins.cs` — created: pins the four keys at the
  shipped values.
- `tests/Envanex.IntegrationTests/Fixtures/EnvanexWebApplicationFactory.cs` — modified: calls
  `SessionSettingPins.Apply(builder)` before the overrides loop (:78-82), so the overrides stay last.
- `tests/Envanex.IntegrationTests/Fixtures/RateLimitedWebApplicationFactory.cs` and
  `tests/Envanex.IntegrationTests/Fixtures/LoginRateLimitedWebApplicationFactory.cs` — modified: call
  `SessionSettingPins.Apply(builder)` after their `Demo:Enabled` pin (:49, :48).
- `tests/Envanex.IntegrationTests/Fixtures/SessionTestHost.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/SessionTimeProvider.cs` — created, with `BlockedClockRead` and
  `RecordedClockRead`.
- `tests/Envanex.IntegrationTests/Fixtures/SessionReaderControl.cs` — created, with `UserReadControl` and
  `RecordedRead`.
- `tests/Envanex.IntegrationTests/Fixtures/ControllableSessionStateReader.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/SessionPrincipalFactory.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/CapturingLoggerProvider.cs` — created, with `CapturedLog`.
- `tests/Envanex.IntegrationTests/Fixtures/SqlServerFixture.cs` — modified. `GetSessionHostAsync()`
  creates the shared `SessionTestHost` on first use and boots it before returning; `DisposeAsync`
  (:228-236) disposes it before the container.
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

    // StartedAt + AbsoluteLifetime: the cap.
    public DateTimeOffset EndsAt(EnvanexSessionOptions options);

    // anchor + RevalidationInterval.
    public static DateTimeOffset DueAt(DateTimeOffset anchor, EnvanexSessionOptions options);

    // anchor + RevalidationInterval + ValidationDeadline: the latest verdict moment.
    public static DateTimeOffset LatestVerdictAt(DateTimeOffset anchor, EnvanexSessionOptions options);

    // The instant with its sub-second part dropped.
    public static DateTimeOffset FloorToSecond(DateTimeOffset instant);
}

internal readonly record struct SessionPrincipal(
    Guid UserId, string SecurityStamp, IReadOnlyList<string> Roles, SessionTimes Times)
{
    // False when the principal is not authenticated, has no UserIdClaimType claim holding a Guid,
    // no SecurityStampClaimType claim, or SessionTimes.TryRead is false. Roles are the values of
    // the RoleClaimType claims. Claim types come from IdentityOptions.ClaimsIdentity.
    public static bool TryRead(ClaimsPrincipal principal, ClaimsIdentityOptions claimTypes, out SessionPrincipal session);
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

// ValidatedAt is the check's start floored to the second; ApplyBefore is the instant a Valid must
// be applied before.
internal readonly record struct SessionCheck(SessionVerdict Verdict, DateTimeOffset ValidatedAt, DateTimeOffset ApplyBefore);

internal sealed partial class SessionVerdictService
{
    public SessionVerdictService(
        IServiceScopeFactory scopeFactory,
        IOptions<IdentityOptions> identityOptions,
        IOptions<EnvanexSessionOptions> sessionOptions,
        TimeProvider timeProvider,
        ILogger<SessionVerdictService> logger);

    // Pure: no store and no clock read of its own. PrincipalUnreadable, LifetimeExceeded or Valid.
    public SessionVerdict CheckLocally(ClaimsPrincipal principal, DateTimeOffset now, out SessionPrincipal session);

    // latestVerdictAt: the circuit's anchored latest verdict moment; null for the cookie, which
    // uses the check start plus ValidationDeadline. Throws OperationCanceledException only when
    // cancellationToken itself is cancelled; every other outcome is a verdict.
    public Task<SessionCheck> CheckAsync(ClaimsPrincipal principal, DateTimeOffset? latestVerdictAt, CancellationToken cancellationToken);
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

- **C1.** `ThrowIfNull(principal)`, a caller bug (the null-versus-invalid rule).
- **C2.** `CheckAsync`'s first act is one clock read, `t_c`. The result's `ValidatedAt` is `⌊t_c⌋`, whatever
  the verdict.
- **C3.** `CheckLocally(principal, t_c)`: `PrincipalUnreadable` when `SessionPrincipal.TryRead` is false or
  a session time is later than `t_c`; `LifetimeExceeded` when `t_c >= EndsAt`. Neither reads the store.
- **C4.** `ApplyBefore = min(latestVerdictAt ?? t_c + ValidationDeadline, EndsAt)`. When `ApplyBefore <= t_c`,
  no read: `LifetimeExceeded` when `ApplyBefore` is the cap, otherwise `DeadlineExceeded`.
- **C5.** Before the reader is invoked, and only then, the check registers its timers: a deadline source
  `new CancellationTokenSource(ApplyBefore - now, timeProvider)`, with `now` read at registration (a
  delay that is not positive is treated as C4), and a source linked to it and to `cancellationToken`. Every
  wait is computed from its absolute instant at registration, so a clock advance that lands before
  registration shortens the wait rather than losing it. No `WaitAsync(TimeSpan)` overload is used (F2).
- **C6.** The read runs in its own async scope and owns that scope and both sources: all three are disposed
  when the read ends, even after the wait has ended. The reader gets the linked token, so the real store
  stops its command at `ApplyBefore`. Argued, not tested: a fault of a read the check stopped waiting for is
  observed by one continuation that reads `Task.Exception`; a test would depend on garbage-collection timing.
- **C7.** The wait is `await readTask.WaitAsync(linked.Token)`. Classification, in this order: (1) the
  caller's token is cancelled: rethrow `OperationCanceledException`; (2) the deadline source fired:
  `DeadlineExceeded`, or `LifetimeExceeded` when `ApplyBefore` is the cap, whatever the reader threw (F7),
  logged as a Warning with EventId 3001; (3) any other exception: `StoreFailed`, logged as an Error with
  EventId 3002 and the exception; (4) a null state: `UserMissing`; an ordinal stamp mismatch (a null store
  stamp mismatches): `StampChanged`; an ordinal role-set difference in either direction: `RolesChanged`;
  otherwise `Valid`. Lockout is not read (the lockout decision).
- **C8.** No clock read after the read returns: whoever applies the verdict reads the time (Phase 2,
  behaviour 4; Phase 3, B4, B11).
- **C9.** Every non-`Valid` verdict that reached the store is logged at Information with EventId 3003.
- **C10.** Logs carry the user id only.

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
  - `FloorToSecond_ShouldDropTheSubSecondPart`
  - `Schedule_ShouldPlaceTheDueTimeTheLatestVerdictMomentAndTheCapFromTheirAnchors` (`DueAt`,
    `LatestVerdictAt`, `EndsAt`)
- `tests/Envanex.IntegrationTests/Configuration/SessionAppSettingsTests.cs`:
  - `AppSettings_SessionSection_ShouldBindToTheCodeDefaults` (the JwtAppSettingsTests pattern)
  - `Host_WithAnInvalidSessionSetting_ShouldNotStart` (override
    `Auth:Session:ValidationDeadline=00:31:00`; an `InvalidOperationException` naming that key is in
    the exception chain, as in DemoAccountSeederTests.cs:167-194)
  - `TestHost_SessionOptions_ShouldEqualTheShippedValues` (the shared host's
    `IOptions<EnvanexSessionOptions>` equals the shipped binding: the pin matches, F3)
- `tests/Envanex.IntegrationTests/Identity/SessionStateReaderTests.cs`:
  - `ReadAsync_ForAUserInARole_ShouldReturnItsStampAndRoles`
  - `ReadAsync_ForAUserInNoRole_ShouldReturnAnEmptyRoleList`
  - `ReadAsync_ForAnUnknownId_ShouldReturnNull`
  - `ReadAsync_ShouldNotTrackTheUser`
  - `ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException`
- `tests/Envanex.IntegrationTests/Sessions/SessionVerdictServiceTests.cs` (shared session host):
  - `Host_ShouldResolveTheSessionVerdictServiceAsASingleton`
  - `CheckLocally_WhenTheUserIdOrStampClaimIsMissingOrMalformed_ShouldBePrincipalUnreadable` (Theory)
  - `CheckLocally_WhenASessionTimeIsLaterThanNow_ShouldBePrincipalUnreadable` (Theory: StartedAt, ValidatedAt)
  - `CheckAsync_ForAFreshlySignedInPrincipal_ShouldBeValid` (control)
  - `CheckAsync_AfterTheSecurityStampChanges_ShouldBeStampChanged` (asserts Information 3003)
  - `CheckAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged` (asserts first that the stamp
    did not move: the case the old provider misses, R2 S2, AR-C4)
  - `CheckAsync_AfterARoleIsAdded_ShouldBeRolesChanged`
  - `CheckAsync_AfterTheUserIsDeleted_ShouldBeUserMissing`
  - `CheckAsync_AfterFailedSignInsLockTheUserOut_ShouldStayValid` (the lockout decision; five wrong
    passwords on a user of its own)
  - `CheckAsync_AtTheAbsoluteLifetime_ShouldBeLifetimeExceededWithoutReadingTheStore`
  - `CheckAsync_ForAPrincipalWithoutSessionTimes_ShouldBePrincipalUnreadableWithoutReadingTheStore`
  - `CheckAsync_ShouldReportTheCheckStartFlooredToTheSecondAsValidatedAt` (clock at a fractional second;
    `SnapshotAndHold`; after the call, advance ten seconds, then release; `ValidatedAt` is the floored start)
  - `CheckAsync_WhenTheStoreIgnoresItsTokenAndHangs_ShouldReturnDeadlineExceededAtTheDeadline` (deadline
    item: incomplete at `ApplyBefore - 1 s`, `DeadlineExceeded` at `ApplyBefore`; Warning 3001)
  - `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded` (F7: `Hang(observeToken: true)`;
    not `StoreFailed`, no 3002)
  - `CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded` (F2: the
    reader advances the clock by `ValidationDeadline` inside its call, then hangs; the check ends with no
    further advance, within a 10 s real-time bound)
  - `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` (token item: the recorded token is
    live before `ApplyBefore` and cancelled at it)
  - `CheckAsync_WithAnAnchoredDeadline_ShouldStopWaitingThereRatherThanAfterValidationDeadline`
  - `CheckAsync_WhenTheAnchoredDeadlineHasAlreadyPassed_ShouldReturnDeadlineExceededWithoutReadingTheStore`
  - `CheckAsync_WhenTheCheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapWithLifetimeExceeded`
  - `CheckAsync_WhenTheCallersTokenIsCancelled_ShouldThrowOperationCanceledException`
  - `CheckAsync_WhenTheStoreThrows_ShouldReturnStoreFailedAndLogTheErrorWithItsException` (Error 3002)
  - `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope`
  - `CheckAsync_Logs_ShouldCarryTheUserIdAndNeverTheEmail`
- `tests/Envanex.IntegrationTests/Sessions/CookieSignInSessionTimesTests.cs` (shared session host):
  - `SignIn_ShouldStampStartedAtAndValidatedAtWithTheSignInInstantFlooredToTheSecond` (clock at a fractional
    second; via `ReadAuthTicket`). That the instant is captured before the credential check is a code
    property of `CookieSignInService` (its first statement), checked at code review: no clock in the
    credential path moves, so no test can tell the two orders apart.

Fixture signatures. Test-only. `src/` gains one test-facing member in this plan, `CurrentRun` (Phase 3,
B12, justified there), and no other seam.

```csharp
internal static class SessionSettingPins
{
    // UseSetting for the four Auth:Session keys at the shipped values.
    public static void Apply(IWebHostBuilder builder);
}

internal sealed class SessionTestHost : IAsyncDisposable
{
    // new EnvanexWebApplicationFactory(connectionString).WithWebHostBuilder(... ConfigureTestServices ...):
    // TimeProvider -> SessionTimeProvider over a FakeTimeProvider started at UtcNow floored to the second;
    // ISessionStateReader -> ControllableSessionStateReader over the real SessionStateReader;
    // ILoggerProvider -> CapturingLoggerProvider. Boots the host (Factory.Server) before returning.
    public static Task<SessionTestHost> StartAsync(string connectionString);
    public WebApplicationFactory<Program> Factory { get; }
    public FakeTimeProvider Clock { get; }
    public SessionTimeProvider TimeProvider { get; }      // the registered TimeProvider
    public SessionReaderControl Reader { get; }
    public CapturingLoggerProvider Logs { get; }
    public EnvanexSessionOptions Options { get; }          // the host's resolved IOptions<EnvanexSessionOptions>.Value
    public Task ResetAsync();                              // Reader.ResetAsync, TimeProvider.Disarm, Logs.Clear
    public ValueTask DisposeAsync();
}

internal sealed class SessionTimeProvider : TimeProvider
{
    public SessionTimeProvider(FakeTimeProvider clock);
    public FakeTimeProvider Clock { get; }
    public override DateTimeOffset GetUtcNow();            // runs the armed action that applies to this call, then reads Clock
    public override long GetTimestamp();
    public override long TimestampFrequency { get; }
    public override TimeZoneInfo LocalTimeZone { get; }
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period);  // Clock's timers
    public void AdvanceOnNextRead(TimeSpan by);            // the next GetUtcNow call, from any thread, first advances Clock

    // The three below apply only to a GetUtcNow call made while the calling thread holds providerLock
    // (System.Threading.Lock.IsHeldByCurrentThread); every other read passes through unchanged.
    public BlockedClockRead BlockNextReadUnder(System.Threading.Lock providerLock);   // that read blocks until released
    public void AdvanceOnNextReadUnder(System.Threading.Lock providerLock, TimeSpan by);
    public void RecordReadsUnder(System.Threading.Lock providerLock);                  // from now on, records each such read
    public IReadOnlyList<RecordedClockRead> RecordedReads { get; }                      // in call order

    public void Disarm();                                  // clears every armed action and stops recording
}

internal sealed class BlockedClockRead
{
    public Task Entered { get; }                           // a thread holding the lock is blocked in the read
    public int ReadingThreadId { get; }
    public void Release();
}

internal sealed record RecordedClockRead(int Sequence, int ManagedThreadId);

internal sealed class SessionReaderControl
{
    public SessionReaderControl(FakeTimeProvider clock);
    public UserReadControl For(Guid userId);               // created on first use; every user starts in Pass
    public Task ResetAsync();                              // every user back to Pass; held and hung reads released and awaited; records cleared
}

internal sealed class UserReadControl
{
    public int CallCount { get; }
    public IReadOnlyList<RecordedRead> Reads { get; }      // this user's calls, in order
    public void Pass();                                    // the real store
    public void Hang(bool observeToken);                   // never completes on its own; with observeToken, completes cancelled when its token fires
    public void Throw(Exception exception);
    public void SnapshotAndHold();                         // reads the real store at once and returns that result when released, ignoring its token
    public void AdvanceClockDuringNextCall(TimeSpan by);   // inside the next call, before its mode applies
    public Task<RecordedRead> WaitForCallAsync(int callNumber);   // 1-based; real-time timeout of 10 s
    public Task ReleaseAsync();                            // a released hung read continues to the real store; awaits completion
}

internal sealed record RecordedRead(int Number, CancellationToken Token, Task<Exception?> Completion);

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

internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    public IReadOnlyList<CapturedLog> Records { get; }      // a snapshot
    public IReadOnlyList<CapturedLog> WithEventId(int eventId);
    public void Clear();
    public ILogger CreateLogger(string categoryName);
    public void Dispose();
}

internal sealed record CapturedLog(string Category, LogLevel Level, EventId EventId, string Message, Exception? Exception);

// SqlServerFixture
internal Task<SessionTestHost> GetSessionHostAsync();

// CookieAuthHelper: unprotects the auth cookie on the response with the scheme's TicketDataFormat;
// throws when the cookie is absent or chunked.
public static AuthenticationTicket ReadAuthTicket(WebApplicationFactory<Program> factory, HttpResponseMessage response);
```

Every release completes its read through a `TaskCompletionSource` created with
`RunContinuationsAsynchronously`, so a release never runs the code under test on the test thread.

Rules for classes on the shared session host: `InitializeAsync` calls `await host.ResetAsync()`; each
class ensures its own users and roles under emails unique to it (other classes' `ResetIdentityAsync`
deletes them); each lockout case uses a user of its own (Identity stamps lockouts on the system clock,
IdentitySeeder.cs:139-141, for 15 real minutes); every provider scope a test creates is disposed by that
test (`using var scope`); every instant comes from `host.Clock.GetUtcNow()` and every span from
`host.Options` or the host's `IOptions<JwtOptions>`; assertions on reads filter on the test's own user
(`host.Reader.For(userId)`); the clock only moves forward, by whole seconds unless a case says otherwise,
because session claims are whole-second times. Bearer lifetime validation may read the system clock rather
than the host's `TimeProvider` (UNVERIFIED), so no session-host test uses an access token after advancing
the clock.

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.SessionStateReaderTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Configuration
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
- `src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs` — modified. `Cookie` (:49-52) adds
  `OnValidatePrincipal = ValidateCookiePrincipalAsync`. The class summary (:10-17) also names the
  per-request session check.
- `src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs` — modified:
  - `cookie.ExpireTimeSpan = sessionOptions.IdleTimeout;` in the `AddCookie` callback (:66-81), from the
    instance Phase 1 guarded; `SlidingExpiration` stays true (:70);
  - `services.AddSingleton<SessionCookieValidator>();`.
  - No explicit `TimeProvider` line. Learn's ISystemClock breaking-change page states the authentication
    options' `TimeProvider` "can be set directly or by registering a provider in the dependency injection
    container", and `CookieOptions_ShouldUseTheHostsTimeProvider` checks it on the session host.
    Contingency: if that test is red, the coder adds
    `services.AddOptions<CookieAuthenticationOptions>(EnvanexAuthenticationSchemes.Cookie).Configure<TimeProvider>((cookie, timeProvider) => cookie.TimeProvider = timeProvider);`
    and reports it in PHASE_COMPLETE.
- `tests/Envanex.IntegrationTests/Fixtures/CookieAuthHelper.cs` — modified: adds `GetAuthCookieValue`,
  `CreateClientWithAuthCookie` and `SignInForAuthCookieAsync`.
- `tests/Envanex.IntegrationTests/Fixtures/SessionTestThrowController.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/SessionTestHost.cs` — modified: adds the controller's assembly as
  an application part (`services.AddControllers().AddApplicationPart(typeof(SessionTestThrowController).Assembly)`
  in `ConfigureTestServices`). That a part added there is discovered is UNVERIFIED; if the throwing request
  answers 404, the coder reports.
- `tests/Envanex.IntegrationTests/Sessions/CookieSessionRevalidationTests.cs` — created.
- `tests/Envanex.IntegrationTests/Blazor/CookieSchemeOptionsTests.cs` — modified (one case).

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

// Test fixtures
public static string GetAuthCookieValue(HttpResponseMessage response);
// No cookie container and no redirects; every request carries this auth cookie.
public static HttpClient CreateClientWithAuthCookie(WebApplicationFactory<Program> factory, string authCookieValue);
public static Task<string> SignInForAuthCookieAsync(WebApplicationFactory<Program> factory, string email, string password);

[Route("session-test/throw")]
public sealed class SessionTestThrowController : ControllerBase
{
    [HttpGet] public IActionResult Throw();   // throws InvalidOperationException; outside /api, so the cookie scheme applies
}
```

Behaviour, per authentication pass:

1. One clock read, `now`. `CheckLocally(principal, now)`; a non-`Valid` verdict rejects, with no store access.
2. Not due (`now < ValidatedAt + RevalidationInterval`): accept. No store read, no renewal.
3. Due: `CheckAsync(principal, latestVerdictAt: null, HttpContext.RequestAborted)`. Its `ApplyBefore` is
   `min(t_c + ValidationDeadline, EndsAt)`: an in-flight check stops waiting at the earlier of its deadline
   and the cap (H1).
4. After the await, one clock read. `Valid` and that time before `ApplyBefore`:
   `ReplacePrincipal(new SessionTimes(StartedAt, check.ValidatedAt).ApplyTo(principal))` and
   `ShouldRenew = true`. The renewal moves `IssuedUtc` and `ExpiresUtc` (AR-C3); the idle timeout slides,
   and the cap rides on `StartedAt`, not on `ExpiresUtc` (AR-K3). `Valid` at or after `ApplyBefore` is never
   applied: it rejects as `LifetimeExceeded` when the time is at or past the cap, otherwise as
   `DeadlineExceeded`.
5. Reject means `RejectPrincipal()`, then `SignOutAsync(EnvanexAuthenticationSchemes.Cookie)`, then an
   Information log with EventId 3101 carrying the user id when readable and the verdict. The request
   continues anonymous: the fallback policy answers 302 to `/login` on a page, and anonymous-open endpoints
   (static assets, `/_blazor`, `/login`, `/Error`, `/not-found`) still serve.
6. An `OperationCanceledException` from an aborted request propagates. A store failure is a verdict, never
   an exception, so it cannot reach `UseExceptionHandler` and `/Error` stays reachable. That closes the
   bare-500 path (R2 S1).
7. Failure policy, this path (G = 0): transient, deadline and unexpected failures all reject; cancellation
   by the request propagates. Access is lost early, never late (R2 S2 table, row 1).

Read guarantee (H8). A pass whose cookie is not due reads nothing; a pass whose cookie is due reads the
store once. Nothing coordinates passes. N requests in flight with one due cookie read N times; each renews
its own response, and the browser keeps the last `Set-Cookie`. A request re-executed by the status-code
pages (Program.cs:171, `createScopeForStatusCodePages: true`) or by the exception handler (Program.cs:152,
`createScopeForErrors: true`) makes one more pass in a new scope with the same request cookie, so it reads
once per pass: two reads for one re-execution, three for a status-code re-execution that throws. These
re-execution counts are by reading (a new scope resolves a new authentication handler) and UNVERIFIED; the
two re-execution tests settle them, and if either observes another count, the coder stops and reports.

### Tests to add

`CookieSessionRevalidationTests` (shared session host; sign-in through the real form via
`CookieAuthHelper.SignInAsync(host.Factory, ...)` unless a case says otherwise; "past the interval" is
`host.Options.RevalidationInterval + 1 s`):

- `CookieOptions_ShouldUseTheHostsTimeProvider` (F4: `IOptionsMonitor<CookieAuthenticationOptions>.Get(Cookie).TimeProvider`
  is reference-equal to the host's registered `TimeProvider`)
- `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie`
- `Cookie_OnceDue_ShouldReadOnceAndRenewWithTheCheckStartAsValidatedAt` (via `ReadAuthTicket`: `StartedAt`
  unchanged, `ValidatedAt` the floored check start)
- `Cookie_AfterARevocation_ShouldRedirectToLoginAndClearTheCookieAtTheNextDueRequest` (Theory: stamp change;
  role removal, asserting first that the stamp did not move; role addition; deletion. Asserts Information
  3101)
- `Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid` (the lockout decision: five wrong
  `POST /api/auth/login` from another client, on a user of its own)
- `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` (F5: kept active by a request every
  `RevalidationInterval + 1 min`, each one due and renewed, until the last renewal falls less than one
  interval before the cap; with the shipped values that is 23 requests, the last at `S + 713 min`, due
  again at `S + 743 min`. Then a request at `cap - 1 s` is accepted without a read, and a request at the cap
  is rejected without a read: only the per-request local check can tell them apart)
- `Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored`
- `Cookie_WhenTheStoreHangs_ShouldBeRejectedAtTheDeadline` (deadline item: non-cooperative read, request in
  flight, `Clock.Advance(ValidationDeadline)`, then 302, the cookie cleared, Warning 3001)
- `Cookie_WhenTheCheckIsDue_ShouldHandTheStoreATokenCancelledAtTheDeadline` (token item)
- `Cookie_WhenTheStoreThrows_ShouldRejectTheSessionAndStillServeTheErrorPage` (302 on a page, the cookie
  cleared, Error 3002; then `GET /Error` from `CreateClientWithAuthCookie` with the old due cookie and the
  store still throwing answers 200)
- `Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession` (F6: reader in
  `Hang(observeToken: true)`; the client cancels; the recorded token is cancelled; no 3101 and no 3002 for the
  user. That TestServer raises `RequestAborted` on a client cancellation is UNVERIFIED; if it does not, the
  coder reports, and the branch is recorded as unreached by tests)
- `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce` (one client and its cookie
  container: the first due request renews, the next requests carry the renewed cookie)
- `Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore` (H8: four clients from
  `CreateClientWithAuthCookie` with one due cookie; `SnapshotAndHold`; `WaitForCallAsync(4)` proves four
  reads in flight; release; four 200s, each renewing)
- `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass` (H8: one due
  request to an unmatched page path answers 404 with the not-found page; two reads)
- `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass` (H8: one due
  request to `/session-test/throw` answers 500 with `/Error`'s body; two reads)
- `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater`
  (H1, change 2: a due request at a whole-second `t0`; `SnapshotAndHold`; after the call, advance 1 s and
  change the stamp; advance to `t0 + ValidationDeadline - 1 s`; release. The renewed ticket's `ValidatedAt` is
  `t0`. A request at `t0 + I - 1 s` is accepted without a read; a request at `t0 + I` reads and is rejected)
- `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject` (the cap falls `k` whole
  seconds after the check starts, `0 < k < ValidationDeadline`; non-cooperative read; at the cap the request
  answers 302 with `LifetimeExceeded`, and the store's token is cancelled)
- `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` (H1: the cap falls `k` whole seconds
  after the check starts, `0 < k < ValidationDeadline`; `SnapshotAndHold` with a valid state;
  `host.TimeProvider.AdvanceOnNextRead` to the cap; release; the request answers 302 with
  `LifetimeExceeded`. Evidence that the branch under test ran, whichever read took the advance: no Warning
  3001 for the user, so the check decided `Valid` and the validator's application-time read refused it)
- `BlazorHubRequest_WithARevokedSessionPastTheInterval_ShouldReachTheHubAnonymous` (Theory:
  `POST /_blazor/negotiate?negotiateVersion=1`, `GET /_blazor?id=00000000000000000000000000000000`; the
  store was read and the auth cookie cleared; no 302. The HTTP half of "a new circuit starts from a
  validated principal")
- `StaticAssetRequest_WithARevokedSessionPastTheInterval_ShouldServeTheAssetAndClearTheCookie` (F6:
  `GET /favicon.png` answers 200, one read, the auth cookie cleared)
- `CookieLogs_ShouldCarryTheUserIdAndNeverTheEmail`

`CookieSchemeOptionsTests` addition (shared host):

- `TestHost_CookieOptions_ShouldExpireAfterTheIdleTimeoutAndSlide` (`ExpireTimeSpan` equals the pinned
  `IdleTimeout`; `SlidingExpiration` true)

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

## Phase 3: Circuit revalidation through one write point

### Files

- `src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs` — rewritten. The
  base class becomes `AuthenticationStateProvider`; the class implements
  `IHostEnvironmentAuthenticationStateProvider` and `IDisposable`, becomes `internal sealed partial`, and
  runs its own revalidation. It holds exactly one field of type `System.Threading.Lock`, the lock of B1
  (the tests find it by reflection; this is a structural rule, not a seam). The stale remark about lockout
  (:16-18, R2 S4) and the `ValidateSecurityStampAsync` seam (:55-80) go.
- `src/Envanex.Web/Program.cs` — modified: the comment at :52-53 only, saying the provider is the one write
  point for the circuit's and static rendering's authentication state. :55 is unchanged, and no
  `IHostEnvironmentAuthenticationStateProvider` registration is added. Advisor reading of the framework
  source, not in an advisor record (UNVERIFIED): static rendering first casts the resolved
  `AuthenticationStateProvider` and sets `Task.FromResult(...)` (EndpointHtmlRenderer.cs:94-99 at
  v10.0.0), then calls `SetAuthenticationState` on every registered
  `IHostEnvironmentAuthenticationStateProvider`, passing the provider's own `GetAuthenticationStateAsync()`
  task (:101-109); the framework registers only `AuthenticationStateProvider`
  (ComponentServiceCollectionExtensions.cs:112, RazorComponentsServiceCollectionExtensions.cs:71); the hub
  casts as well (CircuitHost.cs:632-636 at v10.0.11). An interface registration would therefore make every
  static render write the state twice: two generations, two runs, two notifications. The cast reaches the
  provider without it. `StaticRender_ShouldWriteTheAuthenticationStateOnce` settles the static-rendering
  half; 7b's live test settles the hub's.
- `tests/Envanex.IntegrationTests/Blazor/SecurityStampRevalidationTests.cs` — deleted. Its two cases move
  into `CircuitSessionRevalidationTests`.
- `tests/Envanex.IntegrationTests/Fixtures/ProviderLockProbe.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/StateWriteCounter.cs` — created: a test-only `IStartupFilter`
  whose middleware, at the start of a request, resolves the request's `AuthenticationStateProvider` and
  counts its `AuthenticationStateChanged` notifications under the request's `TraceIdentifier`.
- `tests/Envanex.IntegrationTests/Sessions/CircuitSessionRevalidationTests.cs` — created.
- `tests/Envanex.IntegrationTests/Sessions/CircuitStateWriteTests.cs` — created.

### Signatures

```csharp
internal sealed partial class RevalidatingIdentityAuthenticationStateProvider
    : AuthenticationStateProvider, IHostEnvironmentAuthenticationStateProvider, IDisposable
{
    public RevalidatingIdentityAuthenticationStateProvider(
        SessionVerdictService verdicts,
        IOptions<EnvanexSessionOptions> options,
        TimeProvider timeProvider,
        ILogger<RevalidatingIdentityAuthenticationStateProvider> logger);

    // The current state, read under the lock. Throws InvalidOperationException, as
    // ServerAuthenticationStateProvider does (UI advisor record S4), while no state has been set.
    public override Task<AuthenticationState> GetAuthenticationStateAsync();

    // The member the hub (CircuitHost.SetCircuitUser) and static rendering call, both through a
    // cast. One of the provider's two kinds of write; the other is a verdict its own run applies.
    public void SetAuthenticationState(Task<AuthenticationState> authenticationStateTask);

    // The run task of the current generation, or a completed task when that generation runs
    // nothing. Internal for the integration tests (Envanex.Web.csproj:4). See B12.
    internal Task CurrentRun { get; }

    public void Dispose();
}

// Test fixtures
internal static class ProviderLockProbe
{
    // The provider's single System.Threading.Lock field, found by reflection; throws unless exactly one exists.
    public static System.Threading.Lock FindLock(RevalidatingIdentityAuthenticationStateProvider provider);

    // A dedicated (non-pool) thread, so its wait state is observable.
    public static Thread StartThread(Action action);

    // Completes once the thread's ThreadState includes WaitSleepJoin; fails after the real-time bound.
    public static Task WaitUntilBlockedAsync(Thread thread, TimeSpan bound);
}

internal sealed class StateWriteCounter
{
    public int CountFor(string traceIdentifier);
}
```

Behaviour contract (each item is tested, or listed under "Unreached or argued"):

- **B1. One write point (H2).** Every state write goes through one private method under one
  `System.Threading.Lock`: `SetAuthenticationState` from the hub on start, reconnect and resume (AR-C6) and
  from static rendering (advisor reading of EndpointHtmlRenderer.cs:94-99, UNVERIFIED), both reaching it by
  a cast, and every verdict the provider's run applies. The lock is used only through C#'s `lock`
  statement, so an `await` inside it is a compile error (CS1996). The provider does not subscribe to its
  own `AuthenticationStateChanged`.
- **B2. A state set (H1).** The principal is parsed before the lock (`SessionPrincipal.TryRead`, pure).
  Inside the lock, one clock read, then the decision and the write together:
  - a task that is not complete at the set (pending): anonymous is published instead, with Information 3202
    (`PrincipalUnreadable`) after the lock; no run and no wait. Nothing the task later completes with is
    ever applied, so it grants no access, and the latest verdict moment and the cap never depend on its
    completion (Session bound). Advisor reading, not in an advisor record (UNVERIFIED): both framework
    writers pass completed tasks (CircuitHost.cs:636 at v10.0.11 and EndpointHtmlRenderer.cs:98 at
    v10.0.0, both `Task.FromResult`), so this branch is defensive; were a framework writer to pass a pending
    task, the circuit would show anonymous, which fails closed. This is the advisor's preference, chosen by
    this plan (OQ-13);
  - a task that is faulted or cancelled at the set: anonymous is published instead, with Error 3201 after
    the lock; no run;
  - a completed task with an unauthenticated principal: published as given; no run;
  - a completed task with an authenticated principal that is unreadable, carries a session time later
    than now, is at or past its cap, or is at or past its latest verdict moment
    (`LatestVerdictAt(ValidatedAt)`): anonymous is published instead, in the same write, with Information
    3202 after the lock; no run;
  - otherwise the task is published as given and a run starts for it, anchored at the principal's
    `ValidatedAt`: never at the time of the set and never at the run's start.

  In the real hub every principal it sets has just passed the cookie path (R2:189-194), so its
  `ValidatedAt + I` lies ahead of the HTTP request that carried it; the sign-out at a set is defensive.
- **B3. The run.** Anchor `a` = the principal's `ValidatedAt`. Loop: if `DueAt(a)` is at or after the cap,
  wait until the cap (`Task.Delay` on the `TimeProvider`, computed from the absolute instant) and apply
  `LifetimeExceeded`. Otherwise wait until `DueAt(a)`, with no wait when it has passed, then
  `CheckAsync(principal, latestVerdictAt: LatestVerdictAt(a), runToken)`, so its `ApplyBefore` is
  `min(a + I + δ, cap)`. A `Valid` that B4 applies sets `a = check.ValidatedAt` and loops. Anything else,
  or a `Valid` that B4 refuses, publishes anonymous with Information 3202, and the run ends. Every wait is
  bound to the run's token.
- **B4. A verdict is applied only while its generation is current and before its `ApplyBefore`.** Inside
  the lock: compare the generation; read the clock once; compare it with `ApplyBefore`; then write (an
  anonymous state for a sign-out; nothing for an applied `Valid`). A superseded or disposed generation's
  verdict is discarded, whatever it is (K1). A `Valid` read at or after `ApplyBefore` becomes
  `LifetimeExceeded` when the time is at or past the cap, else `DeadlineExceeded`. An external
  `SetAuthenticationState` and a verdict take the same lock, so whichever enters first is ordered first: a
  verdict computed for an older generation loses to any write made after its set, and a write made after a
  verdict's application supersedes it.
- **B5.** Cancellation of the run's token, by supersede or dispose, ends the run quietly: no state change,
  no Error log.
- **B6. Error 3201** has two sources: a state task that is faulted or cancelled at the set (B2), and an
  exception that escapes a run, which can only be a subscriber's exception rethrown to the run after its
  own delivery (B10). For the second, the run publishes anonymous if its generation is still current, and
  ends. A run never faults.
- **B7.** `Dispose` cancels the current run's source. Later writes are stored and delivered but start no
  run. No verdict is applied after `Dispose`.
- **B8. Tokens and outstanding reads.** The run's token is the token the verdict service receives and, linked
  with the deadline, the token the store receives. Each generation has at most one read in flight. A read's
  token is cancelled at the earliest of its generation's supersede, the disposal and its `ApplyBefore`; a
  read that honours it ends there, and a read that does not keeps its own scope until it ends (Phase 1, C6).
  Three state sets during one hung check therefore leave three reads, each token cancelled by the deadline.
  Each run owns its cancellation source and disposes it when it ends; a write only cancels the superseded
  run's source, after the lock.
- **B9. The bound.** As section Session bound: every generation's anchor is a validation instant at or
  before any revocation R it has to catch, every check's `ApplyBefore` is at most `a + I + δ`, and so the
  circuit is anonymous by `R + I + δ` however many reconnects, resumes or new circuits came between. AR-K2's
  sum of the cookie window, the circuit interval and the validation time collapses to one interval and one
  deadline.
- **B10. Write order and notification order (H2).**
  - What the write order guarantees: the lock totally orders the writes. Each write increments the
    generation and replaces the state in one critical section, and `GetAuthenticationStateAsync` returns the
    state of the latest write.
  - What the notification order guarantees, and nothing more: the generations raised strictly increase, and
    after the last write the newest state is raised. A raised state may already have been replaced by a newer
    write when a subscriber handles it; that newer state's notification follows. So subscribers see the
    newest state eventually, never in reverse order, and not necessarily every state.
  - The delivery loop. A write that finds the delivery role free takes it in the write's own critical
    section and becomes the deliverer. After its lock the deliverer repeats: in one critical section, if
    the raised generation equals the current one, it releases the role and stops; otherwise it records the
    current generation as raised and takes the current state; then, outside the lock, it raises that state
    through the base `NotifyAuthenticationStateChanged`. The last "nothing newer" check and the release of
    the role are one critical section, and every write increments the generation in its own critical
    section, so a write either comes before that check and is raised by this deliverer, or comes after the
    release and takes the role itself: a write that finds a delivery in progress is never left undelivered.
  - The exception path. A subscriber's exception does not end the loop: the deliverer catches it, keeps
    looping until the release above, and only then rethrows to the writer that was delivering, as the base
    class's event would: the exception itself when there was one, an `AggregateException` when there were
    more. A newer state is therefore never left undelivered by a throwing subscriber. Within one raise,
    subscribers after the throwing one in the event's invocation list follow the base event's semantics.
  - Input to 7b: a security decision reads the provider's current state (`GetAuthenticationStateAsync`),
    never a delivered snapshot such as a cascaded `Task<AuthenticationState>` or a value a component kept
    from a notification.
- **B11. What runs inside the lock.** A write's critical section: the generation compare (verdicts only),
  one `TimeProvider.GetUtcNow()` call, and the field writes (state, generation, the current run's source,
  the delivery role). A delivery's critical section: the raised-versus-current compare, then either the role
  release or the raised-generation update and the state read; no clock read. Nothing else runs inside the
  lock: no event, no cancellation, no run start, no logging. After a write's lock, in this order: cancel the
  superseded run's source, start the new run if any (it runs inline to its first await), deliver, log.
  After a check returns, the run's first clock read is the one inside the lock.
- **B12. `CurrentRun`, the one test-facing member.** Internal and read-only, with no production caller. It
  replaces the internal `ValidateSecurityStampAsync` the current tests call (SecurityStampRevalidationTests.cs:57).
  Without it, a test of "a superseded verdict changes nothing" has no completion point to await except
  wall-clock time, which would make it non-deterministic. It changes no behaviour, and no other type in this
  plan gains a seam; the tests' reflection on the provider's lock (`ProviderLockProbe`) reads a field and
  adds nothing to `src/`.

Failure policy, this path (G = 0): transient, deadline and unexpected failures all fail closed; the run's
own cancellation is quiet. This matches today's base class for transient and unexpected failures (AR-C5)
and fixes its non-quiet cancellation path (AR-C5, K1).

Framework claims, UNVERIFIED, and what settles them:
- That static rendering writes once, through the cast, with a completed task, and reaches no other write
  path because no `IHostEnvironmentAuthenticationStateProvider` is registered (EndpointHtmlRenderer.cs:94-109
  at v10.0.0, ComponentServiceCollectionExtensions.cs:112, RazorComponentsServiceCollectionExtensions.cs:71):
  settled in 7a by `StaticRender_ShouldWriteTheAuthenticationStateOnce`, by
  `AuthenticatedShellTests.GetHome_WhileSignedInAsAnAdministrator_ShouldRenderTheSignedInUsersEmailInTheNavMenu`
  and by `LoginPageTests` passing against the new provider: if the framework never set the state, the
  provider would throw on the first read and those renders would fail.
- That the hub writes through the same cast with a completed task on start, reconnect and resume
  (CircuitHost.cs:627-638 at v10.0.11): settled by 7b's
  `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider`.
- That nothing in the framework requires a `ServerAuthenticationStateProvider` instance: settled in 7a by
  the Blazor test folder and in 7b by the live tests.

Unreached or argued, with the reason:
- The old B7's unsubscribe: there is no subscription to the provider's own event (B1).
- A `TimeProvider` that calls back into the provider from inside the lock: no production `TimeProvider`
  does; `System.Threading.Lock` would re-enter. Not tested.
- A write landing between a delivery's last check and its release: there is no such point, because B10 makes
  them one critical section. The tests below place a write at the latest point an observer can reach, a
  deliverer blocked at that critical section; no test separates the two parts without a seam, so the single
  critical section is also a code-review item.

### Tests to add

`CircuitSessionRevalidationTests` (shared session host). Providers are resolved from
`host.Factory.Services.CreateScope()`, disposed by each test. Principals come from `SessionPrincipalFactory`
with chosen whole-second times. A state is set through `SetAuthenticationState`, the call `SetCircuitUser`
makes (AR-C6). A "reconnect" is a second call on the same provider; a "new circuit" is a provider from a new
scope. A flip is awaited through `AuthenticationStateChanged`; "nothing applied" is asserted after awaiting
the generation's `CurrentRun`, captured right after its set.

- `AuthenticationStateProvider_ShouldBeTheRevalidatingIdentityProvider` (moved)
- `TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider` (a scope's
  `GetServices<IHostEnvironmentAuthenticationStateProvider>()` holds no instance of the provider's type)
- `StaticRender_ShouldWriteTheAuthenticationStateOnce` (Theory: a signed-in `GET /`, an anonymous
  `GET /login`; a host from `_fixture.WebApplicationFactory.WithWebHostBuilder` with `StateWriteCounter`;
  one notification for the request. Two writes on the request's thread would each finish their delivery
  before returning, so a count of one shows one write)
- `Provider_BeforeAnyStateIsSet_ShouldThrowLikeTheFrameworkProvider`
- `Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun`
- `Provider_BeforeTheCheckIsDue_ShouldNotReadTheStore`
- `Provider_AfterARevocation_ShouldSignTheCircuitOutAtItsNextCheck` (Theory: stamp change, moved and
  extended; role removal; role addition; deletion. Asserts Information 3202)
- `Provider_AfterFailedSignInsLockTheUserOut_ShouldKeepTheCircuitSignedIn` (the lockout decision; a user of
  its own)
- `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart` (the anchor is the floored check
  start)
- `Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime` (validated at T0; at
  `T0 + I - 1 min` set the same principal again; one read at `T0 + I`, not at `T0 + 2I - 1 min`)
- `Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime`
- `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`
  (validated at T0, revoked at `T0 + 10 min`, new circuit at `T0 + 29 min`; anonymous by `T0 + I`, which is
  before `R + I + δ`: B9)
- `Provider_ForAnOverduePrincipal_ShouldCheckAtOnceWithTheRemainingDeadline` (`ValidatedAt = now - I - k` for
  `k` whole seconds, `0 < k < δ`; non-cooperative read; still authenticated at `now + δ - k - 1 s`,
  anonymous at `now + δ - k`, not at `now + δ`)
- `Provider_WhenTheSetPrincipalFailsItsLocalCheck_ShouldPublishAnonymousWithoutReadingTheStore` (Theory: no
  session times; past the cap; past its latest verdict moment; a session time later than now. A subscriber
  attached before the set sees anonymous only)
- `Provider_AtTheAbsoluteLifetime_ShouldSignTheCircuitOutWithoutReadingTheStore` (the cap falls before the
  due time; anonymous at the cap)
- `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline` (change
  1: `ValidatedAt = now - I`, so the check starts at T with `ApplyBefore = T + δ`; `Hang(observeToken: false)`;
  the same principal set again at `T + δ/3` and `T + 2δ/3`, with `WaitForCallAsync` before each set;
  authenticated at `T + δ - 1 s`, anonymous at `T + δ`; three reads for the user, all three tokens cancelled)
- `Provider_WhenTheStateIsSetRepeatedlyDuringASlowCooperativeCheck_ShouldStillSignOutByTheFirstChecksDeadline`
  (the same with `Hang(observeToken: true)`: each superseded read ends at its supersede; anonymous at
  `T + δ`; three reads, none outstanding afterwards)
- `Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval`
  (change 2: the check starts at a whole-second `t0`; `SnapshotAndHold`; stamp changed after the call;
  release at `t0 + δ - 1 s`; the Valid is applied; no read at `t0 + I - 1 s`; a read at `t0 + I`; anonymous
  after it)
- `Provider_WhenACheckSpansTheAbsoluteLifetime_ShouldSignTheCircuitOutAtTheCap` (the cap falls `k` whole
  seconds after the check starts, `0 < k < δ`; non-cooperative read; anonymous at the cap, without waiting
  for the read)
- `Provider_WhenAValidVerdictIsAppliedAtTheCap_ShouldSignTheCircuitOutInstead` (H1: the cap falls `k` whole
  seconds after the check starts, `0 < k < δ`; `SnapshotAndHold` with a valid state;
  `host.TimeProvider.AdvanceOnNextReadUnder(providerLock, ...)` to the cap, so only B4's in-lock read can take
  it; release; anonymous with Information 3202 `LifetimeExceeded`, and no Warning 3001 for the user, so the
  check decided `Valid` and B4 refused it)
- `Provider_WhenTheStoreHangs_ShouldSignTheCircuitOutAtTheDeadline` (deadline item, non-cooperative read)
- `Provider_ShouldHandTheStoreTheRunsTokenAndCancelItWhenTheStateIsSuperseded` (token item)
- `Provider_WhenTheStoreThrows_ShouldSignTheCircuitOut` (Error 3002 from the service, Information 3202)
- `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (K1: read A hangs; the state
  is set again with a newer principal; A is released with the user deleted; after `await` of run A the newer
  principal is still the state)
- `Provider_WhenALateValidResultArrivesAfterTheDeadline_ShouldStaySignedOut`
- `Provider_WhenASupersededRunReceivesAValidVerdict_ShouldNotScheduleAnotherCheck` (F6: run A's read is held
  with a valid snapshot; superseded by a principal validated later; A released; run A completes; no read at
  A's would-be next due time)
- `Provider_WhenDisposedDuringACheck_ShouldCancelTheStoresTokenAndApplyNoVerdict`
- `Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun`
- `Provider_WhenSupersededOrDisposed_ShouldEndTheRunWithoutAnErrorLog` (Theory: supersede, dispose; B5)
- `Provider_WhenTheStateTaskIsPendingAtTheSet_ShouldPublishAnonymousAtOnceWithoutAReadOrARun` (a
  `TaskCompletionSource` task: `GetAuthenticationStateAsync` returns anonymous immediately; `CurrentRun` is
  completed; Information 3202 `PrincipalUnreadable`)
- `Provider_WhenAPendingStateTaskCompletesAfterItsLatestVerdictMoment_ShouldStayAnonymous` (the task completes,
  after the clock passes the principal's latest verdict moment, with an otherwise valid principal: no read,
  no run, no notification, still anonymous)
- `Provider_WhenAPendingStateTaskCompletesAfterTheCap_ShouldStayAnonymous` (the same, past the cap)
- `Provider_WhenAPendingStateTaskIsSupersededBeforeItCompletes_ShouldKeepTheNewerStateWhenItCompletes` (a
  completed valid state set after the pending one; the pending task then completes: the newer state stays,
  its run alone reads)
- `Provider_WhenDisposedWhileAStateTaskIsPending_ShouldApplyNothingWhenItCompletes`
- `Provider_WhenTheStateTaskIsFaultedOrCancelledAtTheSet_ShouldPublishAnonymousAndLogTheError` (Theory:
  faulted, cancelled; Error 3201; no run)
- `ProviderLogs_ShouldCarryTheUserIdAndNeverTheEmail`

`CircuitStateWriteTests` (shared session host; H2; no seam in `src/`). Evidence standard, for every case: an
ordering claim rests on observed facts, never on elapsed real time. The provider's lock comes from
`ProviderLockProbe.FindLock`. A clock read is shown to be made under that lock because `SessionTimeProvider`
blocks, advances or records only reads made while the reading thread holds it, and the in-lock reads are
recorded in order with their thread ids (`RecordReadsUnder`) and asserted. A writer that must wait at the
lock runs on a dedicated thread (`ProviderLockProbe.StartThread`) and is shown blocked
(`WaitUntilBlockedAsync`, ThreadState `WaitSleepJoin`) while the lock is known to be held. Inside every
subscriber, `providerLock.IsHeldByCurrentThread` is asserted false: notifications are raised outside the
lock. Real-time bounds (10 s) only turn a hang into a failure; they prove nothing. "The sign-out setup"
means: an overdue principal is set, its read hangs, the user is deleted, and the read is released, so the run
applies anonymous on a pool thread. Delivery cases that need no run use completed, unauthenticated states,
told apart by a claim.

- `Provider_WhenAnInvalidVerdictIsApplied_ShouldStartNoRunAndALaterStateSetShouldStartOne` (change 10: after
  the sign-out setup, the recorded in-lock reads are [the set's, the verdict's]; the generation's `CurrentRun`
  completes; the current `CurrentRun` is completed; one store read; then a fresh state set adds one in-lock
  read and starts a run that waits for its due time)
- `Provider_WhenASubscriberSetsAStateFromInsideANotification_ShouldNotDeadlockAndShouldDeliverItAfterwards`
  (the sign-out setup, with a subscriber that sets a new principal when it receives anonymous; inside the
  subscriber the lock is not held; the nested write's in-lock read is recorded on the subscriber's thread
  after the verdict's; the nested call returns without raising; notifications [anonymous, new]; the new
  state's run is waiting)
- `Provider_WhenAStateIsSetWhileAVerdictIsBeingApplied_ShouldWaitForTheLockAndKeepTheNewerState` (the
  external-writer race: the sign-out setup with `BlockNextReadUnder(providerLock)` armed before the release,
  so `Entered` shows B4's clock read blocked on a thread that holds the lock; `SetAuthenticationState(newer)`
  runs on a dedicated thread, observed blocked while the read is still held; the read is released; the writer
  thread ends; the recorded in-lock reads are [the verdict's, the writer's], on those two threads; the final
  state is the newer one, and no anonymous notification follows it)
- `Provider_WhenAStateIsSetWhileANotificationIsBeingDelivered_ShouldDeliverTheNewerStateAfterIt` (the
  notification-order race: the sign-out setup, with a subscriber attached after the first set that records at
  exit and blocks on its first notification, the run's anonymous; `SetAuthenticationState(newer)` runs on a
  dedicated thread, whose in-lock read is recorded and which ends without the subscriber having been called
  for it; releasing the subscriber yields records [anonymous, newer] and the newer state)
- `Provider_WhenTwoStatesAreSetDuringOneDelivery_ShouldDeliverOnlyTheNewest` (the same, with two sets during
  the blocked delivery: two more in-lock reads recorded; records [anonymous, newest]; the middle state is never
  raised)
- `Provider_WhenAStateIsSetAtTheEndOfADelivery_ShouldStillDeliverIt` (the exit race, B10: state S1 is set on a
  dedicated deliverer thread; its subscriber blocks inside the raise of S1; a dedicated holder thread enters
  the provider's lock; the subscriber is released, and the deliverer thread is observed blocked at the lock,
  that is, at its check-and-release section; the holder, still holding it, sets S2, whose in-lock read is
  recorded on the holder's thread and which returns without raising; the holder releases the lock; the
  deliverer raises S2; records [S1, S2]; a third set from another thread is then raised by that thread, so the
  role was released)
- `Provider_WhenASubscriberThrowsDuringADelivery_ShouldStillDeliverTheNewerStateAndRethrowAfterwards` (the
  exception path, B10. Theory: the subscriber throws once; it throws on every raise. S1 is set on a dedicated
  thread; inside the raise of S1, before throwing, the subscriber has S2 set on a second dedicated thread,
  which ends without raising; the deliverer catches, raises S2, releases the role, and then rethrows from the
  S1 caller: the exception itself, or an `AggregateException` of two; records [S1, S2]; the state is S2; a
  third set is raised by its own thread)
- `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun` (B6: the sign-out
  setup with a subscriber that throws on anonymous; Error 3201 with that exception; the run's task completes;
  the state stays anonymous)

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Blazor
dotnet format --verify-no-changes
dotnet test
```

`AuthenticatedShellTests`, `LoginPageTests`, `SignOutPageTests` and `CookieAuthPipelineTests` stay green:
static rendering sets the state through the provider, a run starts for a signed-in page, and the request
scope's disposal cancels it before anything is due.

---

## Phase 4: The demo account — marker, one transaction, lockout off, deletion while serving

### Files

- `src/Envanex.Infrastructure/Identity/DemoAccountMarker.cs` — created.
- `src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs` — modified. Signature unchanged. The lifecycle
  below. The remarks (:9-27) are rewritten for the marker, deletion, the one transaction and lockout; the
  accepted race now covers seeder against seeder only; the password line notes it is pending OQ-1.
- `src/Envanex.Infrastructure/Identity/IdentityService.cs` — modified: the condition at :82 becomes
  `user.LockoutEnabled && user.LockoutEnd > _timeProvider.GetUtcNow()`. `AccessFailedAsync` still writes
  `LockoutEnd` on a non-lockable user (AR-C4), so without this EventId 1002 claims a lockout that
  `IsLockedOutAsync` denies (R2 S4).
- `src/Envanex.Infrastructure/Identity/RefreshTokenService.cs` — modified: `IssueAsync` (:50-68) classifies
  the foreign-key failure (section Deletion while serving; below) and logs EventId 2004.
- `tests/Envanex.IntegrationTests/Fixtures/DemoSeederProvider.cs` — created: the provider-building helper now
  private at DemoAccountSeederTests.cs:274-297, shared, with an optional failure.
- `tests/Envanex.IntegrationTests/Fixtures/FailingDemoUserManager.cs` — created, with `DemoSeederFailure`,
  `DemoSeederStep` and `DemoSeederFailureKind` (the `CountingUserManager` pattern).
- `tests/Envanex.IntegrationTests/Fixtures/DeletingIdentityService.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/DeletingUserManager.cs` — created, with `UserDeletionPlan` and
  `DeletionPoint` (the `CountingUserManager` pattern, registered the way IdentityServiceTimingOrderTests.cs:194
  registers it).
- `tests/Envanex.IntegrationTests/Identity/DemoAccountSeederTests.cs` — modified: uses the helper; new cases.
- `tests/Envanex.IntegrationTests/Identity/IdentityServiceTests.cs` — modified: two cases.
- `tests/Envanex.IntegrationTests/Identity/RefreshTokenServiceTests.cs` — modified: one case.
- `tests/Envanex.IntegrationTests/Sessions/DemoDisableRevocationTests.cs` — created.
- `tests/Envanex.IntegrationTests/Sessions/DeletionWhileServingTests.cs` — created.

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

// RefreshTokenService, unchanged signature
public Task<Result<IssuedRefreshToken>> IssueAsync(Guid userId, CancellationToken ct = default);

// Test fixtures
internal static class DemoSeederProvider
{
    // With a failure, FailingDemoUserManager replaces UserManager<EnvanexUser> and the failure is a singleton.
    public static ServiceProvider Build(string connectionString, bool enabled, string email, string password, DemoSeederFailure? failure = null);
}

internal enum DemoSeederStep { Create, Mark, LockoutOff, AddToRole, Delete }
internal enum DemoSeederFailureKind { IdentityResultFailure, Exception }

internal sealed class DemoSeederFailure
{
    public DemoSeederFailure(DemoSeederStep step, DemoSeederFailureKind kind, int callNumber = 1);
    public bool Armed { get; set; }                       // true until a test disarms it to retry on the same provider
}

internal sealed class FailingDemoUserManager : UserManager<EnvanexUser>
{
    // The CountingUserManager constructor, plus DemoSeederFailure. Each override delegates to base first;
    // when armed for its step and call number, it then returns IdentityResult.Failed with the code
    // "InjectedFailure", or throws InvalidOperationException. The real write has happened by then.
    public override Task<IdentityResult> CreateAsync(EnvanexUser user, string password);
    public override Task<IdentityResult> AddClaimAsync(EnvanexUser user, Claim claim);
    public override Task<IdentityResult> SetLockoutEnabledAsync(EnvanexUser user, bool enabled);
    public override Task<IdentityResult> AddToRoleAsync(EnvanexUser user, string role);
    public override Task<IdentityResult> DeleteAsync(EnvanexUser user);
}

internal sealed class DeletingIdentityService : IIdentityService
{
    public DeletingIdentityService(IdentityService inner, IServiceScopeFactory scopeFactory);
    // Delegates; on success, deletes the user through a UserManager from a scope of its own (another
    // process, in effect), then returns the success.
    public Task<Result<AuthenticatedUser>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default);
}

internal enum DeletionPoint { BeforeAccessFailed, BeforeResetAccessFailedCount }

internal sealed class UserDeletionPlan
{
    public UserDeletionPlan(string email, DeletionPoint point);
    public string? StoreOutcome { get; }                  // what base returned: "Succeeded", the IdentityError codes, or the exception type
}

internal sealed class DeletingUserManager : UserManager<EnvanexUser>
{
    // The CountingUserManager constructor, plus UserDeletionPlan and IServiceScopeFactory. For the
    // plan's user and point only, deletes the user through a UserManager from a scope of its own,
    // then calls base and records what it returned or threw in StoreOutcome before passing it on.
    public override Task<IdentityResult> AccessFailedAsync(EnvanexUser user);
    public override Task<IdentityResult> ResetAccessFailedCountAsync(EnvanexUser user);
}
```

**Read phase.** In the lifecycle scope, before any write, roles included, as today
(DemoAccountSeeder.cs:70-71): enabled, the password guard (:61-63, unchanged), the account at `Demo:Email`
(`FindByEmailAsync`), every marked account (`GetUsersForClaimAsync(DemoAccountMarker.CreateClaim())`) and
their roles; disabled, the marked accounts and their roles only (`Demo:Email` is never read). "Marked" means
carrying the marker claim; "Viewer or no role" means holding no role other than `Viewer`.

**Outcome table** (F11: one wording for accounts with no role):

| `Demo:Enabled` | Account at `Demo:Email` | Other marked accounts | Outcome |
|---|---|---|---|
| true | holds a role other than `Viewer`, marked or not | any | `DemoAccount.HasOtherRoles` (existing), nothing written |
| true | unmarked, Viewer or no role | any | `DemoAccount.NotMarked` (new), nothing written |
| true | absent, or marked with Viewer or no role | one holds a role other than `Viewer` | `DemoAccount.HasOtherRoles` naming it, nothing written |
| true | absent | none, or each Viewer or no role | Roles; then one transaction: delete each other marked account, then create, mark, `SetLockoutEnabledAsync(false)` (after `CreateAsync`, which sets it true, AR-C4), add `Viewer`; commit |
| true | marked, Viewer or no role | none, or each Viewer or no role | Roles; then one transaction, only if something is to be written: delete each other marked account, add `Viewer` if missing, set lockout off if on; commit. Password unchanged (OQ-1) |
| false | never read | none | Roles only (today's outcome) |
| false | never read | one holds a role other than `Viewer` | `DemoAccount.HasOtherRoles` naming it, nothing written, roles included |
| false | never read | each Viewer or no role | Roles; then one transaction: delete each; commit |

**Order** (F11). Inside the transaction the deletions of other marked accounts come first and the configured
account's steps after them. The order changes no end state, since one transaction holds all of them, and
deleting first frees any user name or email an old account still holds before the insert.

**Lifecycle transaction** (H3).

- It holds every lifecycle write of one boot: `DeleteAsync` of each other marked account (enabled) or of
  each marked account (disabled), and `CreateAsync`, `AddClaimAsync(marker)`, `SetLockoutEnabledAsync(false)`
  and `AddToRoleAsync(Viewer)`.
- It does not hold `IdentityRoleSeeder.EnsureRolesAsync`, which opens its own scope (IdentityRoleSeeder.cs:25),
  runs after the read phase and commits on its own before the transaction begins; roles are structural and
  idempotent. It does not hold the read phase.
- One context: the lifecycle scope (`services.CreateAsyncScope()`) resolves `EnvanexIdentityDbContext` and
  `UserManager<EnvanexUser>`; the manager's `UserStore` writes through that same instance
  (`AddEntityFrameworkStores<EnvanexIdentityDbContext>`, IdentityInfrastructureExtensions.cs:57, checked by
  `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext`);
  `context.Database.BeginTransactionAsync(ct)` opens the transaction on it, and every `SaveChanges` the
  manager makes enlists in it. That Identity opens no transaction of its own is UNVERIFIED (R2:995-996); the
  rollback theories settle it.
- The commit comes after the last write succeeded. An `IdentityResult` failure returns its code without
  committing; an exception propagates; either way the transaction's disposal rolls back.
- One attempt per call. `SeedAsync` owns its scope, context and transaction, and nothing it tracks outlives
  the call. A retry, whether the next boot, a second call on the same provider, or a retrying execution
  strategy 7c may wrap around the attempt (R2:990-996: a user-initiated transaction then needs
  `CreateExecutionStrategy`), starts in a new scope with an empty change tracker.
- Argued, not tested: a process that stops before the commit leaves the transaction uncommitted, and SQL
  Server rolls it back when the connection closes; the exception cases exercise the same no-commit path.

**Seeder against seeder** (OQ-9, kept apart from the above). Two boots in the lifecycle at once: the loser's
insert waits on the winner's uncommitted key and then fails on `UserNameIndex` or `EmailIndex`, or its
delete finds nothing; its transaction rolls back and its boot fails, and the next boot converges. Accepted as
today (roadmap :206), decided in 7c with the restart model.

**Unmarked accounts** (H4). No code path adopts, marks or deletes an unmarked account. An enabled boot
refuses one at `Demo:Email` with `DemoAccount.NotMarked`, and the host does not start; a disabled boot never
reads `Demo:Email`, so the account stays live: it signs in through both doors with its old password and is
revalidated like any user. The local migration, for a developer database seeded by an older build, is a
documented manual procedure: identify the account at `Demo:Email` and verify it by its `Id` (its row, its
roles, the absence of the marker claim, its refresh-token count), then delete it only with the human's
separate approval given at that time; after that an enabled boot creates the marked account. This plan grants
no permission to delete data. 7c precondition: no deployed database holds an unmarked demo account before
7c's first enabled boot creates the marked one.

**Errors.** New codes, inline `Error`s as today (never mapped to HTTP; boot converts them to exceptions,
IdentitySeedingExtensions.cs:23-27): `DemoAccount.NotMarked`, `DemoAccount.MarkFailed`,
`DemoAccount.LockoutUpdateFailed`, `DemoAccount.DeleteFailed`; `DemoAccount.CreateFailed` and
`DemoAccount.AddToRoleFailed` keep their meaning. Messages name the email and the Identity codes, never the
password.

**`IssueAsync`** (H10). A `DbUpdateException` whose inner `SqlException.Number` is 547 on the insert, the
table's one foreign key (RefreshTokenConfiguration.cs:52-56; no check constraint), means the user no longer
exists: `ChangeTracker.Clear()` (the RotateAsync pattern, :164-167), an Information log with EventId 2004
carrying the user id, and `Result.Failure<IssuedRefreshToken>(AuthErrors.InvalidCredentials)`, the answer the
credential check would have given a moment later. `LoginCommandHandler` forwards it (:50-54), so the REST
door answers 401 with the same detail as a wrong password. That SQL Server raises 547 here is UNVERIFIED in
the repository; `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing` settles
it.

**The credential check's own writes** (H10). No production change: by reading, `AccessFailedAsync` and
`ResetAccessFailedCountAsync` on a deleted row return `IdentityResult.Failed` (`ConcurrencyFailure`), which
`IdentityService` ignores, and the paths after them answer `InvalidCredentials` (section Deletion while
serving). The `DeletionWhileServingTests` theories below show it at both doors; each records the store's
outcome (`UserDeletionPlan.StoreOutcome`) in the test output. If a door answers 500 because the store threw,
the coder stops and reports: catching it is then a planner decision.

Whether the claims factory copies the marker into a cookie principal is UNVERIFIED (R2 D1).
`DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie` settles it, because 7b's demo badge
reads the marker there. If that test is red, the coder stops and reports: where the badge reads the demo
state then becomes a question for 7b.

### Tests to add

`DemoAccountSeederTests` (existing cases stay):

- `SeedAsync_WhenDemoIsEnabled_ShouldCreateTheAccountMarkedLockoutDisabledAndInViewer`
- `SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailWithNotMarkedAndChangeNothing` (Theory: no role,
  `Viewer`; no claim added, roles table untouched)
- `SeedAsync_WhenTheMarkedAccountExists_ShouldConvergeItToViewerWithLockoutDisabled`
- `SeedAsync_WhenTheMarkedAccountExists_ShouldLeaveItsPasswordUnchanged` (pins today's behaviour pending OQ-1)
- `SeedAsync_WhenDemoIsDisabled_ShouldDeleteEveryMarkedAccountWithItsClaimsRolesAndRefreshTokens`
- `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail`
- `SeedAsync_WhenDemoIsDisabledAndAMarkedAccountHoldsAnotherRole_ShouldFailAndChangeNothing`
- `SeedAsync_WhenDemoIsDisabledAndNoMarkedAccountExists_ShouldSucceed`
- `SeedAsync_WhenDemoEmailChanged_ShouldCreateTheNewAccountAndDeleteThePreviousOne`
- `SeedAsync_WhenAPreviousMarkedAccountHoldsAnotherRole_ShouldFailAndChangeNothing`
- `SeedAsync_WhenAPreviousMarkedAccountHoldsNoRole_ShouldDeleteIt`
- `SeedAsync_WhenAnEnabledBootFailsAtAStep_ShouldRollBackEveryWriteAndARetryShouldConverge` (Theory: Create,
  Mark, LockoutOff, AddToRole and Delete of a previous marked account, each by `IdentityResultFailure` and by
  `Exception`. Asserts: the step's error code, or the injected exception escaping; the involved accounts'
  rows, claims, roles and refresh tokens exactly as before the call, so no unmarked account at `Demo:Email`;
  then, with the failure disarmed, `SeedAsync` on the same provider succeeds and converges; then a new normal
  provider's `SeedAsync` succeeds and writes nothing)
- `SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge`
  (Theory: both kinds; two marked accounts; the first deletion is rolled back)
- `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext` (the `UserStore` behind a scope's
  manager exposes the scope's `EnvanexIdentityDbContext`)
- `DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn` (demo-enabled host, real clock; roadmap :204)
- `DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie` (via `ReadAuthTicket`)

`IdentityServiceTests`:

- `ValidateCredentialsAsync_FiveWrongPasswordsOnALockoutDisabledUser_ShouldNotLogLockedOut`
- `ValidateCredentialsAsync_AfterFiveWrongPasswordsOnALockoutDisabledUser_ShouldAcceptTheRightPassword`

`RefreshTokenServiceTests`:

- `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`

`DemoDisableRevocationTests` (shared session host). `InitializeAsync` boots the shared host
(`_fixture.WebApplicationFactory.Server`) and the session host before any write, because every
`Demo:Enabled=false` boot now deletes marked accounts. The demo is enabled and disabled by calling
`DemoAccountSeeder.SeedAsync` on `DemoSeederProvider.Build(...)`, which is what the next boot does. Every case
runs a positive control between enable and disable (sign-in works, refresh answers 200, the cookie is
accepted, the circuit is authenticated, as the case needs), so a refusal cannot come from anything but the
case's own disable:

- `DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest` (deciding test, cookie: still accepted at
  `V + I - 1 s`, the documented window; rejected at `V + I`)
- `DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck` (deciding test, circuit, provider level)
- `DemoDisable_ShouldRefuseTheDemoRefreshToken` (`POST /api/auth/refresh` answers 200 before and 401 after)
- `DemoDisable_ShouldRefuseNewSignInsThroughBothDoors` (both doors succeed before; after, the API answers 401
  and the form 200 with `#login-error` and no auth cookie)
- `DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime` (on the shared, real-clock host: a
  read with the demo's access token answers 200 before and after the disable, and the token's `exp - iat`
  equals the host's `Jwt:AccessTokenMinutes`. The expiry is AuthPipelineTests.cs:92's case)
- `Deletion_ShouldRefuseTheUsersRefreshToken` (the framework's deletion case for the refresh token)

`DeletionWhileServingTests`. The first two cases use a host from
`_fixture.WebApplicationFactory.WithWebHostBuilder` whose `ConfigureTestServices` registers `IdentityService`
and maps `IIdentityService` to `DeletingIdentityService`; the two theories use a host whose
`ConfigureTestServices` registers `UserManager<EnvanexUser>` as `DeletingUserManager` and the case's
`UserDeletionPlan` as a singleton, each case on a user of its own:

- `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`
- `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldShowTheLoginErrorAndSetNoCookie`
- `LoginApi_WhenTheUserIsDeletedInsideTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`
  (Theory: `BeforeAccessFailed`, after a wrong password; `BeforeResetAccessFailedCount`, after one wrong
  password and then the right one. Asserts 401 with the invalid-credentials detail, no 500, and that the
  user is gone; writes `StoreOutcome` to the test output)
- `LoginForm_WhenTheUserIsDeletedInsideTheCredentialCheck_ShouldShowTheLoginErrorAndSetNoCookie` (the same
  Theory at the form door: 200 with `#login-error`, no auth cookie, no 500)

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.DemoAccountSeederTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.IdentityServiceTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.RefreshTokenServiceTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.IdentitySeedingScopeTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Sessions
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Configuration.DemoAppSettingsTests
dotnet format --verify-no-changes
dotnet test
```

---

## Phase 5: Records

Documentation only, its own commit (H7).

### Files

`docs/roadmap.md` — modified, exactly these changes and no others:

1. The PR table's row 7 (:62) is replaced by these three rows, as 5a, 5b, 6a and 6b were (:54-57):

   ```
   | 7a | `feat(auth)` — cookie and circuit session revalidation, the demo account's lifecycle | |
   | 7b | `feat(web)` — design tokens and Radzen theme, login card, app shell, product grid | |
   | 7c | `feat(deploy)` — forwarded headers, limiter, key ring, **first deploy** | |
   ```

2. The PR 7 paragraph: from :68 to "must also close before the first deploy." (:73) stays verbatim. The rest,
   from "PR 7 also starts with a design phase" to "ships continuously." (:73-78), becomes:

   ```
   PR 7 ships as three pull requests, 7a, 7b and 7c, in that order. 7a comes first and has no design
   phase: cookie and circuit sessions must be revalidated before any data sits behind the cookie
   (ADR 0008) and before any circuit runs on `main`, and none of that work depends on the visual
   design, which was decided on 2026-11-07. 7b starts with the design phase, because the UI must meet
   a senior-frontend bar rather than the Blazor template's: design tokens and a Radzen theme built
   from them, a login card with every state, an app shell without the template's leftovers, a
   responsive layout down to mobile widths, keyboard and screen-reader access to WCAG 2.2 AA, and
   Playwright checks for the sign-in flow. 7c carries the first deploy. Known gaps that name PR 7
   without a slice close in 7b or 7c; 7a closes only the rows that name it. Everything after it ships
   continuously.
   ```

3. Row :173: text verbatim; its "Closes in" cell becomes `PR 7c — **blocker on the deploy**`.
4. Row :174 becomes:

   ```
   | **BLOCKER — the demo account's lifecycle is not yet fully driven by configuration.** Closed in PR 7a: the demo account is the account carrying the `envanex:demo_account` claim, and an unmarked account at `Demo:Email` is never adopted or deleted; `Demo:Enabled=false` deletes every marked account in one transaction, so both sign-in doors and its refresh tokens refuse it at once, its cookies at their next due request and its circuits at their next check, within `Auth:Session:RevalidationInterval + Auth:Session:ValidationDeadline`; an issued access token stays valid until its expiry, `Jwt:AccessTokenMinutes` after issue. Open: `Enabled=true` must set the configured password on an existing account, pending the password decision (OQ-1 of the PR 7a plan); and the circuit half of the revocation is tested at provider level only, its live verification is 7b's `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline` for the demo disable. **Must be closed before the demo goes public.** | PR 7b — **blocker on the deploy**; 7a closed the parts listed |
   ```

5. Row :175 becomes:

   ```
   | **BLOCKER — session revalidation: the cookie half is closed, the circuit half is not yet verified live.** Closed in PR 7a and tested end to end on the cookie: `OnValidatePrincipal` checks, on the first request `Auth:Session:RevalidationInterval` after the session's last validation, that the user exists and that its security stamp and role set are unchanged, under `Auth:Session:ValidationDeadline`, failing closed; the cookie expires `Auth:Session:IdleTimeout` after its last renewal and ends `Auth:Session:AbsoluteLifetime` after sign-in; a lockout from failed sign-ins ends no live session, by decision of 2026-10-23 (ADR 0009). A deletion, stamp change, role change or demo disable reaches every cookie request within `RevalidationInterval + ValidationDeadline` (`CookieSessionRevalidationTests`). Implemented in PR 7a and tested at provider level only: the circuit's provider is the one write point for its authentication state and signs the circuit out within the same bound, on a clock anchored to the session's last validation (`CircuitSessionRevalidationTests`, `CircuitStateWriteTests`). Open, PR 7b: the live verification, `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline`, `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`, `LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound`, `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` and `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall`. **Must be closed before the first public deploy.** | PR 7b — **blocker on the deploy**; 7a closed the cookie half |
   ```

6. Row :204 becomes:

   ```
   | The shared demo account could be locked out by anyone: five wrong passwords locked it for 15 minutes, across any number of client addresses. Its password is public, so lockout protects nothing on it (pending the password decision, OQ-1 of the PR 7a plan). Closed in PR 7a: lockout is off for the marked demo account, and a wrong password on a lockout-disabled account no longer logs EventId 1002 | PR 7a — closed |
   ```

7. Row :205: text verbatim; its "Closes in" cell becomes `PR 7c, with the first deploy`.
8. Row :209: text verbatim; its "Closes in" cell becomes `PR 7c — before the first deploy`.
9. Row :210: "its design phase is described under PR 7 above" becomes "its design phase opens PR 7b, as
   described under PR 7 above"; its "Closes in" cell becomes `PR 7b — design phase first`.
10. Two rows inserted directly above the **Residual risks of the agent guards** row (:214):

   ```
   | `/pr` does not gate query-only db-reviews. Its precondition 7 requires `db-review` files only when a plan answers **Touches schema?** with yes or a changed path lies under `db/`, `src/Envanex.Infrastructure/Migrations/` or `src/Envanex.Infrastructure/Persistence/`. A phase that adds or changes a production query elsewhere, as PR 7a's phases 1 to 4 do under `Identity/` and `Web/Authentication/`, is reviewed because its plan requires it, and the human checks those verdicts by hand before `/pr` (the PR 7a plan, section DB review) | its own chore — make precondition 7 read a plan's DB review section |
   | A refresh-token rotation that races the deletion of its user, as a demo-disable boot overlapping a still-serving process can produce, may fail its save on the child row's foreign key rather than on the parent's concurrency check that `RotateAsync` handles, and answer 500 for that one request. Which of the two EF Core reports is not established. The family is deleted with the user either way, so no access is extended. The two sign-in doors and token issue are handled in PR 7a | PR 7c, with the restart model and the retry strategy |
   ```

`docs/adr/0009-session-revalidation-and-the-demo-account-lifecycle.md` — created with the single line
`# 0009 — Session revalidation for the cookie and the circuit, and the demo account's lifecycle`. The human
writes the body.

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

Text checks on `docs/roadmap.md`, with the Grep tool:
- `Must be closed before the first public deploy\.` — 2 matches (:173, :175), as before.
- `Must be closed before the demo goes public\.` — 1 match (:174), as before.
- `must also close before the first deploy` — 1 match (the PR 7 paragraph), as before.
- `blocker on the deploy` — 3 matches, as before.
- `^\| 7 \|` — 0 matches; `^\| 7a \|`, `^\| 7b \|`, `^\| 7c \|` — 1 match each.
- `PR 7 \(a\)` — 0 matches.
- `\r` — 0 matches in both files; neither starts with a byte-order mark.

The human, after the commit, runs `git diff --stat HEAD~1 HEAD` and sees only the two files, and reads
`git diff HEAD~1 HEAD -- docs/roadmap.md` in full: every changed line is one that Phase 5 lists.

---

## Mutation proofs

Each step runs against the phase's committed code, through `/mutate` (the human, or a coder turn the
human starts for it). Logs go to `TestResults/feat-pr7-session-security/mutations/<ID>.txt`. Rules as
`.claude/skills/mutate/SKILL.md`. "Observed" stays `pending` until a log exists.

| ID | Step | File | Mutation | Expected red | Observed |
|---|---|---|---|---|---|
| M1 | S1 | `SessionVerdictService.cs` | Drop the role-set comparison | `CheckAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged`, `CheckAsync_AfterARoleIsAdded_ShouldBeRolesChanged` | pending |
| M2 | S1 | `SessionVerdictService.cs` | Create the deadline source after invoking the reader, with a relative `ValidationDeadline` from that instant | `CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded` | pending |
| M3 | S1 | `SessionVerdictService.cs` | Hand the reader the caller's token, not the linked one | `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` | pending |
| M4 | S1 | `SessionVerdictService.cs` | Classify an exception after the deadline fired as `StoreFailed` (swap C7's clauses 2 and 3) | `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded` | pending |
| M5 | S1 | `SessionVerdictService.cs` | Take `ValidatedAt` from a clock read after the read returns | `CheckAsync_ShouldReportTheCheckStartFlooredToTheSecondAsValidatedAt` | pending |
| M6 | S1 | `SessionVerdictService.cs` | Ignore `latestVerdictAt` (always `t_c + ValidationDeadline`) | `CheckAsync_WithAnAnchoredDeadline_ShouldStopWaitingThereRatherThanAfterValidationDeadline` | pending |
| M7 | S2 | `SessionCookieValidator.cs` | Remove the not-due early return | `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie` | pending |
| M8 | S2 | `SessionCookieValidator.cs` | Accept every verdict | `Cookie_AfterARevocation_ShouldRedirectToLoginAndClearTheCookieAtTheNextDueRequest` | pending |
| M9 | S2 | `SessionCookieValidator.cs` | Remove the per-request local check | `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` | pending |
| M10 | S2 | `SessionCookieValidator.cs` | Remove the clock re-check after the verdict | `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` | pending |
| M11 | S2 | `JwtAuthenticationExtensions.cs` | Set `cookie.TimeProvider = TimeProvider.System` in the `AddCookie` callback | `CookieOptions_ShouldUseTheHostsTimeProvider` | pending |
| M12 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Remove the generation compare before applying a verdict | `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` | pending |
| M13 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Anchor a new generation's first check at the time of the set | `Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime`, `Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime`, `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`, `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline` | pending |
| M14 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Pass `latestVerdictAt: null` (deadline from each check's start) | `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline`, `Provider_ForAnOverduePrincipal_ShouldCheckAtOnceWithTheRemainingDeadline` | pending |
| M15 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | `SetAuthenticationState` writes state and generation without taking the lock | `Provider_WhenAStateIsSetWhileAVerdictIsBeingApplied_ShouldWaitForTheLockAndKeepTheNewerState` | pending |
| M16 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Each writer raises its own notification right after its lock, without the delivery loop | `Provider_WhenAStateIsSetWhileANotificationIsBeingDelivered_ShouldDeliverTheNewerStateAfterIt`, `Provider_WhenTwoStatesAreSetDuringOneDelivery_ShouldDeliverOnlyTheNewest` | pending |
| M17 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Remove B4's in-lock time check | `Provider_WhenAValidVerdictIsAppliedAtTheCap_ShouldSignTheCircuitOutInstead` | pending |
| M24 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | The deliverer raises once and releases the delivery role without checking for a newer generation | `Provider_WhenAStateIsSetAtTheEndOfADelivery_ShouldStillDeliverIt` | pending |
| M25 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | On a subscriber's exception, release the role and rethrow at once | `Provider_WhenASubscriberThrowsDuringADelivery_ShouldStillDeliverTheNewerStateAndRethrowAfterwards` | pending |
| M26 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Publish a pending state task as given and start a run that awaits it | `Provider_WhenTheStateTaskIsPendingAtTheSet_ShouldPublishAnonymousAtOnceWithoutAReadOrARun` | pending |
| M27 | S3 | `Program.cs` | Register the provider as `IHostEnvironmentAuthenticationStateProvider` after :55 | `StaticRender_ShouldWriteTheAuthenticationStateOnce`, `TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider` | pending |
| M18 | S4 | `DemoAccountSeeder.cs` | Disabled path deletes the account at `Demo:Email`, ignoring the marker | `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail` | pending |
| M19 | S4 | `DemoAccountSeeder.cs` | Mark an unmarked account at `Demo:Email` instead of refusing it | `SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailWithNotMarkedAndChangeNothing` | pending |
| M20 | S4 | `DemoAccountSeeder.cs` | Remove `SetLockoutEnabledAsync(false)` | `SeedAsync_WhenDemoIsEnabled_ShouldCreateTheAccountMarkedLockoutDisabledAndInViewer`, `DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn` | pending |
| M21 | S4 | `DemoAccountSeeder.cs` | Remove the transaction (no `BeginTransactionAsync`, no commit) | `SeedAsync_WhenAnEnabledBootFailsAtAStep_ShouldRollBackEveryWriteAndARetryShouldConverge`, `SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge` | pending |
| M22 | S4 | `IdentityService.cs` | Restore `user.LockoutEnd > now` at :82 | `ValidateCredentialsAsync_FiveWrongPasswordsOnALockoutDisabledUser_ShouldNotLogLockedOut` | pending |
| M23 | S4 | `RefreshTokenService.cs` | Remove the 547 classification in `IssueAsync` | `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`, `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail` | pending |

## Rollback notes

- No schema and no migration: each phase reverts with its own commit, in reverse order.
- Cookies issued before Phase 1 carry no session claims. From Phase 2 on, they are rejected once and
  the user signs in again. Nothing is deployed, so only developer browsers see it. After a rollback,
  old code ignores the extra claims.
- Phase 4's transaction leaves no partial demo state, so reverting it leaves no half-written account behind.
- Phase 4 deletes marked accounts on disabled boots. A rollback restores today's seeder: an enabled boot
  then finds no account and creates one, unmarked; or it finds the marked one and returns, and the marker
  row is harmless. Rolling forward again: an enabled boot finds the unmarked account created under the
  rollback and refuses it with `DemoAccount.NotMarked`, so the host does not start until the manual
  procedure in Phase 4, Unmarked accounts, has run with the human's approval. A disabled boot leaves that
  account live.
- A developer database holding an unmarked demo account from an older build fails an enabled boot with
  `DemoAccount.NotMarked` after Phase 4. `Demo:Enabled=false` is not a fix: it leaves the account live,
  able to sign in through both doors. The fix is the manual procedure (H4); this plan authorises no deletion.
- 7c precondition: no deployed database holds an unmarked demo account before 7c's first enabled boot.
- `Auth:Session` in appsettings.json is ignored by code that predates Phase 1.

## Open questions

Each states what this plan assumes or what the human chose, and why.

- **OQ-1** Demo password handling, P1-P4 above, including whether it is published anywhere (human; affects
  ADR 0008's premise and roadmap :204). Open. Assumed: none. Dependent work is marked and left out.
- **OQ-2** Cookie validator (R2 q1). Assumed: a custom `OnValidatePrincipal` over a shared verdict.
  Why: `SecurityStampValidator`'s rejection path signs out of two schemes this host does not register
  and throws (AR-C1), and one verdict keeps cookie and circuit decisions structurally equal.
- **OQ-3** Values (R2 q3, q4). Open: interval 30 min, deadline 15 s, idle 8 h, absolute 12 h, one interval
  for both paths, are unapproved defaults. Why these: 30 min keeps today's circuit cost; 15 s matches
  SqlClient's default connect timeout; idle and absolute fit a working day. Candidate (b), the pausing free
  database, as an input to the hosting decision and not a reason to loosen anything: its first connection
  after a pause fails with 40613 and its resume takes about a minute (T1:197-198), longer than the 15 s
  deadline, so with fail-closed an idle circuit is signed out at its next check once the database has paused,
  and a cookie whose check falls during a resume is rejected; the user then signs in against the same
  resuming database (corrections :217-228, R2:254, :342).
- **OQ-4** Failure policy (R2 q2, q6; AR-K2). The human's chosen direction of 2026-11-08 (H9), subject to
  the re-review: G = 0, fail closed on every non-cancellation failure on both paths, no tolerance in this PR;
  any later tolerance is a separate human decision. Candidate (b)'s consequence is the one OQ-3 states.
- **OQ-5** Role change (R2 q5). The human's chosen direction of 2026-11-08 (H9), subject to the re-review: a
  role change, added or removed, needs a new sign-in; the cookie is rejected and the circuit signed out, rather
  than the principal rebuilt in place (`SecurityStampValidator` would refresh it, R2:202, :310).
- **OQ-6** Demo disable method and identity (R2 q12, q13). Assumed: deletion plus a marker claim, every
  lifecycle write of one boot in one transaction (H3). Why: no schema; deletion must be tested anyway
  (framework); the marker stops a wrong `Demo:Email` from adopting or deleting another account and finds
  accounts left by an email change. Deletion against a still-serving process: section Deletion while serving,
  where every path but the refresh rotation is closed or tested in this slice (H10).
- **OQ-7** Unmarked account at `Demo:Email`. Assumed: an enabled boot refuses it (`DemoAccount.NotMarked`), a
  disabled boot leaves it, and no code path adopts or deletes it; the local migration is a manual procedure
  run only with the human's separate approval (H4). Why: adoption is the takeover R2 D2 describes.
- **OQ-8** The absolute lifetime also ends circuits. The human's chosen direction of 2026-11-08 (H9), subject
  to the re-review: circuits follow the absolute lifetime. Assumption stated with it: the cookie's idle
  timeout does not bound an open circuit; its revalidation and the absolute lifetime do (Session policy).
- **OQ-9** The seeder-against-seeder race (R2 q16, first half; roadmap :206). Assumed: accepted as today: the
  loser's transaction rolls back and its boot fails, and the next boot converges; decided in 7c with the
  restart model (T1 H9). A single seeder's partial writes are no longer part of this question: Phase 4's
  transaction closes them.
- **OQ-10** Roadmap rows are rewritten in place rather than removed, so 7c's gate check still reads them.
  Assumed: :204, closed by 7a, is rewritten in place; :174 and :175, partly closed, keep their gate sentence
  and name 7b for their open part; :173, :205, :209 and :210 name the slice that closes them.
- **OQ-11** AR-C6 (the hub sets the state on start, reconnect and resume) and H2's write path are advisor
  reading: both framework writers reach the provider by a cast of the resolved `AuthenticationStateProvider`,
  with a completed task, and static rendering also writes to every registered
  `IHostEnvironmentAuthenticationStateProvider`, which is why Phase 3 registers none. Assumed: static
  rendering's half is settled in 7a by `StaticRender_ShouldWriteTheAuthenticationStateOnce` and the Blazor
  tests; the hub's half only by 7b's live tests, named in the Slicing rationale.
- **OQ-12** Recording the 7a/7b/7c split and the order change in `docs/roadmap.md`. The human's chosen
  direction of 2026-11-08 (H7), subject to the re-review: Phase 5 records them in this PR.
- **OQ-13** A circuit state task that has not completed when it is set. Assumed, as the advisor prefers and the
  human has not decided: it is unreadable, and the provider publishes anonymous at once with no run and no
  wait; a faulted or cancelled one likewise, with Error 3201 (B2). Why: a pending task carries no principal to
  judge, so waiting would let a task grant access at a time the provider does not control; refusing it keeps
  the latest verdict moment and the cap independent of completion, and both known writers pass completed
  tasks (advisor reading, UNVERIFIED). The alternative, a wait bound to the run's token that ends no later
  than `ValidationDeadline` with anonymous, is not planned.
