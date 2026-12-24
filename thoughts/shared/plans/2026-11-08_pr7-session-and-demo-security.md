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
   on the restricted deploy; verifying them is 7c's named steps before the public opening. 7c's deploy
   steps, where #16's evidence runs (item 2), also carry a runtime requirement (H47; the servicing review's F4
   and the human's planner notes; section Revision after Phase 3). On every relevant .NET 10 deploy target,
   Microsoft.NETCore.App 10.0.16 or later, and where the target runs ASP.NET Core (Envanex.Web), also
   Microsoft.AspNetCore.App 10.0.16 or later, each observed on the target or fixed by the publish. In a
   container, the runtime actually used is verified, as the publish is framework-dependent or self-contained.
   Standalone System.Formats.Cbor and System.Text.Json packages are checked where present, because V5's
   filtered list in the servicing does not show their source. The advisories: GHSA-rqwp-67g9-2w53 and
   GHSA-47j5-f64q-w7xc for Microsoft.AspNetCore.App, as the servicing review cites them; GHSA-jhxf-6qff-p2jg for
   Microsoft.NETCore.App and the standalone System.Formats.Cbor and System.Text.Json packages.
   GHSA-jhxf-6qff-p2jg's source, as it stands: on 2026-12-14 the human's reviewer opened
   https://github.com/dotnet/runtime/security/advisories/GHSA-jhxf-6qff-p2jg and read for the human, in its
   tables ".NET 10.0 - affected runtime packages" and "10.0 - standalone packages", that the
   Microsoft.NETCore.App.Runtime packages listed there, Microsoft.Bcl.Cryptography, System.Formats.Cbor and
   System.Text.Json are affected at 10.0.0 to 10.0.15 and fixed in 10.0.16. That is a reading of the primary
   source for the human, not a record in the repository, and the servicing review did not open the advisory.
   Which runtime and which packages a target uses stays to be verified in 7c. #16's steps stay as they are,
   roadmap :209 stays verbatim, and this widens no DBR-1 scope.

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

7c inherits four inputs from 7a, named here so 7c's plan carries them. The first (H14): its verification of a
successful demo disable on the real host covers a disable boot that failed on a serving write and left the
demo account usable (section Deletion while serving, the seeding-boot row). The second (H33): its limiter's
design takes as an input the cost of up to one session read per due cookie-authentication pass on non-`/api`
paths (the phase 2 db-review's DBR-4; section Where the moved items go, the limiter row). The third (H51): its
retry strategy covers a sign-in, a rotation or a logout that deadlocks with a disabling boot, and that boot
itself; it reads the target database's `is_optimized_locking_on` beside DBR-2's
`is_read_committed_snapshot_on`, because both change what waits. The fourth (H51): if the hub accepts repeated
state sets on one connection, which 7b's live test settles, its limits take the reads that those sets start as
an input (the phase 3 db-review's DBR-7).

Order change: roadmap :73-78 and R3's draft order put design and shell first. 7a goes first because of
(1); the visual design is decided (2026-11-07), only its implementation waits, and 7a needs none of it.
Phase 5 records the split and this order in the roadmap (H7).

## Where the moved items go

Relative to the candidate's topic-based split. Everything else stays in its topic's slice.

| Item | Source | Candidate | Goes to | Why |
|---|---|---|---|---|
| Forwarded-headers trust, tripwire deletion | R2 L1 | 7a | 7c | The trust model rests on real-host evidence (T1:577-584); real-path verification is a restricted-deploy step (condition) |
| Global limiter partitions and exemptions | R2 L2 | 7a | 7c | Designed with L1 (R2:45). Its numbers need three inputs (R2:801-803): Radzen's asset count, from 7b; the transport per OS, from topic 1 and 7c's host; and the traffic profile, which the human supplies (C3.6, corrections :368-369). Apart from R2's three, one more input (H33): on non-`/api` paths a client that keeps sending the same locally valid cookie after its revalidation interval is due can cause one session read per authentication pass. Re-execution can add another pass to the same request. Later passes remain due until the earlier of ticket expiry and the absolute session cap. A check that reaches its deadline or cap before starting the read makes none. At HEAD the host-wide limiter bounds the incoming request rate. If 7c exempts or loosens these paths, the session check itself supplies no rate bound (phase 2 db-review :88-103, :346-357 and DBR-4 :437-468). Its limits and exemptions are 7c's to decide. |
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
2026-11-08 (H1 to H10), of 2026-11-10 (H11 to H16, stated in the next section), of 2026-11-13 (H17, stated in
the section Review response, re-review r8) or "planner".

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| 1 | Q1: the circuit's latest verdict moment never moves later across state sets; restate B2, B9; repeated-set tests | H1; the pending-task rule H11 | met | Session bound (latest verdict moment; the pending-task bullet, H11); Phase 3, B2, B3, B8, B9 | Phase 3: `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline`, `Provider_WhenTheStateIsSetRepeatedlyDuringASlowCooperativeCheck_ShouldStillSignOutByTheFirstChecksDeadline`, and B2's pending-task cases (`Provider_WhenAPendingStateTaskCompletesAfterItsLatestVerdictMoment_ShouldStayAnonymous` and the four beside it); M13, M14, M26 | As suggested. The mechanism is the anchor: a generation's latest verdict moment is its principal's `ValidatedAt + I + δ`, never the time of the set, so a set may start a read but cannot move the moment; B8 states the outstanding-read bound the test asserts. Under H11 a state task that has not completed at the set grants nothing |
| 2 | Q2: `ValidatedAt` is the check start, floored; pin sign-in, renewal, circuit; absolute-lifetime precision per path; hold mode; three tests | H1 | met; the cap part differently | Session bound; Phase 1, C2, C4, C8 and `CookieSignInService`; Phase 2, behaviour 3-4; Phase 3, B3-B4; fixture `SnapshotAndHold`; since r4 (N1), Phase 1's session-host request rule and the due request's own read in the Phase 2 cap tests | Phase 1 `CheckAsync_ShouldReportTheCheckStartFlooredToTheSecondAsValidatedAt`; Phase 2 `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater`, `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject`, `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession`; Phase 3 `Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval`, `Provider_WhenACheckSpansTheAbsoluteLifetime_ShouldSignTheCircuitOutAtTheCap`, `Provider_WhenAValidVerdictIsAppliedAtTheCap_ShouldSignTheCircuitOutInstead`; M5, M10, M17 | The review offered "re-check `HasOutlived` when a verdict is applied, or state the δ slack". H1 excludes the slack and holds that an application-time re-check alone is not enough: the circuit signs out at the cap without waiting, an in-flight check stops waiting at the earlier of its deadline and the cap, and a Valid at or after the cap is refused on both paths |
| 3 | Q3: atomic creation, or a non-adopting recovery; fail each step both ways; next boot converges; OQ-9 narrowed | H3; the serving-write direction H14 | met | Phase 4, Lifecycle transaction and Order; Phase 4 Files (`FailingDemoUserManager`, `DemoSeederFailure`); OQ-9; Deletion while serving, the seeding-boot row | Phase 4 theories `SeedAsync_WhenAnEnabledBootFailsAtAStep_ShouldRollBackEveryWriteAndARetryShouldConverge` (5 steps x 2 kinds), `SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge` (2 kinds), `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot` (renamed in r3, J4); `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext`; M21, bound to the first two theories | The review's option (one transaction on the scope's context), widened: the deletions of other marked accounts and the disabled boot's deletions are lifecycle writes too, so they are in the transaction and in the failure theory. A serving write that lands between the read and the step is a further direction, tested under H14; its failing step is the boot's first write on the account's row, so it does not exercise the rollback, and M21 is not bound to it |
| 4 | Q3: procedure for an unmarked account; `Demo:Enabled=false` leaves it live; rollback then roll forward | H4 | met differently | Phase 4, Unmarked accounts; Rollback notes | `SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailWithNotMarkedAndChangeNothing`, `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail`; M18, M19 | The review described how such an account is deleted. H4: no code path adopts or deletes it; the procedure verifies it by its Id and deletes it only with the human's separate approval at that time; this plan grants no permission to delete data. The 7c precondition is added |
| 5 | Q4: roadmap :175 separates 7a's tested part, 7b's pending tests and an open closes-in cell | H7 | met | Phase 5, row :175 | Phase 5 Validation (Grep checks) | — |
| 6 | Q5: reads per cookie: coordinate or restate; N parallel requests; re-execution settled | H8 | met differently | DB review, Phase 2 row; Phase 2, Read guarantee; since r5 (Y1), the four cases' paths and the re-execution cases' own hosts | `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce`, `Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore`, `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass`, `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass` | H8 rules out a shared cache and coordination, so the guarantee is restated per authentication pass, with both re-execution paths tested |
| 7 | Q5: the token lifetime as `Jwt:AccessTokenMinutes`; the plan:750 test | planner | met | Goal; Session bound, "Not covered"; ADR coverage; Phase 4 test; Phase 5 row :174 | `DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime` | Renamed and redesigned: it shows the token still reads after the disable and that `exp - iat` equals the host's `Jwt:AccessTokenMinutes`; the expiry itself is `AuthPipelineTests.ProtectedEndpoint_WithAnExpiredBearerToken_ShouldReturn401ProblemJson` (AuthPipelineTests.cs:92). Observing the expiry on a fake clock would need bearer validation on the host's `TimeProvider`, out of scope |
| 8 | Q6: the real base, the PR base, how the research commits reach `main` | H6 | met | Plan header; Pipeline and order, step 8 | The human runs `git merge-base main HEAD` (expected `1286ea1`) before the PR-end sequence | H6 chooses the review's second option: carried in this PR, said in the PR body and in the whole-branch review's range |
| 9 | Q7: Phase 5 keeps the roadmap consistent; non-goal and check rewritten | H7 | met | Phase 5 (Files, texts); Non-goals; Phase 5 Validation | Phase 5 Grep checks | Phase 5 records the split as rows 7a, 7b and 7c and the order change; the label "PR 7 (a)" is never written |
| 10 | Q8: lock kind, no await, field order, external writer, re-entrant test, race test | H2, H15 | met differently | Phase 3, B1, B2, B3, B4, B7, B8, B10, B11, B12; Phase 3 Files (Program.cs: no interface registration); Fixtures `SessionTimeProvider` (`BlockNextReadUnder`, `RecordReadsUnder`, `AdvanceOnNextReadUnder`, `Disarm`) and `ProviderLockProbe` (background `TestThread`s); the evidence standard in Phase 3's tests | Phase 3 `CircuitStateWriteTests` (eight cases, each with the evidence standard stated there; since r5 (Y1), the external-writer race's newer state is an unauthenticated state that starts no run, r6 O4); `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState`; `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing`; since r7 (S1), `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun`; `StaticRender_ShouldWriteTheAuthenticationStateOnce`, `TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider`; M12, M15, M16, M24, M25, M27, M29, M30, M31 | Under H2 the provider owns `SetAuthenticationState` and does not subscribe to its own event, so the re-entrant B1 call of the review no longer exists. The races are tested deterministically without a seam in `src/`: the test finds the provider's lock by reflection; the test clock blocks, advances or records only reads made while the reading thread holds that lock; writers run on dedicated background threads observed in a blocked wait state (a runtime claim listed UNVERIFIED with a stop-and-report); subscribers record what they observe and the test thread asserts it; every case releases what it blocks in `finally`. B10 separates what the write order and the notification order guarantee, with its limit. B11 lists all four kinds of critical section. B4's discards are reached by tests under H15 and observed through Information 3204 (superseded) and 3205 (disposed). The interface registration is removed, because static rendering would then write the state twice (advisor reading). The one test-facing member is `CurrentRun` (B12), justified there. Since r3, a run's source has one owner once it leaves the current-run field (B8, J1), `CurrentRun` is read by B11's rule (J3; since r6, R1, B11 also states which writes store into it, and where), and every test thread's `Completion` is asserted (J5) |
| 11 | Citations at plan:38, :34, :41; plan:42's premise; "decision 1" at plan:9 | planner; plan:42 under H3 | met | Slicing rationale (2); Where the moved items go, rows "Global limiter", "Retry strategy", "Rotating", "Demo seeder-against-seeder race" | — | — |
| 12 | F1: isolation on the shared session host | planner | met | Phase 1, Fixtures and the shared-host rules (including `ResetAsync`'s order and the clock realignment after fractional cases), and since r4 the session-host request rule (N1), widened in r5 (Y1), with the run-await rule beside it (r5, Y1); Phase 3, `ProviderLockProbe` and the evidence standard (releases in `finally`; `Dispose` takes the lock, B7); Phase 4, `DemoDisableRevocationTests` and `InterferencePlan.Armed` | Fixture contract (per-user records, `ResetAsync` disarms the clock before it releases reader holds, `Disarm` releases a blocked read, host booted in `GetSessionHostAsync`, `StartThread` makes background threads that capture their exception, and since r3 every case awaits each thread's `Completion`, J5); a positive control in every demo-disable case; one user per lockout case | — |
| 13 | F2: one absolute deadline, every timer registered before the read | H1 | met | Phase 1, C4-C5 | `CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded`; M2 | M2 rewritten for the new rule |
| 14 | F3: pin the four `Auth:Session` keys; tests take their times from `host.Options` | planner | met, wider | Phase 1 Files (`SessionSettingPins` and three factories); shared-host rules; since r2 (G7), the guard test's override and the new-circuit test's instants, both relative to the pinned values, which `SessionSettingPins` exposes as constants since r3 (J6) | `SessionAppSettingsTests.TestHost_SessionOptions_ShouldEqualTheShippedValues`; `Host_WithAnInvalidSessionSetting_ShouldNotStart`; `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt` | The review named `EnvanexWebApplicationFactory`; `RateLimitedWebApplicationFactory` and `LoginRateLimitedWebApplicationFactory` are separate `WebApplicationFactory<Program>` subclasses (RateLimitedWebApplicationFactory.cs:11-50, LoginRateLimitedWebApplicationFactory.cs:14-49) that an `Auth__Session__*` variable would reach as well |
| 15 | F4: the `TimeProvider` test on the session host; a mutation removing plan:473's line | planner | met differently | Phase 2 Files (contingency); Mutation proofs M11 | `CookieOptions_ShouldUseTheHostsTimeProvider` | Learn states the scheme options' `TimeProvider` "can be set directly or by registering a provider in the dependency injection container" (ISystemClock is obsolete, ASP.NET Core 8 breaking change). plan:473's line is therefore dropped, and a mutation that removes it would survive by design. M11 sets the option to `TimeProvider.System` instead, the regression that splits the clocks. If the test is red without the line, the coder adds it in the exact form given and reports |
| 16 | F5: pin the cap test's schedule | H1 | met | Phase 2, the cap test; since r3 (J7), the keep-alive rule; since r4, its requests' path (N1) and its whole-second and `I >= 3 s` premises (X1, X3) | `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore`; M9 | Since r3 the schedule is computed from the pinned options, with its condition and a stop-and-report (J7) |
| 17 | F6: a named test, or "unreached" with its reason, per branch; an EventId sink | planner, H15 | met | Phase 1 Fixtures (`CapturingLoggerProvider`); each phase's tests; Phase 1 C6, C11; Phase 3 B4 (3204, 3205), B6 (one source each way) and "Unreached or argued" (a superseded Valid at B4; a verdict both superseded and disposed; the after-lock orderings) | Named per branch in Phases 1-4; B4's discards: `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (superseded), `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` (disposed); B6: `Provider_WhenTheStateTaskIsFaultedOrCancelledAtTheSet_ShouldPublishAnonymousAndLogTheError`, `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun`; EventId 2004: `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`; since the Phase 2 code review (H24), behaviour 6's propagation at the cookie validator: `CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal` | A superseded run's Valid reaching B4 is listed as unreached, with its reason (H15) |
| 18 | F7: a reader cancellation caused by the deadline is `DeadlineExceeded` | H1 | met | Phase 1, C7 (classification order) | `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded`; M4 | — |
| 19 | F8: Phase 3's query frequency; db-reviewer on Phase 3 | H5 | met | DB review, Phase 3 row | `db-review-phase3` file | — |
| 20 | F9: the `auth.AspNetUserClaims` scan accepted, with its reason | H5 | met | DB review, Phase 4 row | `db-review-phase4` file | Accepted under the current demo scale, subject to the db-reviewer's evaluation |
| 21 | F10: the five unstated assumptions; candidate (b) in OQ-3 and OQ-4 | H9, H10, H12, H13, H14 | met; one part deferred | Session policy; Deletion while serving (every row, and its isolation paragraph, r2 G6); Phase 4, IdentityService and "The credential check's own writes"; OQ-3 (its candidate (b) consequence restated for H17's interval since r9, R1, qualified by the condition its source attaches since r10, R1, and by the state set that starts a new run on the same open circuit since r11, R1), OQ-4, OQ-5, OQ-8, OQ-11 | Role-addition cases (Phases 1-3); Phase 4 `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`, `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`, `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldIssueACookieThatItsFirstDueRequestRejects`, `LoginApi_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldAnswer401WithTheInvalidCredentialsDetail`, `LoginForm_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldShowTheLoginErrorAndSetNoCookie`, `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs` (re-specified in r2, G2), `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot` (setups fixed in r2, G3; renamed in r3, J4); M28 | The credential check's own writes are closed under H12, with a production change in `IdentityService`; the form door's race after the check is accepted with its real scope (H13); the seeding boot against a serving write is a test and a record (H14). Deferred to 7c: the refresh rotation that races a deletion. Reason: which failure EF Core reports is UNVERIFIED, and the window belongs to 7c's restart model and retry strategy. Closing verification: the interceptor test named in Deletion while serving. Phase 5 adds the known-gap rows |
| 22 | F11: plan:201's argument; the no-role wording; the deletion order | H3; planner for plan:201 | met | Phase 1 Files (`JwtAuthenticationExtensions`); Phase 4, Outcome table and Order | `SessionAppSettingsTests`; `SeedAsync_WhenAPreviousMarkedAccountHoldsNoRole_ShouldDeleteIt` | Deletions run first, then the configured account's steps in a fixed order, inside one transaction: the order changes no end state, and deleting first frees any unique name an old account still holds |
| 23 | F12: answer Touches schema? so `/pr` precondition 7 gates the db-reviews | H5 | met differently | Touches schema?; DB review; Phase 5 known-gap row | The human's PR-end DB check (section DB review) | H5 keeps "No" and adds the manual check and a recorded gap instead of answering yes |

## Review response, re-review r1

Answers `thoughts/shared/reviews/2026-11-10_feat-pr7-session-security-plan-review-r1.md` (NEEDS_REVISION on
`2b58995`), one row per finding, in the review's order.

The human's decisions of 2026-11-10, recorded here once and cited where they govern:

- **H11.** OQ-13 is decided: a circuit state task that has not completed when it is set is published as
  anonymous at once, with no run and no wait; a faulted or cancelled task likewise, with Error 3201. The
  reason is simplicity and failure behaviour. The bounded-wait alternative would also keep the latest verdict
  moment and the cap, provided it published nothing derived from the task before judging it; it is not chosen.
- **H12.** When `ResetAccessFailedCountAsync` does not succeed, `IdentityService` returns `InvalidCredentials`,
  and neither door goes on to issue a token or a cookie. The tests keep two causes apart: the user deleted, and
  the user still present while the reset loses to a concurrent write on the same row. A test that signs in
  successfully after the lost race shows only that sign-in works again when no new conflict occurs; the plan
  states no guarantee that the failure happens only once in real use.
- **H13.** At the form door, the race with a deletion after the credential check is accepted, and production
  behaviour does not change. The plan states its real scope: a cookie may be issued, its content depends on
  when the deletion lands, and the first due request rejects it. A cookie without roles is only what the
  test's interleaving shows, not a general property. Data access rests on its own policy and on CanRead at
  every read. The comment at CookieSignInService.cs:66-73 is corrected.
- **H14.** The seeding boot meeting a serving write is handled in 7a by a test and a record. On a conflict the
  boot fails as a whole and its transaction rolls back every write; the next boot completes only if no new
  conflict occurs. The size of the window is not used as a reason. That a failed disable boot can leave the
  demo account usable is a known gap, and 7c's verification of a successful disable covers it explicitly. No
  deploy gate is loosened.
- **H15.** The window after a check's result is final and before B4's lock is tested deterministically: an
  invalid result is shown, by observed facts, to reach B4's generation compare, and M12 stays, bound to that
  test. The plan explains why its synchronization suffices. If no seam-free mechanism can be shown reliable, a
  small, named, justified seam is used, as H2 allows; treating the branch as argued is the last resort. The
  Valid variant's name and claim match the behaviour it tests, and any branch left untested is stated
  explicitly.
- **H16.** The human decides OQ-3's values before Phase 1's coder turn. The values themselves are not approved.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| F1 | Deletion while serving: the form door and the reset path behave differently from the plan's reading; mark the readings UNVERIFIED, name the mechanism, decide each door, align the tests, widen the stop rule | H12, H13 | met | Deletion while serving (the form row, the credential-writes row, the stop rule; the isolation paragraph, r2 G6); Phase 1 Files (`CookieSignInService` comment); Phase 4 Files and "The credential check's own writes"; Phase 4 tests (`DeletionWhileServingTests`; `InterferencePlan.Armed`, r2 G2) | `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldIssueACookieThatItsFirstDueRequestRejects`; the two `...LosesAWriteToAConcurrentChange...` theories (deleted, and present but lost to a concurrent write); `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs` (re-specified in r2, G2: it reproduces the refusal on its own user and host, then disarms); M28 | The mechanism is named and UNVERIFIED: one scoped context per request, the user tracked since the credential check, `FindByIdAsync` answered from the tracker (advisor reading: `UserStore.FindByIdAsync` is a `FindAsync`, UserStore.cs:264-270 at v10.0.0, not at the 10.0.16 that Envanex.Web ships since `a464ee3`, and not re-read, H47), and a failed update left Modified for a later save to resend. H12 adds an early return in `IdentityService`; H13 keeps the form door's behaviour and states its scope |
| F2 | B4's superseded-verdict branch reached by no test; M12 survives | H15 | met | Phase 1, C11; Phase 3, B4 (3204, no token consulted on the way), "Unreached or argued"; Phase 3 tests | `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (re-specified: the newer set is held inside the lock before read A is released; 3003 then 3204 observed; since r2 (G8), no 3202 after it; since r3 (J2, O2), run A's task is awaited first and no 3202 for the user is asserted at all); the Valid variant renamed to `Provider_WhenASupersededRunsReadReturnsValidAfterTheSupersede_ShouldEndThroughItsTokenAndScheduleNoCheck`; M12 | Seam-free: the observable is a new Information log, 3204, written after the lock whenever B4 discards a superseded verdict. The synchronization suffices because of two stated rules checked at code review (C11, B4). A superseded Valid reaching B4 stays unreached: no seam-free observable shows that a Valid check has returned before the supersede cancels its token (C9 logs nothing for a Valid), and a log per successful check only for that is not justified |
| F3 | Fixtures can hang or crash the run | planner | met | Phase 1 fixture signatures (`Disarm`, `ResetAsync`); Phase 3 `ProviderLockProbe`, B7 (`Dispose` takes the lock to set its disposed flag; r2 changed what it does inside, not that it takes the lock), the evidence standard (`finally`) | Fixture contract; every `CircuitStateWriteTests` case | — |
| F4 | A subscriber's failed assertion can become a log line | planner | met | Phase 3, the evidence standard | Every `CircuitStateWriteTests` case asserts recorded observations and no unexpected Error 3201 | — |
| F5 | B6's republish clause is unreachable or contradictory | planner | met | Phase 3, B6 (scoped in r2, G4) | `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun` (exactly one anonymous raise, one Error 3201) | The clause is deleted: no case reaches it |
| F6 | B10's eventual-delivery claim needs its limit | planner | met | Phase 3, B10 | — | The limit is stated; the 7b input stays the reason no security decision depends on delivery |
| F7 | Case 6's evidence; the `WaitSleepJoin` claim; Learn citations | planner | met | Phase 3, "Framework claims, UNVERIFIED", "Unreached or argued", the evidence standard, case 6 | Case 6 awaits the subscriber's exit signal before `WaitUntilBlockedAsync`; since r3 (J5), its holder's and deliverer's `Completion`s are asserted; the class's first run settles the wait-state claim, with a stop-and-report | Re-entrancy is cited to Learn (the Lock class remarks; `Lock.Enter`). The runtime reading of the wait state is recorded as reading, not a record. Learn's caution against synchronizing on thread state is acknowledged: the tests use it as evidence, never production code |
| F8 | OQ-13's "Why" misstates the trade-off; an open decision sits before Phase 3 | H11 | met | Session bound, the pending-task bullet; Phase 3, B2; OQ-13 | Phase 3 pending-task cases; M26 | OQ-13 is decided by H11, so Phase 3 needs no decision gate; the "Why" is H11's reason |
| F9 | The seeding boot against a serving write is missing | H14 | met | Deletion while serving, the seeding-boot row; Phase 4 Files (`FailingDemoUserManager`'s `ServingWriteBefore`); Phase 4, Order and the theory's setups (r2, G3); Phase 5, the third known-gap row; Slicing rationale (7c's input) | `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot` (renamed in r3, J4) | A test and a record, no production change: the window's size is not used as a reason |
| F10 | EventId 2004 is not asserted | planner | met | Phase 4 tests | `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail` asserts Information 2004 through a `CapturingLoggerProvider` on its host | — |
| F11 | The cookie cap tests need a keep-alive schedule | planner | met | Phase 2, the cap tests; since r3 (J7), the keep-alive rule; since r4 (N1), its requests on `GET /favicon.png` | — | r3 (J7) replaced the fixed spacing with a schedule computed from the pinned options, with its condition |
| F12 | The test cannot learn the server's trace id | planner | met | Phase 3 Files and signatures (`StateWriteCounter` keyed by a test request header) | `StaticRender_ShouldWriteTheAuthenticationStateOnce` | — |
| F13 | How the scope test reaches the manager's store | planner | met | Phase 4 tests (the cast target corrected in r2, G5) | `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext` | — |
| F14 | The clock is left at a fractional second | planner | met | Phase 1 tests and the shared-host rules | — | — |
| F15 | After-lock orderings neither tested nor listed | planner | met | Phase 3, "Unreached or argued" | Code review | — |
| F16 | "Everything after it" reads as 7a | planner | met | Phase 5, the PR 7 paragraph | Phase 5 Grep checks | — |
| F17 | A coder turn never invokes `/mutate` | planner | met | Mutation proofs, preamble | — | — |
| F18 | The seeder race's failure detail stated as fact | planner | met | Phase 4, Seeder against seeder | — | Marked UNVERIFIED: the loser may fail on the index or on its validator's read |

## Review response, re-review r2

Answers `thoughts/shared/reviews/2026-11-10_feat-pr7-session-security-plan-review-r2.md` (NEEDS_REVISION on
`e476486`), one row per finding, in the review's order. No new human decision; where the advisor stated a
preference, the choice below is the planner's.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| G1 | `Dispose`'s generation advance is an unaccounted critical section; B10 and B11 miss it; 3204's text misfits a disposal; no test reaches B4's disposal branch | planner (H2, H15) | met | Phase 3, B4, B7, B10, B11, "Unreached or argued"; Phase 3 tests; Mutation proofs M29, M30; since r3 (J1), B7's and B8's ownership of the source `Dispose` takes | `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` (since r3, J2 and J5: run A's task and the holder's `Completion` are awaited before its absence assertions); M29, M30 | Chosen, as the advisor preferred: `Dispose` sets a disposed flag under the lock and leaves the generation alone, so the generation moves only on writes, B10's text and its no-lost-write argument stay true, and nothing is raised twice. B4 discards a verdict whose generation is not current or whose provider is disposed, comparing the generation first, so a verdict that is both is a superseded discard. A state set reads the disposed flag inside its lock, so no run starts after `Dispose`. B11 lists four critical sections: a write's, a delivery's, `Dispose`'s and a read's (`GetAuthenticationStateAsync`); `CurrentRun` takes no lock. A disposal discard writes its own EventId, 3205; 3204 stays for a superseded verdict. The disposal discard is tested with the review's holder-thread technique, without a seam. M29 removes the disposed check; M30, the optional mutation the advisor named, makes `Dispose` advance the generation, which B4's order turns into 3204 in place of 3205 |
| G2 | The follow-up sign-in test cannot be written: no disarm, and whose user and refusal | planner | met | Phase 4 Signatures (`InterferencePlan.Armed`); Phase 4 tests | `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs` (re-specified) | Chosen, as the advisor preferred: an `Armed` property with a setter, as `DemoSeederFailure` has. The test reproduces the refusal on its own user and host, then disarms and signs in on the same host, within H12's limit |
| G3 | The serving-write theory does not make M21 bite; two rows could block on the boot's own row | planner (H14) | met | Phase 4, Outcome table row 5 and Order; the serving-write theory's setups; Mutation proofs M21 | `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot` (renamed in r3, J4); M21 | Row 5's order is fixed (lockout off, then `Viewer`) and Order says it. Each row's setup makes the failing step the boot's first write on that account's row, because otherwise the serving write would wait on the boot's uncommitted row while the boot waits for it. Chosen, as the advisor preferred: the theory leaves M21's expected red; M21 stays bound to the two failure theories, which show the rollback on the same failure path (an `IdentityResult` failure, no commit). No prior write on another account's row is added: whether the serving write's validator read would then wait on the boot's uncommitted row is UNVERIFIED |
| G4 | B6's last sentence holds only for the case its test builds | planner | met | Phase 3, B6 | `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun` | Scoped to a delivery during which no other write lands. Under G1's choice `Dispose` raises nothing, so it cannot change the outcome. What holds otherwise is stated |
| G5 | The scope test's cast is a runtime claim; `dotnet build` cannot settle it | planner | met | Phase 4 tests | `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext` | The cast targets the ten-parameter `UserStore`, which Learn shows declaring the public `Context`, with the four- and nine-parameter types deriving from it (Learn settles the property). Which closed type `AddEntityFrameworkStores` registers stays advisor reading (IdentityEntityFrameworkBuilderExtensions.cs:49-66, IdentityDbContext.cs:49, :77, :111 at v10.0.0, not at the 10.0.16 that Envanex.Web ships since `a464ee3`, and not re-read, H47), UNVERIFIED, with a stop-and-report on `InvalidCastException` |
| G6 | The "serving request waiting" row assumes locking reads without saying so | planner | met | Deletion while serving, the isolation paragraph and the seeding-boot rows | — | By reading and UNVERIFIED, as the advisor preferred: the row's assumption (`READ_COMMITTED_SNAPSHOT` off, the SQL Server default) is stated, and what holds where it is on, as Azure SQL Database defaults (Learn): a serving read does not wait and sees the account, which the Session bound covers as a read before R's commit; a serving write still waits and then meets the credential-writes row's lost update; one that commits before the boot writes the row meets the seeding-boot serving-write row. No new 7c item: 7c's disable verification on the real host runs there |
| G7 | Literals tied to the unapproved defaults (H16) | H16; the decided values H17 (since r10, O3) | met | Phase 1 Files (`EnvanexSessionOptions`); Phase 1 tests (`Host_WithAnInvalidSessionSetting_ShouldNotStart`); Phase 3 tests (the new-circuit case); since r3 (J6), Phase 1 fixture signatures (`SessionSettingPins`' constants) | The two tests, re-specified relative to the pinned options | The code defaults follow H16's values together with appsettings.json; since r9 (O1), with the values decided (H17), `AppSettings_SessionSection_ShouldShipTheDecidedValues` asserts them as literals |
| G8 | B3 does not say what a run does after B4 discards its verdict | planner (H15) | met | Phase 3, B3; Phase 3 tests | `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` asserts no 3202 after 3204; since r3 (J2, O2), after awaiting run A's task, it asserts no 3202 for the user at all | — |

## Review response, re-review r3

Answers `thoughts/shared/reviews/2026-11-12_feat-pr7-session-security-plan-review-r3.md` (NEEDS_REVISION on
`07d661f`), one row per finding, in the review's order. No new human decision; where the advisor stated a
preference, the choice below is the planner's. Of the review's observations, O1 is taken in B7 and O2 in the
late-invalid case; O3 and O4 ask for no change and get none. No mutation row changes.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| J1 | A run's cancellation source has two owners: the run disposes it, and a write or `Dispose` that took it cancels it later | planner (H2) | met | Phase 3, B7, B8, B11, "Unreached or argued" (the code-review items; their wording since r4, X2) | Code review; the late-invalid case's setter `Completion` (J5) reports an `ObjectDisposedException` on a run where the interleaving does happen | Chosen, as the advisor preferred: the party that removes a run's source from the current-run field under the lock owns it, whether a superseding write, `Dispose` or the run's own sign-out write. An owner other than the run cancels the source after its lock and then attaches its disposal to the run's completion handle, a `TaskCompletionSource` created with the source under the lock and completed by the run as its last act, so the source is disposed only once the run has completed; the run as owner disposes it in its `finally`; a run that ends by a discard or through its token disposes nothing. `CurrentRun` cannot serve as the handle, because it is stored after the lock (J3). Learn settles the contract: `Cancel` and `CancellationToken.Register` throw `ObjectDisposedException` once the source is disposed, and `Dispose` is allowed only when all other operations have completed. One residual is stated in B8, UNVERIFIED: an abandoned read removes its registration from the run's token after the source's disposal. No seam-free test can force the interleaving, so the rule is a code-review item |
| J2 | The absence assertions after 3204 and 3205 race with run A's remaining code | planner (H15) | met | Phase 3 tests: the late-invalid and disposal-discard cases; the evidence standard | Both cases capture run A's task right after the overdue principal's set and await it after 3204 or 3205, before any absence or state assertion; the late-invalid case asserts no 3202 for the user at all (O2) | — |
| J3 | B11's rule for reading `CurrentRun` does not cover a read after another thread's write | planner | met | Phase 3 Signatures (`CurrentRun`'s comment); B11; B12; the change-10 and nested-set cases | The two cases, re-specified: change 10 awaits run A's task before it reads `CurrentRun`; the nested-set subscriber records `CurrentRun` right after its own set | B11 states the limit under concurrent writes: a writer that stores late can leave `CurrentRun` on a superseded run, so a test reads it only while no other write is in progress, and no planned read happens during one. Since r6 (R1), B11 names the writes that store and states the rule as what the reads rely on, that no other write's store can land between the store a read relies on and the read, which two planned reads meet while another write is in progress: the late-invalid setter's and the nested-set subscriber's |
| J4 | The serving-write theory's name claims a rollback that its rows do not exercise | planner (H14) | met | Phase 4 tests; the references in Review response rows 3 and 21, r1 F9, r2 G3 and Deletion while serving | `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot` | The rollback itself stays shown by the two M21-bound theories, on the same failure path |
| J5 | A writer or holder thread's unexpected exception is swallowed into its `Completion` | planner | met | Phase 3, the evidence standard; the late-invalid, disposal-discard, external-writer, notification-order, exit-race and exception-path cases | Every `TestThread`'s `Completion` is awaited within the real-time bound and must complete successfully unless the case expects an exception; the late-invalid setter, the disposal holder and the exit-race holder are named | — |
| J6 | The guard test reads a value that `SessionSettingPins` does not expose | planner (H16) | met | Phase 1 fixture signatures (`SessionSettingPins`); `Host_WithAnInvalidSessionSetting_ShouldNotStart` | The guard test overrides the deadline with `SessionSettingPins.RevalidationInterval` | The pins are constants equal to appsettings.json's values, so they follow H16 with it |
| J7 | The cookie keep-alive cannot be met for some values H16 may fix | H16 | met | Phase 2, Keep-alive and the three cap tests; OQ-3; since r4, the requests' path and each cap test's own read (N1), whole seconds (X1) and where `I >= 3 s` comes from (X3) | `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore`, `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject`, `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` | Each test's schedule is computed from `host.Options`, with its condition and a stop-and-report when the decided values do not meet it. `T > 2I`, `L >= 2I + δ` and `δ >= 2 s` together suffice, and the shipped values meet them. The at-cap test's last renewal is fixed at `cap - I + 1 s` rather than anywhere in `[cap - I, cap)`: were the cookie due at the cap, M9's red would no longer depend on the per-request local check |

## Review response, re-review r4

Answers `thoughts/shared/reviews/2026-11-12_feat-pr7-session-security-plan-review-r4.md` (NEEDS_REVISION on
`6cefd06`), with a row for its one required change. No new human decision; where the advisor stated a
preference, the choice below is the planner's. All three observations are taken: X1 in the keep-alive paragraph
and OQ-3 (both claims assume whole-second values), X2 in the code-review item (a disposal by any owner other
than the run waits for the handle), and X3 in the at-cap test's condition and OQ-3 (`I >= 3 s` follows from
`δ >= 2 s` with the guard's `ValidationDeadline < RevalidationInterval`). No mutation row changes.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| N1 | After Phase 3, a signed-in page on the session host starts a run that the test's next clock advance can fire before the request's scope is disposed; a stray read for the test's own user could then decide three named tests | planner (H1 for M10's test) | met | Phase 1, the session-host request rule (new paragraph after the shared-host rules; widened in r5, Y1); Phase 2, Keep-alive and the stamp, at-cap, span and at-cap `Valid` cases; Phase 3 Validation (the qualified note on the shell tests); Phase 4, `DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest` | `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater`, `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore`, `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject`, `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` (M10's test), `DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest` | Chosen, as the advisor preferred: the review's first option, which removes the dependency on the order of response completion and scope disposal instead of settling it. On the shared session host, every request whose principal a later clock advance in the same test makes due, or brings to its cap, goes to `GET /favicon.png`, which renders no component; there, acceptance is a renewing `Set-Cookie` on a due request, and no clearing `Set-Cookie` and no 3101 on a request that is not due. The sign-in needs no change, because its client follows no redirect. Why the rule is needed is advisor reading of the TestHost source at v10.0.0 (HttpContextBuilder.cs:129-141), UNVERIFIED. The span test checks the token of, and the at-cap `Valid` test arms its advance only after, the due request's own read, `WaitForCallAsync(n + 1)`, the call after the keep-alive's `n` reads; the `Valid` test's "no 3001" evidence rests on that read |

## Review response, re-review r5

Answers `thoughts/shared/reviews/2026-11-12_feat-pr7-session-security-plan-review-r5.md` (NEEDS_REVISION on
`0f73ae8`), with a row for its one required change. On 2026-11-12 the human widened Y1's scope: the solution
must keep earlier tests' reads from being counted and earlier tests' runs from taking the shared clock trigger,
or show concretely why they cannot, with no mechanism chosen in advance and the smallest sufficient solution
within the existing test infrastructure justified. The Y1 row answers that scope. This adds no H-decision; H1
to H16 are unchanged. The Y1 row covers both kinds of run
that an earlier test can leave on the shared session host: runs that a page starts, and runs that a test starts
directly by setting a state on a provider it resolves, which this revision also handles, through the run-await
rule. Z1 is taken in the session-host request rule, which now gives the footing for renewal on
`GET /favicon.png` beside the clearing test. Z2 is taken in part: a request on that path that is not due is
also asserted to answer 200, and the deciding 3101 of `DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest`
names `UserMissing`. "No auth `Set-Cookie` at all" is not asserted: by Learn's
`CookieSlidingExpirationContext.ShouldRenew` ("The initial value will be true if the elapsed time is greater
than the remaining time"), it would hold only under `T > 2I`, a condition that the stamp test and the
DemoDisable test do not otherwise carry. Z3 is taken in the rule's sign-in sentence. No mutation row changes.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| Y1 | The session-host request rule covers advances in the same test only; on the shared, forward-only clock a later test's advance can still fire a run that an earlier test's page started | planner (H2: no seam) | met | Phase 1, the session-host request rule (widened; its closing claim covers both kinds of run) and the run-await rule beside it, with its clause in the shared-host rules; Phase 2, the five cases now on `GET /favicon.png`, the two re-execution cases on hosts of their own, and the at-cap `Valid` case's evidence sentence; Phase 3, the external-writer race's newer state, and Validation (the note on the shell tests) | `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie`, `Cookie_OnceDue_ShouldReadOnceAndRenewWithTheCheckStartAsValidatedAt`, `Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid`, `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce` and `Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore` on `GET /favicon.png` on the shared host; `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass` and `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass` each on a session host of its own; every case that sets a state on a provider on the shared session host (`CircuitSessionRevalidationTests`, `CircuitStateWriteTests`, `DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck`) under the run-await rule | Both channels are closed for both kinds of run. Runs that a page starts, by two measures. First, the rule is widened: on the shared session host and any host derived from its factory, no request accepted with a signed-in principal renders a component, so no page starts a run there. Second, the two re-execution cases, which must render a page for an accepted principal, each run on a session host of their own, started with the existing `SessionTestHost.StartAsync` and disposed at the case's end; nothing advances that clock after the render, so their page runs never fire. Runs that a test starts directly, by the run-await rule: after disposing its provider scope, every case that sets a state on a provider awaits the task of each run it started, captured right after each set on the setting thread (B11's first way); by B8 that task completes only after the run's `finally`, so no such run outlives its case. The rule is needed because a late step is real by the plan's own text and not bounded in time: B3's clock read for the next wait after B4 applied a `Valid` just before the disposal. A second, for a run woken at its due time just before the disposal, the clock reads of C2 and C5 and the reader call they lead to, before C7's rule (1) ends it, is UNVERIFIED since r6 (O3), and the rule does not depend on it. Cases such as `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart` and `Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime` end right after a run's `Valid` is applied, inside the first step's window, so a case-by-case demonstration cannot close it. A set after whose store another write's store may still land cannot capture its run (B11's limit), so the one such set that would start a run, the external-writer race's newer state, now starts no run; since r6 (R1), B11's store rule, under which a discarded verdict stores nothing, is what keeps it the one. (a) Per-user records: no page-started run exists on the shared host, a re-execution case's page run never fires, and no run a test starts outlives its case, so none reads or logs in a later test. (b) The clock trigger: `AdvanceOnNextRead`, which the next `GetUtcNow` from any thread takes (Phase 1 fixture contract), is armed only by `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession`, on the shared host, where no run that an earlier test left behind is alive; the re-execution hosts' runs read other `SessionTimeProvider`s; and Phase 3's triggers apply only to reads made while the reading thread holds one provider's lock, so no other provider's run can take them. Why nothing smaller suffices: users of their own close (a) only, since any thread takes the trigger; a host of its own for the arming test closes (b) only; a trigger that only the due request's validator read can take closes (b) only, and needs `PreserveExecutionContext` on the host (advisor reading of HttpContextBuilder.cs:155-164 at v10.0.0, UNVERIFIED) or a request accessor in the fixture; the widened rule costs only a path choice, but cannot cover the two cases that must render a page, which therefore take the one remaining measure; and for runs that tests start, the await closes both channels with no new host, user or seam, through `CurrentRun`, the member H2 already allows. The claims at the request rule's end, in Phase 3's note and in the at-cap `Valid` case now cover exactly these two kinds of run. Since the Phase 2 code review (r14, O2; P4; H26): (b)'s "armed only by" no longer holds, because `Cookie_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldRejectTheSessionWithDeadlineExceeded` (H23) also arms `AdvanceOnNextRead`; it does so on the shared host under the same rules, so (b)'s conclusion, and the alternative of a host of its own for the arming test, apply to both arming cases. Both cases also check that the clock reached its target and call `Disarm()` in `finally`, which shows that some read took the advance, not which one |

## Review response, re-review r6

Answers `thoughts/shared/reviews/2026-11-13_feat-pr7-session-security-plan-review-r6.md` (NEEDS_REVISION on
`fded922`), with a row for its one required change. No new human decision. All four observations are taken: O1
in the r5 section's preamble, which now records that the human widened Y1's scope on 2026-11-12; O2 in the
at-cap `Valid` case, whose last sentence now says that another clock reader could not make the case pass
without the branch under test; O3 in the run-await rule, which marks its second late step UNVERIFIED, with
what settles it, and rests on the first, and in the Y1 row's account of the two steps; and O4 in row 10, which
now points at the external-writer race's change. No mutation row changes.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| R1 | The run-await rule requires the late-invalid case to capture its newer set's run, which B11's read rule did not allow; whether that capture is correct depends on which writes store into `CurrentRun`, which the plan did not state | planner (H2: no seam) | met | Phase 3: the `CurrentRun` comment (Signatures); B11 (the store's place in the after-lock order, the store rule, B11's limit, the read rule restated, the one set it excludes, and how each part is checked); B12; "Unreached or argued" (the code-review items; the store-rule item removed in r7, S1); the late-invalid case (run B and the setter's capture); change 10, the nested-set case, the disposal-discard case, `Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun` and `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart` (their `CurrentRun` observations); Phase 1, the run-await rule; rows 10 and J3, and the Y1 row's "one such set" | `Provider_WhenAnInvalidVerdictIsApplied_ShouldStartNoRunAndALaterStateSetShouldStartOne` (a set stores its run's task before it delivers; a run's sign-out write stores a completed task); `Provider_WhenASubscriberSetsAStateFromInsideANotification_ShouldNotDeadlockAndShouldDeliverItAfterwards` (that sign-out store comes before the run's delivery, and nothing stores after it); `Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun` (a set that starts no run stores a completed task); `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` (neither `Dispose` nor a verdict discarded for a disposed provider stores); `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart` (an applied `Valid` stores nothing); `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (the setter captures run B); since r7, `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun` (a verdict discarded as superseded stores nothing, S1) and `Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun` (a set taking one of B2's no-run branches stores a completed task, O2) | The store rule is the review's example. A state set stores the task of the run it started, or a completed task when it started none, and a run's own sign-out write stores a completed task, both after the new run starts and before the delivery; a discarded verdict, an applied `Valid` and `Dispose` store nothing. The store before delivery keeps the comment's invariant in the nested-set case: run A's sign-out write stores before the delivery during which the subscriber's set stores the new state's run, and nothing stores after it. A sign-out write stores a completed task, rather than nothing, so that `CurrentRun` is the current generation's run task, or a completed task when that generation has none, as the comment says; this also keeps the Y1 row's "one such set" true, since run A's sign-out store may still land after the external-writer race's newer set's, and that set is the only one the plan names that would start a run and after whose store another write's store may land. Of the review's two ways, the read rule is restated as what the reads rely on: no other write's store can land between the store a read relies on and the read. It is chosen because it holds for every read the plan names without moving any: test-thread reads with no other write possible; the late-invalid setter's, while run A may still be discarding, because run A's verdict, superseded by that set, stores nothing, and run B waits for a due time the case never reaches; the nested-set subscriber's, because run A's sign-out write stored before it delivered; and reads made after awaiting every writer whose store could land later. B11's second way for the late-invalid case would also have needed the nested-set read moved, and it rests on the same discard rule, because the last store wins. The capture is named in the late-invalid case, with that reason. Each part of the store rule is checked by a test that observes it without a seam. In r6 one part, that a verdict discarded as superseded stores nothing, was left to code review on a reason true only of the late-invalid case's construction; since r7 (S1) a holder variant of that case observes it, and one of B2's no-run branches is observed as well, which is enough because every branch shares the one after-lock store (O2; wording since r8, O3) |

## Review response, re-review r7

Answers `thoughts/shared/reviews/2026-11-13_feat-pr7-session-security-plan-review-r7.md` (NEEDS_REVISION on
`143f0d1`), with a row for its one required change. No new human decision. All three observations are taken:
O1 in change 10, which now asserts that the later set's run task has not completed, as the nested-set case
does; O2 in `Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun`, which now observes the store of a set
that takes one of B2's no-run branches, so the R1 row's claim that each part is checked holds; and O3 in the
run-await rule and the sign-out setup, whose pool-thread wording is replaced, with the thread that runs a run's
continuation marked UNVERIFIED and what settles it named. One mutation row is added, M31, bound to the new case.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| S1 | The one part of the store rule left to code review, that a verdict discarded as superseded stores nothing, can be observed without a seam with the holder technique the plan already uses, so the plan's reason for leaving it to code review does not hold | planner (H2: no seam) | met | Phase 3 tests: `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun`, beside the late-invalid case, and the evidence standard's list of cases; B11, "How the store rule is checked"; "Unreached or argued" (the item removed); Mutation proofs M31; row 10; the r6 R1 row's tests and reason | `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun`; M31 | The review's first option; the plan's own rules let its construction work. The holder enters the provider's lock before read A is released, as in the disposal-discard case, so run A, sent to B4's lock once 3003 is written, waits for it. The holder's set re-enters the lock (Learn, `Lock.Enter`), and all of that set's after-lock steps, the store of run B's task included, run on the holder thread before it releases the lock; so run A's discard comes after that store every time, and a discard that stored would leave a completed task for the final read. The holder's read meets B11's read rule at once, since run A cannot enter yet; the final read follows the awaits of B11's second way. No `...Under` trigger is armed, because run B's first clock read is made on the holder thread while it holds the lock and would take it; no subscriber is attached, because the newer set delivers under the holder's lock. The case reaches B4's compare, so M12 fails it too, and M31 binds it. The late-invalid case stays as it is, for its J1 role: a holder cannot produce the ownership interleaving, because run A is blocked while the holder cancels |

## Review response, re-review r8

Answers `thoughts/shared/reviews/2026-11-13_feat-pr7-session-security-plan-review-r8.md` (APPROVED on
`d46ef0e`), which asks for no change, so this section has no table row. This revision records the human's
decision on OQ-3 and takes the review's four observations.

The human's decision of 2026-11-13, recorded here once and cited where it governs:

- **H17.** OQ-3 is decided (2026-11-13) as the starting configuration of PR 7's demo, not as values for a
  pilot: RevalidationInterval 00:15:00, ValidationDeadline 00:00:15, IdleTimeout 08:00:00 and AbsoluteLifetime
  12:00:00, one interval for both paths. The shorter interval is chosen for a shorter revocation window. Its
  cost is a check every 15 minutes per open circuit instead of every 30, and more occasions on which a
  transient database error ends a fail-closed session; that cost is not measured yet and is to be measured on
  the real host. ValidationDeadline is the time within which a reliable verdict must have been applied,
  counted as Session bound fixes it on each path; when none has been applied within it, the session ends. It
  is to be tested against measurements on the real host and is not lengthened to make up for weak
  infrastructure. IdleTimeout and AbsoluteLifetime are a starting balance between few repeated sign-ins and a
  firm upper bound, not a universal standard; IdleTimeout does not measure user inactivity and does not bound
  an open circuit. With these values a circuit is signed out by 15 min 15 s after a revocation, no cookie
  request that starts 15 min or more after it is served with the revoked principal, and an issued access token
  stays valid until its own expiry, which this decision does not govern. Any later loosening of these values
  is a separate human decision based on measurement.

H16's text stays as recorded; H17 is the decision it called for. The plan follows H17 in Pipeline and order
(step 2); in Phase 1's files (`EnvanexSessionOptions`, appsettings.json), the options' initializers, the guard
test and `SessionSettingPins`; in Phase 2's keep-alive paragraph and the cap tests' examples, recomputed from
H17's values (the at-cap test: 47 requests, 46 gaps of 15 min and one of 15 min 1 s, the last at
`S + 705 min 1 s`; the span and at-cap `Valid` tests with `k = 5 s`: 46 requests, gaps of 15 min 19 s or
15 min 20 s, the last at `S + 704 min 55 s`); and in OQ-3. Every condition the plan sets on the values holds
for them: the guard's, the keep-alive's (`T > 2I` and `D >= I`), each cap test's (`L >= 2I + δ`, `δ >= 2 s`
and `I >= 3 s`) and OQ-3's. What the longer keep-alives add to the test run time is not measured. The earlier
review-response rows stay as they were written, since they record how earlier findings were met.

All four observations are taken: O1 in the sentence after the fixture signatures, which now says a release
never runs the code under test inside the release call, and in the run-await rule, which now says the read's
continuation need not run inside the test's own call, so the step can run after the disposal; O2 in
`Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun`, which now says the case
fails for any value a superseded discard stores other than run B's own task; O3 in B11's "How the store rule is
checked" and the r6 R1 row, which now say "one of B2's no-run branches", enough because every branch shares the
one after-lock store; and O4 in M12's row, which now lists the holder case. No mutation ID is added.

## Review response, re-review r9

Answers `thoughts/shared/reviews/2026-11-13_feat-pr7-session-security-plan-review-r9.md` (NEEDS_REVISION on
`e45202c`), with a row for each of its two required changes. No new human decision; H17's values and text stay
as recorded. Both observations are taken: O1 in `SessionAppSettingsTests`, whose new case
`AppSettings_SessionSection_ShouldShipTheDecidedValues` asserts the four shipped values as literals equal to
H17's, as JwtAppSettingsTests.cs:38-54 does for the JWT lifetimes, so that any change to the four values in
appsettings.json fails a test, while H17 records that "Any later loosening of these values is a separate human
decision based on measurement" (wording since r10, R2); and O2 in ADR 0009's coverage list, which now names
H17's values as the starting configuration of PR 7's demo, their reason and unmeasured cost, and the rule for
any later loosening (since r10, O6, the list points at H17 in full). Row 21
and row G7 point at the changed text and say so. No mutation row changes.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| R1 | OQ-3's consequence for circuits on candidate (b) still rests on a 30-minute interval | planner; H17's values and text unchanged | met | OQ-3, candidate (b); row 21 | None: the consequence is scenario arithmetic, UNVERIFIED on the target; observing `app_cpu_billed` and the pause events on the real host with one circuit open, the measurement H17 requires, settles it | The review's first form. OQ-3 now says that the sources' consequence for a lone circuit, that it can find the database paused at its next check, was derived for a 30-minute interval. For H17's 15-minute interval, by T1's scenario figures (T1:194-199, :210-225; corrections C2.4-C2.5), a signed-in circuit's checks meet the "never pauses" row's condition, so on candidate (b) the database does not pause while a signed-in circuit's checks keep succeeding, which lasts at most until that circuit's cap, and meanwhile consumes its allowance at that row's rate; a circuit that a failed check, such as one meeting a paused database (C2.4), or its cap signs out has no run left (B3, B2), and checks again only when a set publishes an authenticated principal as given (B2): before the cap, the hub's set on a reconnect whose request's cookie is accepted (B1; AR-C6, with the reconnect's two runtime premises UNVERIFIED and what settles each named in OQ-3), and at or after the cap, only such a set after a new sign-in; while no such set comes, it stays open and checks no more, so the database can then pause with it open (wording since r10, R1, and r11, R1); under AutoPause, exhaustion leaves it inaccessible until the next calendar month (T1:199), and with G = 0 every due cookie and every circuit check then fails closed. The cookie clause, "not a reason to loosen anything" and H17's values and text are unchanged. OQ-4 still says "Candidate (b)'s consequence is the one OQ-3 states", which remains true, so it needs no edit |
| R2 | C6 states as fact that the real store stops its command at `ApplyBefore` | planner | met | Phase 1, C6 | None: whether and when the command ends is UNVERIFIED (C6 names the operation since r10, O1); reading Microsoft.Data.SqlClient's cancellation path at the resolved version, or observing on the target a real-store read blocked past its deadline, settles it | Replaced with what Learn settles: the real store is asked to abandon its command at `ApplyBefore` (Microsoft.Data.SqlClient `SqlCommand.ExecuteReaderAsync(CancellationToken)`). Whether and when the command then ends is UNVERIFIED, with what settles it. Nothing in the design depends on it: the check stops waiting at `ApplyBefore` (C7), and a read the check no longer waits for owns its scope and sources (C6). B8's "a read that honours it ends there" stays, since it defines honouring and does not say the real store does. No statement is added that reads do not accumulate or that checks do not pile up. Since r10 (O1), C6 names the operation rather than the command, so a read still opening its connection is covered, and also cites EF Core's passing of the token, `SqlConnection.OpenAsync(CancellationToken)` and SqlClient's "Cancellation is best effort" (the last named in this note since r11, O4); since r11 (O1), that a read still opening its connection is covered rests on reading EF Core's sentence, which names no call, as covering the connection open, UNVERIFIED, with what settles it |

## Review response, re-review r10

Answers `thoughts/shared/reviews/2026-11-14_feat-pr7-session-security-plan-review-r10.md` (NEEDS_REVISION on
`7e67ba7`), with a row for each of its two required changes. No new human decision; H17's values and text stay
as recorded. Observations taken: O1 in C6, which now cites the step it relies on, EF Core passing the token
down to SqlClient, names the operation rather than the command so that a read still opening its connection is
covered (since r11, O1, this rests on reading EF Core's sentence as covering the connection open, UNVERIFIED),
and cites SqlClient's "Cancellation is best effort" beside its UNVERIFIED; O2 in OQ-3's cookie clause,
which now cites R2:263-264 for the sign-in beside R2:254, with nothing else in the clause changed; O3 in row
G7, whose Governs cell names H17 beside H16; O4 by R2's wording, which scopes the test to the four values in
appsettings.json; and O6 in ADR 0009's coverage list, which now points at H17 in full as recorded in the
section Review response, re-review r8. O5 is not taken here: whether F1's idle unload ends a lone circuit is
part of the measurement on the real host that H17 requires. Rows 21 and G7, the r9 section's preamble and its
two rows point at the changed text and say so. No mutation row changes.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| R1 | OQ-3's restated circuit consequence drops the condition that its own cited source attaches | planner; H17's values and text unchanged | met | OQ-3, candidate (b); the r9 R1 row's reason; row 21 | None: the consequence stays scenario arithmetic, UNVERIFIED on the target, and the measurement on the real host that H17 requires settles it | The consequence now carries corrections C2.4's condition and the plan's own run rules. The database does not pause while a signed-in circuit's checks keep succeeding (corrections :218-220: the pattern "holds only while every revalidation succeeds"; likewise :242-246; cited so since r11, O2), which lasts at most until that circuit's cap (B3). A circuit that a failed check signs out, as one is whose check meets a paused database, or that its cap signs out, has no run left, since a sign-out ends the run, a run checks nothing after its cap and a set that publishes anonymous starts none (B3, B2); it checks again only at a set that publishes an authenticated principal as given (B2), which on an open circuit is the hub's set on a reconnect (B1; AR-C6, advisor reading, OQ-11), whose principal has just passed the cookie path: before the cap, a reconnect whose request's cookie is accepted, not due or due with a read that finds the user unchanged (Phase 2, behaviours 2 to 4), brings such a principal, and at or after the cap, since the cookie then rejects every request (Session bound, Cap), only a new sign-in's cookie does; while no such set comes, the circuit stays open (R2:310) and checks no more, so the database can then pause with it open, and the reconnect's two runtime premises are UNVERIFIED, with what settles each in OQ-3 (wording since r11, R1). The former sentence on a circuit meeting a paused database is merged into that one, not repeated. The rest of OQ-3, its UNVERIFIED marking and its measurement, H17's values and text, and OQ-4 are unchanged by R1 (since r11, O3); H17's own "a check every 15 minutes per open circuit" stays as recorded |
| R2 | Two sentences attribute to H17 a rule that H17 does not state | planner; H17 as recorded | met | Phase 1, `AppSettings_SessionSection_ShouldShipTheDecidedValues`; the r9 section's preamble | The test's entry now states as a fact what the test does: any change to the four values in appsettings.json fails it | H17's rule is now stated only as H17 records it: "Any later loosening of these values is a separate human decision based on measurement." No sentence says or implies that H17 makes every change a human decision |

## Review response, re-review r11

Answers `thoughts/shared/reviews/2026-11-17_feat-pr7-session-security-plan-review-r11.md` (NEEDS_REVISION on
`2df8c04`), with a row for its one required change. No new human decision; H17's values and text stay as
recorded. All four observations are taken. O1 in C6, which now says that its coverage of a read still opening
its connection rests on reading EF Core's sentence, which names no call, as covering the connection open,
marks that reading UNVERIFIED with what settles it, EF Core's relational connection source at the version the
repository pins, and says that, for the reasons C6 gives for the operation's end, nothing in the design
depends on it; the r9 R2 row and the r10 section's preamble say so. O2 and O3 in the r10 R1 row, which now
cites "holds only while every revalidation succeeds" at corrections :218-220 only, with :242-246 as
"likewise", as OQ-3 does, and says "unchanged by R1", since r10's O2 changed the cookie clause's citation in
that revision. O4 in the r9 R2 row, whose r10 note now also names the "Cancellation is best effort" citation
and whose Tests or validation cell says that C6 names the operation since r10 (O1), and in row G7, whose
Governs cell carries an r10 marker for H17. O1's optional citation is not added: the 6.1
`ExecuteReaderAsync` page's "known issue with canceling queries via a cancellation token" is a note in the
remarks of the overload without a token, not of `ExecuteReaderAsync(CancellationToken)`, which C6 cites; it
names neither the issue nor the versions it affects, so it settles nothing; and C6 already marks whether and
when the operation ends UNVERIFIED, with what settles it, and states that nothing in the design depends on it.
No test, no 7b case and no mutation row is added or changed.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| R1 | OQ-3's circuit consequence says that a circuit a failed check or its cap signs out checks no more while it stays open, though B1 and B2 start a new run on that same open circuit when a reconnect sets an accepted principal | planner; H17's values and text unchanged | met | OQ-3, candidate (b); the r9 R1 and r10 R1 rows' reasons; row 21 | None in 7a, and no test or 7b case is added: the two runtime premises are UNVERIFIED, and 7b settles them, the hub's set on a reconnect by `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider`, and a signed-out circuit's dropped transport reconnecting to the same circuit without a full navigation by dropping and reconnecting such a transport in 7b's harness, as for `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`; the rest of the consequence stays scenario arithmetic, UNVERIFIED on the target, which the measurement on the real host that H17 requires settles | The review's example is not used as written: OQ-3 now states the consequence from every rule that ends a run and every rule that starts one, and its cap clause reads as a condition. A sign-out ends a circuit's run, and a run checks nothing after its cap (B3); a set that publishes anonymous starts no run (B2). A run starts only at a set that publishes an authenticated principal as given, B2's last branch, and on an open circuit that set is the hub's on a reconnect, a second set on the same provider (B1; AR-C6, advisor reading, OQ-11), whose principal has just passed the cookie path (B2). Before the cap, a reconnect whose request's cookie is accepted, either not due or due with a read that finds the user unchanged (Phase 2, behaviours 2 to 4), brings such a principal, so a circuit that a failed check signed out, such as one whose check met a paused database (corrections C2.4), then checks again; at or after the cap, the cookie rejects every request (Session bound, Cap), so only a new sign-in's cookie brings one, with a cap of its own. While no such set comes, the circuit stays open (R2:310) and checks no more, and the database can then pause with it open. The two runtime premises are marked UNVERIFIED in OQ-3, each with what settles it. The rest of OQ-3, its UNVERIFIED marking and its measurement, H17's values and text, and OQ-4 are unchanged; OQ-4's "Candidate (b)'s consequence is the one OQ-3 states" stays true, so it needs no edit. The same change is made in the r9 R1 and r10 R1 rows' reasons, and row 21's pointer says so |

## Revision after Phase 1

This revision answers no plan review. It records what Phase 1's reviews and records established after r12
approved the plan: code review r2's F7 and O2
(`thoughts/shared/reviews/2026-11-18_feat-pr7-session-security-code-review-phase1-r2.md`), the phase 1
db-review's DBR-1 and DBR-2
(`thoughts/shared/reviews/2026-11-18_feat-pr7-session-security-db-review-phase1.md`), and the mutation and
DBR-1 records under `TestResults/feat-pr7-session-security/`. No phase's Files list, signatures or validation
change, and no mutation step is added. Since r13, Phase 5's text for roadmap row :175 changes (F2), and Phases
2 and 3 each gain one test (H23).

The human's decisions, recorded here once and cited where they govern:

- **H18.** H9's role rule compares the role set a check reads with the principal's (the human's decision of
  2026-11-18). A difference in either direction ends the session, and the principal is never rebuilt. A role
  change undone before a check's read leaves no difference and is not seen; a change that must end every
  session whatever follows rotates the security stamp, which the check sees as `StampChanged`. On the cookie,
  the rule acts at the first request that starts at or after the principal's `V + I`: that request is checked
  before it is served, and a role change still in the store at its read ends the session at that request. A
  `Valid` is applied only if the time read immediately before applying it is before the check's `ApplyBefore`,
  `min(t_c + δ, cap)`; otherwise the cookie is rejected. In a circuit, the rule acts at the check due at the
  anchor's `a + I`, and B4 applies its verdict: while the verdict's generation is current and the provider not
  disposed, a `Valid` is applied only if the clock, read once inside the lock, is before
  `min(a + I + δ, cap)`; at or after that moment it becomes `DeadlineExceeded`, or `LifetimeExceeded` at or
  past the cap, and the circuit is signed out. A verdict for a superseded generation or a disposed provider is
  discarded, whatever it is.
- **H19.** M2 and M6 count as caught, although each one's named test is red with a `TimeoutException` from the
  test's own real-time bound, `WaitAsync(RealTimeBound)`, rather than from a Shouldly assertion; their
  Observed cells record that failure kind (the human's decision of 2026-11-18).
- **H20.** DBR-1 of the phase 1 db-review (:286-301) is closed for the call measured on `27c0088` in the SQL
  Server 2022 Testcontainers environment, with 10,000 users, 10,000 user-role rows, 2 roles and FULLSCAN
  statistics (the human's decision of 2026-11-23). The `INVALID` under the original criterion and the `VALID`
  under the criterion the human approved on 2026-11-23, after process-1, are recorded apart, each with its
  `facts.txt` path and SHA-256 (section DB review). Phase 2's db-review takes both files and `plan-1.sqlplan`
  as inputs. DBR-2 stays open and UNVERIFIED. A permanent test that would guard "One query" stays a separate
  human decision. The measurement holds for the reader as at `27c0088`, EF Core 10.0.11, SQL Server
  16.0.4265.3 and compatibility level 160; if the reader or the EF Core version changes, it is not relied on
  for the new version (added by the human on 2026-11-26).
- **H21.** "Observed" in Mutation proofs is written only by the planner, from the logs, in the first plan
  revision after the human has accepted a step's logs; no other role writes it, and until then it stays
  `pending`. A cell gives the red count over the filter's total, the red tests, the failure kind of any red
  that is not a Shouldly assertion, any difference between the mutation as applied and the row's wording, and
  the log's file name (the human's decision of 2026-11-26).

What changes:

- Session bound: the lemma and the Cookie and Circuit bullets now hold for a revocation while it is still in
  the store when the check's read observes the rows it changed; one undone before that moment is not seen
  there (H18; since r13, F1). The Goal and B9 refer to Session bound for the bound. H17's consequence sentence
  states the bound as well; Session bound gives it under H18's condition, and H17's text stays as recorded
  (since r13, O1).
- Session policy's role-change bullet, OQ-5 and ADR 0009's coverage list point at H18.
- Phase 5's text for roadmap row :175: the changes it states are those still in the store when the check reads
  them, and it points at ADR 0009 for the exact bound (since r13, F2).
- Mutation proofs: Observed for M1 to M6, from step S1's logs, run on `acead7b`, with M2's and M6's failure
  kind (H19) and M2's and M4's mutations as applied. Three rows, M3-rerun, S1-fix-A and S1-fix-B, record the
  proofs of f20b8c1 that code review r2's F7 asked for, run on `27c0088`, whose code is f20b8c1's. Their IDs
  are their logs' names, so the section's `<ID>.txt` rule holds; their line numbers are f20b8c1's.
- Mutation proofs: who writes Observed and what a cell gives (H21).
- DB review: DBR-1's routing, its two results and the measurement's scope, Phase 2's db-review inputs, DBR-2
  and route (a) (H20).
- Since r13: Phase 3's db-review also reads the DBR-1 records (H22), and Phases 2 and 3 each gain one test
  (H23); see the section Review response, re-review r13.

## Review response, re-review r13

Answers `thoughts/shared/reviews/2026-11-26_feat-pr7-session-security-plan-review-r13.md` (NEEDS_REVISION on
`28bd400`), with a row for each of its two required changes. H18 to H21 stay as recorded. Observations taken:
O1 in the section Revision after Phase 1, whose list "What changes" now says that H17's consequence sentence
states the bound and that Session bound gives it under H18's condition, while H17's text stays as recorded; O3
under H22, in the DB review block; O4 in the DB review block, which now names
`Microsoft.EntityFrameworkCore.SqlServer` and `Microsoft.EntityFrameworkCore.Design`, both pinned at 10.0.11
in `Directory.Packages.props`; O6 under H23, in the tests of Phases 2 and 3; and O7 in S1-fix-A's Expected
red, which now gives the abandoned-read test's full name. O2 and O8 ask for no change. O5 is not taken here:
whether H19's reading extends to a later step's `TimeoutException` red is the human's to decide when one
occurs.

The human's decisions of 2026-11-26, recorded here once and cited where they govern:

- **H22.** Phase 3's db-review also takes `process-1/facts.txt`, `process-2/facts.txt` and `plan-1.sqlplan`
  from the DBR-1 records as inputs (r13, O3). H20's measurement scope stays as recorded, and Phase 3's own
  db-review assesses the change in the call's frequency (the human's decision of 2026-11-26).
- **H23.** Phase 2 and Phase 3 each gain one test (r13, O6): the check returns `Valid`, the clock read that
  would apply it is exactly the check's `ApplyBefore`, and the cap has not come. The test shows that the
  session is rejected on the cookie, or the circuit signed out, and that the verdict is `DeadlineExceeded`,
  from the Information 3101 record on the cookie and the Information 3202 record in the circuit. Each is coded
  in its own phase (the human's decision of 2026-11-26).

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| F1 | Session bound's new exception is tied to the start of the read, while the proof needs the moment the read observes the rows the revocation changed | H18; planner | met | Session bound: the Lemma, Cookie and Circuit bullets; the section Revision after Phase 1, the first bullet of "What changes" | None. Whether this statement's role-row seek waits for an uncommitted write stays UNVERIFIED (r13's two-session run on SQL Server 2022 with `READ_COMMITTED_SNAPSHOT` off settles it), and the new wording holds either way | The review's wording, with its "it" written as "the rows R changed" in the Cookie and Circuit bullets and its "the due request's" as "each due request's" in the Cookie bullet (r14, O1; H26), and with one sentence of reason in the Lemma from the phase 1 db-review (:308-309) and Learn's SET TRANSACTION ISOLATION LEVEL: under locking READ COMMITTED one statement reads its rows at different moments and waits for a transaction that modified a row to complete before reading that row, while with `READ_COMMITTED_SNAPSHOT` on it reads a snapshot taken at its start. H18's text stays as recorded: it says that a change undone before a check's read is not seen, and its first sentence, that the check compares the role set it reads, covers an undo during the read |
| F2 | Phase 5's text for roadmap row :175 states the bound unconditionally | H18; planner | met | Phase 5, the text for roadmap row :175; the section Revision after Phase 1, its preamble and its list "What changes" | Phase 5's Validation is unchanged: none of its Grep checks reads the changed words | The review's first form: the row's changes are those still in the store when the check reads them, and the row points at ADR 0009 for the exact bound. The gate sentence stays verbatim (Non-goals), and row :174 is unchanged |

## Review response, Phase 2 code review

Answers `thoughts/shared/reviews/2026-11-27_feat-pr7-session-security-code-review-phase2.md` (NEEDS_REVISION on
`6e13500`), with a row for each of its four plan items, P1 to P4. Its R1 and R2 are code changes for the
coder's fix turn and change no plan text. Its O1 and O2 stay open as UNVERIFIED readings (H26), and O3 to O5
ask for no change. Re-review r14's O1 is taken in the F1 row of the section Review response, re-review r13, and
its O2 in the Y1 row of the section Review response, re-review r5 (H26). H18 to H23 stay as recorded.

The human's decisions of 2026-11-28, recorded here once and cited where they govern:

- **H24.** The Phase 2 code review's P1 is met by a direct test of the cookie validator. The HTTP case
  `Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession` stays. A new case
  cancels the request only after its own user's read has started, awaits the real `ValidatePrincipal` task
  under an independent real-time bound whose `TimeoutException` fails the test, and checks the logs and the
  principal only after the task has completed. The planner verifies from the code how the event is wired to the
  real scheme, and that `RequestServices = scope.ServiceProvider` gives the validator the context it needs (the
  human's decision of 2026-11-28).
- **H25.** Mutation step S2 gains one row for the new case. Its expected red is the new case alone, and its
  Observed stays `pending` until the human accepts S2's logs, as H21 sets out (the human's decision of
  2026-11-28).
- **H26.** This revision also takes the Phase 2 code review's P2, P3 and P4, and re-review r14's O1 and O2. The
  Phase 2 code review's O1 and O2 stay open as UNVERIFIED readings and are not taken into this revision (the
  human's decision of 2026-11-28).
- **H27.** DBR-1 records 10.0.11 as the resolved `Microsoft.EntityFrameworkCore` version of the
  `Envanex.IntegrationTests` project at `10fc45f`, and the record says that it holds for that project at that
  commit. DBR-2 stays open (the human's decision of 2026-11-28).

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| P1 | Record that the aborted-request case checks its absences once the read has ended; that when both waits are registered at the cancellation, Learn's LIFO order calls the check's callback first, so the case catches a regression that rejects or reports the abort synchronously only if the check's continuation runs inline through the validator, which stays UNVERIFIED; and that the case does not show behaviour 6's propagation at the validator; then record that branch as reached but not observed, or give it a test-only observation | H24, H25; planner | met | Phase 2, Tests to add: the aborted-request entry and the entry after it; row 17 of the section Review response; Mutation proofs, the S2-abort row | `CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal`; S2-abort, `pending` until the human accepts S2's logs (H21) | The review's second option, a test-only observation, with no new fixture member: the new case awaits the real scheme's `ValidatePrincipal` event itself, so its checks follow the validator's own task. The HTTP case stays, for the link from a client cancellation to the read's token |
| P2 | Record the idle case's construction and its condition `T >= I + 1 s` | H26; planner | met | Phase 2, Tests to add: `Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored` | None | — |
| P3 | Record the renewed `IssuedUtc` and `ExpiresUtc` assertions | H26; planner | met | Phase 2, Tests to add: `Cookie_OnceDue_ShouldReadOnceAndRenewWithTheCheckStartAsValidatedAt` | None | — |
| P4 | Note the two arming cases' clock-target check and `Disarm()` in `finally` (F4(c)), together with re-review r14's O2 | H26; planner | met | The Y1 row of the section Review response, re-review r5 | None | Noted beside r14's O2 in the Y1 row, as the review suggests, not in the two cases' entries |

## Revision after Phase 2

This revision answers no plan review. It records what Phase 2's records and reviews established after r15
approved the plan (`thoughts/shared/reviews/2026-11-29_feat-pr7-session-security-plan-review-r15.md`, APPROVED
on `9537076`): Phase 2's validation, from the tester's verdict, the /gate record and the filter record under
`TestResults/feat-pr7-session-security/`, whose paths and SHA-256s Phase 2's Validation gives; mutation step
S2's six logs under `TestResults/feat-pr7-session-security/mutations/`, run on `d2da0fb`; the phase 2
db-review (`thoughts/shared/reviews/2026-12-03_feat-pr7-session-security-db-review-phase2.md`); and the
observations of code re-review r1 of Phase 2
(`thoughts/shared/reviews/2026-12-01_feat-pr7-session-security-code-review-phase2-r1.md`, NEEDS_REVISION on
`63c1ac3`). No phase's Files list, signatures or Validation commands change, and no test, phase, file or
mutation row is added; the one step added is the three-run median that H29 places in Pipeline and order's
step 8. Phase 5 does not change, H1 to H27 stay as recorded, and nothing here approves a deploy or loosens #16
or any other deploy gate.

Re-review r15 marks all six of its observations as needing no change. This revision takes them so: O1 in
Phase 2, Tests to add, the entry
`CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal`
(H34); O5 and O6 in the same entry, O5 with code re-review r1's O2; O2 and O3 are settled by S2's logs
(section Mutation proofs); O4 asks for no change.

The human's decisions of 2026-12-03 and 2026-12-04, recorded here once and cited where they govern:

- **H28.** Phase 2's tester result, READY_TO_PUSH on d2da0fb, is accepted. The tester's own run of the four
  filtered Validation commands narrowed their output with grep (tester-verdict.md:224), a deviation from step 7
  of tester.md. The deviation is recorded and the commands are not run again, because the filter record at the
  same HEAD holds the four commands' exit codes and full output (the human's decision of 2026-12-03).
- **H29.** gates.txt:415 shows Envanex.IntegrationTests.dll at 1 m 11 s, so roadmap :207's follow-up applies.
  Its three-run median is measured at the end of PR 7a, before the last /gate (the human's decision of
  2026-12-03), as a step of Pipeline and order's step 8, right before /gate. It is not measured now, and any
  further work the median calls for needs its own approval (the human's decisions of 2026-12-04).
- **H30.** The phase 2 db-review stays as committed. Three of its readings are corrected in this plan, not by a
  -r1 of the review: the measured call's seeks, the overlap of a re-executed request's reads after a deadline,
  and what the two re-execution cases show (the human's decision of 2026-12-03).
- **H31.** Step S2's six logs, run on d2da0fb, are accepted as they are, and Observed for M7 to M11 and
  S2-abort is written from them (H21; the human's decision of 2026-12-04).
- **H32.** M7.txt stays the record, unchanged; a copy with its cookie value masked is used for sharing, and the
  value is quoted nowhere. That the assertion at CookieSessionRevalidationTests.cs:117 prints the auth cookie's
  Set-Cookie header, its value included, when it fails is an observation to take up later; this revision
  changes no test (the human's decision of 2026-12-04).
- **H33.** DBR-4 of the phase 2 db-review (:437-468) is recorded as an input to 7c's limiter design: on
  non-`/api` paths a client that keeps sending the same locally valid cookie after its revalidation interval is
  due can cause one session read per authentication pass. This window ends at the earlier of ticket expiry and
  the absolute session cap. At HEAD the host-wide limiter bounds the incoming request rate. The decision
  records the input only; the limits and exemptions are decided in 7c (the human's decision of 2026-12-04).
- **H34.** The aborted-request case on the direct call (H24) keeps context.Principal as soon as the context is
  built; after the task has completed, it checks with ShouldBeSameAs that the context's principal is that same
  object, and that ShouldRenew is still false (r15, O1). These checks test the final state of the direct call;
  the handler's behaviour on the HTTP side stays UNVERIFIED (the human's decision of 2026-12-04).

What changes:

- Phase 2, Validation: after the command block, a record of Phase 2's validation, with the three records'
  paths and SHA-256s (H28, H29).
- Pipeline and order: in step 8's PR-end sequence, the three-run median of roadmap :207 comes right before
  `/gate`, and in the paragraph after step 8 the sentence "That step is not part of this plan." is replaced by
  one that places the median there (H29). Nothing else in the section changes.
- Slicing rationale: the paragraph on what 7c inherits from 7a now names two inputs, H14's, as recorded, and
  H33's.
- Where the moved items go, the row "Global limiter partitions and exemptions": R2's three inputs stay as they
  are, now closed by a period, and the row's last cell adds H33's input. The row stays on one line.
- DB review: a block for the phase 2 db-review, after the block for DBR-1 and DBR-2 of the phase 1 db-review.
  It corrects three of the review's readings in this plan, not by a `-r1` of the review (H30), records that the
  review's re-run rule is not triggered, and routes its DBR-4 to 7c's limiter (H33).
- Phase 2, Read guarantee: its last sentence now says what the two re-execution cases settle and that they are
  green (H28), and what stays UNVERIFIED, keeping a narrower reading than the phase 2 db-review's (H30).
- Phase 2, Tests to add, the entry
  `CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal`:
  - the principal check's comparand and what the checks test (H34; r15, O1);
  - the scope pattern's lines at HEAD, CookieSessionRevalidationTests.cs:1127 and
    SessionVerdictServiceTests.cs:806, in place of "as Phase 3's direct cases use one" (r15, O6); r15 read the
    first as :1055 at `9537076`;
  - the case's condition I < L (r15, O5; code re-review r1, O2), with the wait for the user's read cited at
    HEAD as CookieSessionRevalidationTests.cs:491, which r1 read as :490 at `63c1ac3`;
  - the four citations into EnvanexAuthenticationEvents.cs, read at `9537076` and one line lower at `d2da0fb`
    (code re-review r1:16-18): :55-59 is now :56-60, :58 is :59, :82-83 is :83-84, and :83 in the context
    premise is :84. Other citations into that file, such as Phase 2 Files' :49-52 and :10-17, stay as they
    are.
- Mutation proofs: Observed for M7, M8, M9, M10, M11 and S2-abort, written from step S2's six logs, run on
  `d2da0fb` and accepted as they are (H21, H31). Every S2 run used the filter
  `FullyQualifiedName~Envanex.IntegrationTests.Sessions.CookieSessionRevalidationTests`, as each log's
  `dotnet test` line shows, and ran 27 cases, as each log's summary shows (r15, O3). The `:N` citations in the
  six cells are CookieSessionRevalidationTests.cs's at `d2da0fb`; M7's cell also names a line of its log,
  M7.txt's line 83. M7's cell was written from a copy of its log with the cookie value masked (H32). The logs,
  under `TestResults/feat-pr7-session-security/mutations/`, at these SHA-256s:
  - `M7.txt`: `2b1cb056bc28665e56d79ed5a63d05b1d0ab50bf8af040b5ecf059843aedbf1e`
  - `M8.txt`: `e1ba38978da535df09feef48176414450c4190b054b176b2f5887d32e9b3575b`
  - `M9.txt`: `7076e82eb95000481bc0632a239adde144073acf1e03f2a13525e160047476a5`
  - `M10.txt`: `c1892b2634766793293998734e8a22107d032ab4be6685f085c3910018673121`
  - `M11.txt`: `8703628074d6c9e5d23ed568ca31c998d40cfad95482b9a9bf2ec50c7da014f1`
  - `S2-abort.txt`: `5a313d330a40ea6eada9a2d9d6dd36cb87c216440ec687e9602bfc2281a3869b`
- S2-abort.txt settles r15's O2 and code re-review r1's O1: the HTTP case
  `Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession` stays green under
  the mutation, so that case's entry in Phase 2, Tests to add needs no revisit. gates.txt and S2-abort.txt
  settle r15's UNVERIFIED item on the new case: it is green on Phase 2's code (gates.txt:415) and red at its
  null check under S2-abort (CookieSessionRevalidationTests.cs:499).

## Review response, re-review r16

Answers `thoughts/shared/reviews/2026-12-07_feat-pr7-session-security-plan-review-r16.md` (NEEDS_REVISION on
`81241a1`), with a row for each of its two required changes, r16's R1 and R2. H28 to H34 stay as recorded.
Observations taken, in the sections H35 names: r16's O1 in the DB review block for the phase 2 db-review,
whose bullet on the review's re-run rule now cites the /gate run for every case passing (gates.txt:415) and
the tester's verdict for each pinned count's green assertion (tester-verdict.md:305-313); r16's O2 in the
section Revision after Phase 2, whose bullet on Mutation proofs now takes the filter from each log's
`dotnet test` line and the 27 cases from each log's summary; r16's O4 in the same section, whose sub-bullet on
the four citations into EnvanexAuthenticationEvents.cs now cites code re-review r1:16-18, which gives all four
renumbered lines, in place of tester-verdict.md:263; and r16's O5 in Phase 2, Validation, whose bullet on the
/gate record now quotes gates.txt:417 whole, `gate-exit=0 failed=` (H35). r16's O8 is taken under H36, with
the planner's third question: the two citations into JwtAuthenticationExtensions.cs that later phases read, in
Phase 1's session-host request rule and in Session bound, now give their lines at `87cad93`, and the citations
in the Files lists of Phases 1 and 2 stay as they are. r16's O3 is not taken here: where the three-run
median's record goes is decided before Pipeline and order's step 8 (H35). r16's O6 and O7 take no change
(H35). The period and the parentheses that the planner's first question asked about stay (H35), and the
planner's second question is r16's R1. r16's UNVERIFIED item on S2-abort's 26 passes stays as Mutation proofs
records it (H35).

The human's decisions of 2026-12-07, recorded here once and cited where they govern:

- **H35.** Re-review r16's R1 and R2 are met as r16 asks, and M7's Observed cell names its log line as
  "M7.txt's line 83". The planner's two punctuation choices stay: in the limiter row, the period that closes
  the sentence on the research R2's three inputs (R2:801-803); and in the entry for the aborted-request case
  on the direct call (H24), the parentheses around the text for r15's O5, the condition I < L. r16's O1, O2,
  O4 and O5 are taken in this revision: r16's O1 in DB review, r16's O2 and O4 in Revision after Phase 2, and
  r16's O5 in Phase 2, Validation. Where the three-run median's record goes (r16's O3) is decided before
  Pipeline and order's step 8. r16's O6 and O7 take no change in this revision. The HTTP case's green outcome
  under S2-abort stays as Mutation proofs records it: an inference from the log's summary, accepted with the
  logs (H31) (the human's decision of 2026-12-07).
- **H36.** Of the citations that r16 lists as not holding at HEAD (r16's section 8 and r16's O8), only the two
  that later phases read are re-pointed, to their lines at 87cad93, the last commit that changed code:
  JwtAuthenticationExtensions.cs:61-64 in Phase 1's session-host request rule, which is
  JwtAuthenticationExtensions.cs:71-74 there, and JwtAuthenticationExtensions.cs:100 in Session bound, which
  is JwtAuthenticationExtensions.cs:121 there. The other citations, in the Files lists of Phases 1 and 2, stay
  as they are, under the plan header's "Code facts are read at HEAD `ece0277`" (the human's decision of
  2026-12-07).
- **H37.** The planner returned this revision's text without writing it: it reported that it has no Edit tool
  and that writing the whole plan at once was beyond its output limit. The planner's caller applied that text
  and this decision once, as exact replacements, and checked the plan's git blob against one computed in
  advance. That is the one exception to H21's "no other role writes it", and it covers only H35's words in
  M7's Observed cell (the human's decision of 2026-12-07).

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| r16's R1 | The citation of the new case's null check, in the last bullet of "What changes" in the section Revision after Phase 2, names no file: write it as CookieSessionRevalidationTests.cs:499 in place of its bare "(:499)", and leave the rest of the sentence as it is | H35; planner | met | Revision after Phase 2: the last bullet of "What changes" | None: text only | — |
| r16's R2 | The sentence on the cells' line numbers, in the bullet on Mutation proofs in "What changes" in the section Revision after Phase 2, gives them all as CookieSessionRevalidationTests.cs's, which is false for the one log line M7's cell cites, M7.txt's line 83: scope the sentence to the cells' `:N` citations and name that log line, optionally write "M7.txt's line 83" in M7's Observed cell for "its line 83", and quote no cookie value | H35; planner | met | Revision after Phase 2: the bullet on Mutation proofs in "What changes"; Mutation proofs: M7's Observed cell | None: text only | Its sentence adapts r16's example wording to the cell's "M7.txt's line 83" (H35) |

## Review response, re-review r17

Answers `thoughts/shared/reviews/2026-12-07_feat-pr7-session-security-plan-review-r17.md` (NEEDS_REVISION on
`f156b3b`), with a row for its one required change, r17's R1. H35 to H37 stay as recorded. r17's O1 and O2
require no change, as r17 says.

The human's decision of 2026-12-07, recorded here once and cited where it governs:

- **H38.** H37's exception also covers H21's "in the first plan revision after the human has accepted a step's
  logs", for H35's words in M7's Observed cell only. H21's text, H35, H37 and M7's Observed cell stay as they
  are (the human's decision of 2026-12-07).

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| r17's R1 | Record how H21's "in the first plan revision after the human has accepted a step's logs" applies to H35's words in M7's Observed cell | H38; planner | met | Review response, re-review r17: H38 | None: text only | — |

## Revision after Phase 3

This revision answers no plan review. It records what was established after r18 approved the plan
(`thoughts/shared/reviews/2026-12-08_feat-pr7-session-security-plan-review-r18.md`, APPROVED on `f4368d0`): the
Phase 3 code review (`thoughts/shared/reviews/2026-12-10_feat-pr7-session-security-code-review-phase3.md`,
NEEDS_REVISION on `91f2fe7`); the dependency servicing commit `a464ee3`, made outside the plan's phases, and its
code review (`thoughts/shared/reviews/2026-12-12_feat-pr7-session-security-code-review-nuget-servicing.md`,
APPROVED on `a464ee3`, committed as `9f4e3a1`); one timeout of a Phase 3 case during the servicing; and the DBR-1
re-measurement on `9f4e3a1`. Phase 3's Files list and Signatures gain the one fixture member that the fake-clock
fix needs. No other Files list, signature or Validation command changes, no real-time bound changes, and no
test, phase or mutation row is added. Phase 5 does not change, H1 to H38 stay as recorded, and nothing here
approves a deploy or loosens #16 or any other deploy gate.

The human's decisions of 2026-12-14, recorded here once and cited where they govern:

- **H39.** The human accepts the candidate list `.git/dbr1-9f4e3a1-r2/candidate-accepted.sha256` as the accepted
  records list for `TestResults/feat-pr7-session-security/`. It is kept as `.git/dbr1-9f4e3a1-r2/accepted.sha256`,
  byte-equal to the candidate: 63 lines, SHA-256 `e17ab61bf3a769af1c67765974f1cf3ad4e02773870395f53e9b681d400eaaec`,
  holding the 46 lines of the previous accepted list unchanged and 17 lines for
  `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/`. The acceptance record is
  `.git/dbr1-9f4e3a1-r2/acceptance-decision.txt` (SHA-256
  `3e8c8635b9a14eb8a1a5c1ae883b84c50adb44c77e5ba4e9763287306670ba59`). The previous accepted list,
  `.git/s2-records-d2da0fb/after.sha256` (46 lines, SHA-256
  `2c8d95c758340fa530950e42a74d24afaf705ff33a343baa60539e02be26507f`), stays as it is, as do the candidate list
  and every record. The acceptance covers only that 63-line list: what the criterion results mean, and whether
  DBR-1 closes, are separate decisions (H40, H41). It carries four notes. (1) No four-line reply came from the
  coder that ran the re-measurement under prompt r2a (the reply its line 839 asks for): the turn ended with an
  HTTP 429 error, so its end line, PHASE_COMPLETE or STOPPED, is unknown, as are the SHA-256 and the line count
  that such a reply would have given for the report; the report, `TestResults/dbr1-work-9f4e3a1-r2/report.txt`
  (SHA-256 `b50c60ae4755b6ccd80aed06175043ff28fa34bfadb1a59c09c8184aab1d188e`, 42512 bytes, 708 lines), is a
  model's report. (2) The coder reported read-only departures: `pwd` before Step 0; two `diff` commands in Step 0
  that the prompt does not name, one of them ending with a PIPESTATUS exit line instead of `exit=$?`; and reads
  with the Read and Grep tools. None of them wrote a file. (3) A reporting departure: the report gives 14 block
  calls by name, "(as written in the prompt)", instead of their command text, with their outputs and exit codes,
  and the coder did not list this as a departure. (4) `process-2/facts.txt` and `process-2/run.txt` have no hash
  list from run time: their state then rests only on the coder's report of the P2CHECK and RUNCHECK output, and
  files rebuilt from the Part 3 output match them as they are now. Also decided: VERIFY needs no further action;
  the measurement, the builds and the test runs are not repeated; and the coder's missing reply stays unknown.
  This decision stands apart from H40 to H47 (the human's decision of 2026-12-14).
- **H40.** The re-measurement's two results are kept apart. Under the original criterion: `INVALID`
  (`TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/process-1/facts.txt`, SHA-256
  `2444c157a13dc6280034e6fb77aaa9b364b57179915c6f6e257fb95f8e041f5f`). Under the criterion the human approved on
  2026-11-23, after the `27c0088` process-1: `VALID`, with exactly one counted command, all seven conditions
  holding for that command against `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/plan-1.sqlplan`
  (SHA-256 `e90f4c8d8def490139650761ec17defa708a05e58499a014d28d74629b6fb2aa`), and an unambiguous match
  (`TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/process-2/facts.txt`, SHA-256
  `efb080a2c38f77d055cbb6524dab8110e23451e400a8dc24bbb634863fb86373`). Condition 6's SHA-256 of the normalized
  SQL matched the required value `0d152cb0aac6065b09054230d9c1d61b87733a14a712bd828cc7651deb884270`. For this run
  the criterion was fixed in advance (the human's decision of 2026-12-14).
- **H41.** DBR-1's closure is renewed for the measured `SessionStateReader.ReadAsync` call only, in this scope:
  the reader at blob `1c351241bc176a2f4714d43a89d70b97d0216bdb`; EF Core 10.0.16 and Microsoft.Data.SqlClient
  6.1.8, as resolved in `Envanex.IntegrationTests`; local SQL Server 2022 in Testcontainers at 16.0.4265.3,
  compatibility level 160; 10,000 synthetic users, 10,000 user-role rows, two roles and FULLSCAN statistics. The
  `27c0088` decisions and records stay as they are. The new results, their acceptance and its four notes go into
  this revision. After the HTTP 429 error, the coder's end line is unknown (the human's decision of 2026-12-14).
- **H42.** H20's scope rule applies to the Microsoft.Data.SqlClient version too: if the reader, the EF Core
  version or the SqlClient version changes, the existing measurement is not evidence for the new version, and if
  the single-command result is to be relied on for a new version, it is measured again. No package update opens
  an extra round by itself (the human's decision of 2026-12-14).
- **H43.** Under H22, Phase 3's db-review takes the two `facts.txt` files and the `plan-1.sqlplan` of the
  re-measurement on `9f4e3a1` as inputs, and assesses the change in the call's frequency itself. H27's record
  stays; the current package graph's evidence is recorded with its project and commit scope (section DB review)
  (the human's decision of 2026-12-14).
- **H44.** The real environment is a scope limit of H41's renewed closure, and no deploy condition is added for
  it. DBR-2 stays open and UNVERIFIED. #16 and the existing deploy controls stay as they are. Nothing here grants
  a deploy (the human's decision of 2026-12-14).
- **H45.** The Phase 3 code review's D1, by its option (a): the code stays. B2 and B11 describe correctly the
  parse through `SessionVerdictService.CheckLocally` that runs under the lock after the one clock read, and the
  section's other operations. B11's prohibitions stay (the human's decision of 2026-12-14).
- **H46.** The Phase 3 code review's D2: the code's prefix "Circuit session " in the 3204 and 3205 messages stays,
  the plan's two quotes are corrected, and no production code changes (the human's decision of 2026-12-14).
- **H47.** This revision gathers the pending items: H39 to H46; the servicing update, its F4 and the human's
  earlier planner notes; Y1; and the fake-clock fix's scope and verification method. The fake-clock fix follows
  the human's terms: in a test, the relevant wait is first observed registered, and only then is the clock
  advanced; three behaviours stay apart, the registration of the relevant next wait, a due timer's callback
  running inside the advancing call (the Phase 3 code review's F7 assumption), which is taken up on its own, and
  the run's continuation after `Task.Delay` completes, which Y1 and the run-await rule cover; the earlier
  timeout's cause stays unknown; similar tests are scanned; no time bound is lengthened; and the fix stays in
  tests, with the reason for any production change going to the human first. Under H21, S3's Observed cells stay
  `pending`. After the plan review approves this revision, R1's option (a) and the fake-clock fix are made in one
  coder round; then, in this order, the code re-review, Phase 3's db-review, the tester and S3 (the human's
  decision of 2026-12-14).

The Phase 3 code review has one required change, R1, a code change for the coder's round, now with its option
(a) (H47), and two decisions for the human, D1 and D2, taken as H45 and H46; each has a row below. Its other
findings ask for no plan change: F3, F5, F6, F9 and F10 confirm the code against the plan, and F4 finds every
other discarded set safe. F7's statement of what the valid-user case's token check relies on is taken in the
registration rule (Phase 1, after the run-await rule) as behaviour (ii). F7's information for S3, F8's reading of
where a run's continuations go and F11's account of the coder's validation stay UNVERIFIED until S3's logs, the
readings the review names and the tester's /gate record settle them, and F8's `ConfigureAwait(false)` is an
option this revision does not take. Its O1 to O3 require no change, as the review says, and none is taken.

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| R1 | CircuitSessionRevalidationTests.cs:1621-1631: make ProviderLogs' set one whose run cannot store into `CurrentRun` before `Circuit.Set` reads it, as Y1 requires; options (a), (b) and (c) | H47; planner | met | Phase 3, Tests to add: the ProviderLogs entry; Pipeline and order, step 5 | `ProviderLogs_ShouldCarryTheUserIdAndNeverTheEmail`; Phase 3's Validation and the tester's /gate after the round | Option (a): a principal validated now, then `AdvanceTo(now + Interval)` before the waits at :1630-1631. The code change is made in the coder round that follows this revision's approval (H47) |
| D1 | Where B2's principal is parsed; if the code stays, the planner amends B2's first sentence and B11's list for a state set | H45 | met | Phase 3: B2's first sentence; B11, a write's critical section | None: text only; code review | Option (a): the code stays, and the plan describes it, with the section's other operations from the review's F2 (A.2), checked against the provider at `9f4e3a1`. B11's prohibitions stay |
| D2 | The 3204 and 3205 texts: record the prefixed texts, or drop the prefix in the code | H46 | met | Phase 3, B4 | None: text only; no test reads the texts (the review's F9) | The plan quotes the code's texts (RevalidatingIdentityAuthenticationStateProvider.cs:524, :530 at `9f4e3a1`); no production code changes |

The servicing update. `a464ee3` moved Microsoft.AspNetCore.Identity.EntityFrameworkCore,
Microsoft.EntityFrameworkCore.SqlServer and Microsoft.EntityFrameworkCore.Design from 10.0.11 to 10.0.16, moved
Microsoft.Extensions.Options.ConfigurationExtensions and Microsoft.Extensions.Configuration.Binder to 10.0.16,
added Microsoft.Bcl.Cryptography 10.0.16 to Envanex.Infrastructure and Microsoft.Extensions.Validation 10.0.16 to
Envanex.IntegrationTests, and removed the System.Security.Cryptography.Pkcs override (the servicing review's F1).
The review approves `a464ee3` as a dependency change only; it approves no deploy and loosens no gate, #16
included (the servicing review :64-65). This revision takes from it:

- F4, with the human's planner notes: the runtime requirement goes into 7c's deploy steps, where #16's evidence
  runs (Slicing rationale, item 3). #16's steps and roadmap :209 stay as they are, and the requirement widens no
  DBR-1 scope. No roadmap change is planned: 7c carries the requirement through the Slicing rationale, and Phase 5
  does not change.
- F8(b): statements stale at HEAD are made accurate in time where they are made: the pinned EF Core version in
  the DBR-1 block's scope bullet (DB review); the Microsoft.Data.SqlClient version in C6 (Phase 1); and the
  advisor readings of Microsoft.AspNetCore.Identity.EntityFrameworkCore source at v10.0.0, in the r1 row F1, the
  r2 row G5, Deletion while serving's mechanism paragraph and its seeding-boot serving-write row, and Phase 4's
  LifecycleScope case, which describe a version other than the 10.0.16 that Envanex.Web ships since `a464ee3`;
  none of them is re-read. The framework-source readings of CircuitHost.cs at v10.0.11 and of
  EndpointHtmlRenderer.cs at v10.0.0, in Phase 3, keep their versions, also next to the text this revision
  rewrites in B2, and none is extended to 10.0.16.
- F8(c): the advisor record `thoughts/shared/notes/2026-11-05_pr7-security-architecture-advisor-record.md` is
  scoped to EF Core 10.0.11 and runtime 10.0.0 to 10.0.11 (its :15-16, :23), so its EF Core facts, C8's retry
  facts among them (its :110-121), predate 10.0.16. The dated record is not edited.
- F7 and F9: bullet 9 of `a464ee3`'s message states as checked what the records hold only as the coder's account,
  the restore, the build, the format check and the full test run. Those results stay UNVERIFIED until the
  tester's /gate on a HEAD that contains `a464ee3`, and no PR text presents them as checked.
- Not taken: F2's and F3's wording, F8(d)'s dotnet-ef pin and F8(f)'s note.

The report of the coder's analysis-and-validation run of 2026-12-12 says that the coder also ran grep, sed, awk
and cut on the plan, read-only, to find its sections, which that run's instructions did not list: a departure,
and one that changed no file.

The timeout. During the servicing, one run of
`Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval`
failed with a `TimeoutException` at CircuitSessionRevalidationTests.cs:690. A coder's read-only analysis of
2026-12-12, a model's report that is not in the repository, describes an ordering gap: after B4 applies a
`Valid`, the run reads the clock outside the lock (RevalidatingIdentityAuthenticationStateProvider.cs:502) and
then registers its next wait (:504, `Task.Delay` on the `TimeProvider`), while the case advances the fake clock
(CircuitSessionRevalidationTests.cs:683, :688) without observing that registration; an advance between the read
and the registration anchors the timer later, so it fires after the case's last instant. Of its two links, a
source reading settles one (section Review response, re-review r19): `FakeTimeProvider` anchors a timer's
relative due time to its own current time at registration. The other, that the scheduler lets that interleaving
happen, is UNVERIFIED. The cause of the timeout is not established and stays
unknown. The same shape is in the valid-user case (:365-375) and the revocation case (:266-272). The fake-clock
fix (H47) is the registration rule, stated in Phase 1 after the run-await rule, with its observation point, its
cases and its verification in Phase 3's evidence standard. It changes test code only. No production change
appears needed for it: a wait registered late falls due later, never earlier, and a check that then starts at or
after its `ApplyBefore` ends without a read (C4), while B4's in-lock read refuses a late `Valid`, so that order
fails closed. Were a production change to appear needed, its reason would go to the human first (H47).

The DBR-1 re-measurement on `9f4e3a1`: a block in DB review, after the block for the phase 2 db-review, records
its results, their acceptance, its scope, the package graph and Phase 3's db-review inputs (H39 to H44).

What changes:

- Slicing rationale, item 3: 7c's deploy steps carry the runtime requirement (H47; the servicing review's F4 and
  the human's planner notes).
- Review response r1, row F1, and re-review r2, row G5: the version note on their advisor readings (F8(b)).
- DB review: in the DBR-1 block, the scope bullet's pinned version is made accurate in time, and the bullet on
  the db-reviewers' inputs gives Phase 3's db-reviewer the files of the re-measurement (H43); a new block records
  the re-measurement (H39 to H44).
- Deletion while serving: the version note in the mechanism paragraph and in the seeding-boot serving-write row
  (F8(b)).
- Pipeline and order, step 5: the order after this revision (H47).
- Phase 1, C6: the Microsoft.Data.SqlClient version, with its scope (H43); the UNVERIFIED reading stays.
- Phase 1, after the run-await rule: the registration rule (Y1; H47).
- Phase 3, Files and Signatures: `SessionTimeProvider.ObserveTimerDueAt` (H47).
- Phase 3, B2 and B11: the parse and the decision inside a state set's critical section (H45); B4: the 3204 and
  3205 texts (H46).
- Phase 3, Tests to add: the ProviderLogs entry, with R1's option (a) (H47).
- Phase 3, the evidence standard: the registration rule's bullet, with its cases (H47).
- Phase 4, Tests to add: the version note in the LifecycleScope case (F8(b)), and the registration rule for the
  demo-disable circuit case once it is written (H47).
- Mutation proofs do not change: S3's Observed cells stay `pending` (H21, H47).

## Review response, re-review r19

r19 (`thoughts/shared/reviews/2026-12-15_feat-pr7-session-security-plan-review-r19.md`, NEEDS_REVISION on
`0398245`) asks for one change, text only, and finds the rest of the revision after Phase 3 correct against the
code and the tests at HEAD. This answer changes no Files list, signature, Validation command, test or mutation
row.

- **H48.** Four points on how the work goes on. (1) The coder round that H47 describes follows this answer
  without another plan review: r19 finds what that round implements correct (its sections 2, 3 and 5), its one
  change is text that it prescribes, and a reviewer is run again only when it will learn something new
  (CLAUDE.md, Verification rules). The next plan review also covers this answer. (2) That round also shows the
  ordering gap and its closing directly. It runs twice the three cases that the registration rule names, each
  time with a temporary `Thread.Sleep` in the provider between the clock read and the `Task.Delay` of the run's
  wait (RevalidatingIdentityAuthenticationStateProvider.cs:502, :504 at `9f4e3a1`): before the test fix, where
  they are expected red, and after it, where they are expected green. The provider is restored after each run,
  and the logs are `clock-gap-before.txt` and `clock-gap-after.txt` under
  `TestResults/feat-pr7-session-security/mutations/`. This is an experiment, not a production change. (3) Phase
  3's db-review runs beside the code re-review, on the same commit, because that round changes tests only. If the
  code re-review then asks for a change under `src/`, the db-review runs again on the commit that makes it. (4)
  No plan revision is opened only to fill S3's Observed cells: by H21's own rule they are filled in the next plan
  revision, which is expected after S4, with S4's (decided on 2026-12-22 under the human's delegation of that
  day).

| # | Required change | Governs | Disposition | Where in the plan | Tests or validation | Reason where it differs, is deferred or not met |
|---|---|---|---|---|---|---|
| r19's R1(a) | Account for every check in CircuitSessionRevalidationTests whose protective value rests on behaviour (ii), or on (ii) and (iii) together | planner | met | Phase 3, the evidence standard, "How each behaviour is shown" | None: text only | none |
| r19's R1(b) | Scope "no case's outcome depends on it" to the two circuit classes, and record the two outcomes on the shared session host that depend on (ii) | planner | met | The same place | None: text only | none |
| r19's O2 (optional) | The package-graph record calls an unfiltered `dotnet package list` output "four lines" | planner | met | DB review, the package-graph bullet | None: text only | The file is the project's whole list, 9,191 bytes; the four lines are what a grep of it printed |
| r19's O4 (optional) | A stop-and-report when an observation never completes | planner | met | Phase 3, the evidence standard, behaviour (i) | The coder round | none |

Source readings of 2026-12-22, made for the human from the tagged sources on GitHub. They are readings, not
records in the repository. They settle r19's U1, U2 and U3:

- `FakeTimeProvider` at dotnet/extensions tag `v10.10.0`, the pinned version of
  `Microsoft.Extensions.TimeProvider.Testing` (FakeTimeProvider.cs). A timer's wake time is the clock's own
  current time at registration plus the due time (:202-207, :217-227). `Advance` moves the clock and then invokes
  every due timer's callback on the calling thread before it returns (:124-134, :231-311), with one exception:
  while that wake loop is already running, in another thread or further up the same call stack, the call returns
  at once and the running loop invokes the callbacks (:233-237). `GetUtcNow` and `CreateTimer` enter the same
  loop (:83, :226).
- `Task.Delay(TimeSpan, TimeProvider, CancellationToken)` at dotnet/runtime tag `v10.0.16` (Task.cs). It
  truncates the delay to whole milliseconds (:5779-5788). For a delay that is not zero and a provider other than
  `TimeProvider.System`, it calls the provider's `CreateTimer`, with that delay as the due time and
  `Timeout.InfiniteTimeSpan` as the period, before it returns (:5773-5777, :5796-5817).

So behaviour (ii) holds except while the wake loop is already running. Where a run's continuation runs, behaviour
(iii), is not settled by these readings.

## Revision after Phase 4

This revision answers no plan review. It records what was established after the answer to r19 (`41032e2`): Phase
3's code re-review r1, db-review and validation; mutation steps S3 and S4; and Phase 4's code review, the comment
correction it asked for, its re-review r1, its db-review and its validation. Phase 5's roadmap list changes the
text of two of its new rows and gains two items (H51), the last steps run in another order (H50), item 3 of the
PR-end DB check expects five files in which only comments changed (H49), and the mutation table gains one row,
M17-cap (H49). No other Files list, signature, test or Validation command changes, H1 to H48 stay as recorded,
and nothing here approves a deploy or loosens #16 or any other deploy gate.

The decisions of 2026-12-22 and 2026-12-23, taken under the human's delegation of 2026-12-22, recorded here once
and cited where they govern:

- **H49.** Six points on how the work since the answer to r19 ran. (1) S3 and Phase 4's coder shared one turn on
  `f288eec`, S3 first. (2) Phase 4's code review and db-review ran side by side on `10f6885`. The code review
  found the code correct on every point and asked for three comment changes; `d04bd50` makes them and takes its
  observations O2, O3, O5 and O6, comment lines only, in five files. Three of the five, DemoAccountOptions.cs,
  IdentitySeedingExtensions.cs and Program.cs, are not in Phase 4's Files list; their comments described the
  seeder as it was before the phase. The db-review did not run again on `d04bd50`: every line that it changes is
  a comment (the re-review r1, its point 1), and a reviewer is run again only when it will learn something new
  (CLAUDE.md, Verification rules). Item 3 of the PR-end DB check expects these five files from now on (section DB
  review). (3) S4 ran on `0b8547e`, in one turn with Phase 4's tester and before it. (4) M17 names the
  at-deadline case in place of the at-cap one. Without B4's in-lock time check a `Valid` applied at the cap is
  published, and the run's next loop then signs the circuit out at the cap with the same verdict, so the at-cap
  case stays green; M17-cap, a row added here, shows what that case protects. (5) A named test that is red by the
  `TimeoutException` of its own bound counts as caught, as H19 reads M2 and M6: in M12, M13, M14, M17, M29 and
  M30. This answers, for S3, the question that O5 of re-review r13 left open. M23's first named test counts by
  the `DbUpdateException` that escapes `IssueAsync`, because that exception is what the test is there to prevent.
  (6) Not taken: the observations O1 to O4 of Phase 3's code re-review, and a `DistinctBy` on the accounts to
  delete (O1 of Phase 4's code review, O3 of its db-review). Only a write from outside the application can give
  an account the marker twice, and a boot that then has to delete that account fails before it serves anything.
- **H50.** The last steps. Phase 5 changes documentation only, and its texts are in this plan word for word, so
  they are applied without a coder turn, in a commit of their own (H7). The whole-branch code review is also
  Phase 5's code review, and the PR-end tester runs Phase 5's Validation with its text checks. The explainer runs
  after Phase 5's commit, on Phase 4's READY_TO_PUSH, because no behaviour changes after that verdict. No plan
  re-review r20 runs for this revision: it holds records and Phase 5's texts, and the whole-branch review reads
  both.
- **H51.** What the reviews leave to later slices. (1) The phase 4 db-review's O1: by reading, a sign-in's token
  insert, a rotation or a logout can deadlock with a disabling boot's deletion. A request that SQL Server picks
  as the victim answers 500; a boot that it picks fails as a whole, as in H14, and the next boot converges. No
  order leaves wrong data, because the foreign key holds and a boot reports success only after its commit. 7c
  takes it with its retry strategy, which has to wrap `SeedAsync` from outside; EF Core 10.0.16 counts error 1205
  as transient (a source reading, SqlServerTransientExceptionDetector.cs:614). (2) Its O2: nothing prunes
  `auth.RefreshTokens`, so a disable deletes in one statement every row that the demo account has gathered, and
  thousands of rows can escalate to a table lock until the commit. (3) Its O4: on an account that many visitors
  share, H12's refusal is also ordinary contention, a wrong password beside a right one; 7b's one-click door
  inherits it. (4) The phase 3 db-review's DBR-7: a state set repeated between a principal's due time and its
  latest verdict moment starts one read each time and passes no HTTP limiter. 7b's live test settles whether the
  hub accepts such a set; if it does, 7c's limits take it as an input beside DBR-4 (H33). (5) N1 of Phase 4's
  code re-review: two enabled boots with different `Demo:Email` values can both commit, and two marked accounts
  then exist until the next boot; it belongs to the seeder-against-seeder race, 7c's. (6) 7c reads
  `is_optimized_locking_on` together with DBR-2's `is_read_committed_snapshot_on`, because both change what
  waits. Points (1) and (2) go into Phase 5's texts, and points (1), (4) and (6) into the Slicing rationale's
  list of what 7c inherits.
- **H52.** S3's fourteen logs and S4's seven are accepted as they are, and Observed is written from them (H21),
  by the human's advisor in the planner's place. S3 ran on `f288eec`, every run with the filter
  `FullyQualifiedName~Envanex.IntegrationTests.Sessions.Circuit`, 57 cases. S4 ran on `0b8547e`; each log shows
  its filter and its total. In S3's cells `:N` is a line of CircuitSessionRevalidationTests.cs and `W:N` one of
  CircuitStateWriteTests.cs; in S4's, `:N` is a line of the file that holds the row's tests. It is the line of
  the failing assertion or wait. A `TimeoutException` comes from the case's own bound (H19) unless the cell says
  otherwise, and every other red is a Shouldly assertion unless the cell says otherwise. The logs, under
  `TestResults/feat-pr7-session-security/mutations/`, at these SHA-256s:
  - `M12.txt`: `6308e0f418130d29b89a4c367f260f32044daea6e091cd077bcb49ec2b8d368d`
  - `M13.txt`: `d0588869fac9466ec3402a7f4d637068bb8cb6e286ecbf97a6ca548d39c6b1a9`
  - `M14.txt`: `ba3032fdbd6279f13aeb290a4f93bb8ae52a94a30aff6df0b876d8b9b78173e6`
  - `M15.txt`: `3493017883ed70f82cf10884a0324c1af1df81be0774171d64b9453104fa584e`
  - `M16.txt`: `dd955b42cbe16ac55d765b2053ca93e6f350dcd44446ed7c12a7f2f7caa4a3e7`
  - `M17.txt`: `956fa868bd94aac5e102447f1dcf82f0509a8dd4d5ec2e9cfbad6c6a2417c47b`
  - `M17-cap.txt`: `0e71d9fae15b52a2632a39349a3f9b17a5eb70e80572bafb3fcb458e5e600c06`
  - `M24.txt`: `1b255279ce89bbeb0fed28caf428aa140870c673ff6847234c56baf831546023`
  - `M25.txt`: `199b43914dfa6a2a2632258284f8052fc5a4f6754934a86527afe19e3f7a6403`
  - `M26.txt`: `ead80f0f5ae2b411f98dd63381c6e2f25f92c6bdf1716e573207ae0de1235ccc`
  - `M27.txt`: `4e1475c8de6489ed43ece09199ac283d3136e5b6516ad7ddde3d492be9f2f686`
  - `M29.txt`: `ede548e2ac743721e7785024213839308b2e6f44c0dda99ca216029507f84fa5`
  - `M30.txt`: `0d43c8898e2da570b74a7e62f9850fb2375518859b05d0abbcb4dd99d7c62e2d`
  - `M31.txt`: `4a98563660ce97fcccf27b70a4f986fc4d96c8a380392cd235ee7f1dc7bd2c49`
  - `M18.txt`: `95d2356c931b2451c3aa640581c096a81efdf982764acc31d80d645cebc9a0cf`
  - `M19.txt`: `097277702d78ad287ea05c07beddf482a05edf6f262ec65c888861b205192da2`
  - `M20.txt`: `5c0adb9fbbd6e86e0757a10cbf2b09d521e6d1c1f11318bad87c9eec7c3c300a`
  - `M21.txt`: `9245105428c11dfd1d736ebdc9b3d60fb8de6b16375a18e2fe60a08617a99da2`
  - `M22.txt`: `aacaca8e2dbb7e59e9e203eed4e434cc2e1717b7ea8fa60299d65359f05bfb1c`
  - `M23.txt`: `55cd8b91eef2ccf2d31c9c354b73ac55302935ad513274cb41a2d98874ca5625`
  - `M28.txt`: `1b491d4cdc5063cad160f20383a3c47284e8b0d11b29bc115fcc9e852ce0b394`

Claims that this plan marks UNVERIFIED where it makes them, and that the green cases, the logs or a source
reading now settle. The text in place stays as recorded:

- Identity opens no transaction of its own, so the boot's one transaction holds every `UserManager` write: the
  two rollback theories, which M21 turns red.
- SQL Server raises 547 for a token issued to a deleted user:
  `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`, and M23.txt.
- Identity's store reports a lost update or deletion as `ConcurrencyFailure`: every recorded `StoreOutcome`
  (M28.txt holds five) and the serving-write theory.
- `AddEntityFrameworkStores` registers the ten-parameter `UserStore`, on the scope's own context:
  `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext`.
- The claims factory copies the marker into the cookie:
  `DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie`.
- `FindByIdAsync` answers from the tracked user, so the form door issues a cookie after the deletion:
  `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldIssueACookieThatItsFirstDueRequestRejects`.
- `AccessFailedAsync` stamps `LockoutEnd` on a user whose lockout is off (AR-C4): the control in both new
  IdentityServiceTests cases. `CreateAsync` turns lockout on for a new user (AR-C4): UserManager.cs:511 at
  dotnet/aspnetcore v10.0.16, and M20.txt, where the created account stays lockable.
- The servicing `a464ee3` restores, builds, keeps its format and passes the full test run (F7 and F9 of its
  review): the tester's /gate on `f288eec`, which contains it.

Still UNVERIFIED, all 7c's: which error a refresh rotation that races a deletion reports; any behaviour with
`READ_COMMITTED_SNAPSHOT` on; a disable on the real host; and the deadlock and the two-address case of H51, which
rest on reading.

Readings corrected here, at `0b8547e`. CookieSignInService.cs:59-64 and :68 in the text are now :66-70 and :80,
and IdentitySeedingExtensions.cs:23-27 is :24-28. `auth.AspNetUserClaims` has one more index than the one that
row 4 of the DB review table calls the only one, its clustered primary key; the scan stands.

The records of the two validations:

- Phase 3: the tester's READY_TO_PUSH on `f288eec`. The build at 0 warnings and 0 errors; 155, 169 and 572 tests,
  Sessions 137 and Blazor 17, none failed and none skipped; `Envanex.IntegrationTests` at 1 m 11 s. The records
  are archived under `TestResults/feat-pr7-session-security/archive/phase3-f288eec/`: `tester-verdict.md`,
  SHA-256 `91c80f88246e2efe0f689c5af795ed9d9e11ace23eedbc3eccc3f8aac7edf1af`, and `gates.txt`, SHA-256
  `81f186ead584db2e77016522fbad682031414fb83640b54fee87b5bf40410ae6`.
- Phase 4: the tester's READY_TO_PUSH on `0b8547e`. The build at 0 warnings and 0 errors; 155, 169 and 620 tests,
  none failed and none skipped; DemoAccountSeederTests 39, IdentityServiceTests 16,
  IdentityServiceTimingOrderTests 10, RefreshTokenServiceTests 28, IdentitySeedingScopeTests 1, Sessions 152 and
  DemoAppSettingsTests 2; `Envanex.IntegrationTests` at 1 m 22 s, for roadmap :207's follow-up (H29). The
  records, under `TestResults/feat-pr7-session-security/`: `tester-verdict.md`, SHA-256
  `ef869b8768a22f38e2f18a63d67671f040979f9e9f3a7c85ca76f7fb5d8f0097`, and `gates.txt`, SHA-256
  `f8089e55458bb8916c059153f33278a3afe94e8b4cb945fa9fcd2dd9fb50a50c`. The verdict file puts one line in place of
  gate.sh's list of 107 files; gates.txt:15-121 holds the list, so nothing is run again.

What changes:

- Slicing rationale: 7c inherits two more inputs (H51).
- Deletion while serving: the logout row and the waiting-request row name the deadlock (H51).
- DB review: item 3 of the PR-end check expects `d04bd50`'s five comment-only files (H49).
- Pipeline and order: steps 7 and 8 (H50), and Phase 5's suggested commit subject, which was longer than 72
  characters.
- Phase 5, Files: the texts of the second and the third known-gap row, and the items 11 and 12 (H51; item 12 only
  records that #19 is merged).
- Mutation proofs: Observed for S3 and S4, M17's expected red, and the row M17-cap (H49, H52).

## Revision after the branch review

This revision answers the whole-branch code review of `4e40b6a`
(`thoughts/shared/reviews/2026-12-24_feat-pr7-session-security-code-review-branch.md`, NEEDS_REVISION). The
review found the code right on its ten points and asks for four changes, F1 to F4, in one comment and three
documents. All four hold and are made. Its observation O1 asks for none and is made all the same, because it is a
gap in the code (H54). H1 to H52 stay as recorded, and nothing here approves a deploy or loosens #16 or any other
deploy gate.

The decisions of 2026-12-24, taken under the human's delegation of 2026-12-22:

- **H53.** The findings. F1, with O2: two comments, in IdentityInfrastructureExtensions.cs and
  DemoAccountSeeder.cs, in a commit of their own. F2, with O5: the journal. F3, with O3: ADR 0009, which also
  gains H54's case, because the list under "ADR needed?" asks for every kind of failure on both paths. F4:
  roadmap :213 joins Phase 5's list as item 13. Not made: O4, because that summary is incomplete, not wrong. The
  coder makes the changes under `src/` and `tests/`; the documents' texts are written in advance and applied
  without an agent, as in H50. No plan re-review runs, because the branch re-review reads this section. Its file
  ends in `-r2`: pr SKILL.md counts a review without a number as the first.
- **H54.** O1: a circuit whose wait or check throws. `RunAsync` logged Error 3201 and ended, and the circuit kept
  its authenticated state with no later check and no cap. That is against H9, by which every non-cancellation
  failure fails closed on both paths, unexpected ones included. It is also against this plan's claim that the
  provider matches the framework's base class there (Phase 3, Failure policy): that class logs the exception and
  then signs out (RevalidatingServerAuthenticationStateProvider.cs at v10.0.16). The review
  asked for no change, because only an absurd setting or a broken contract reaches the case. Runs made for the
  human outside the repository, on the branch's own provider and verdict service, showed how little that takes:
  with the shipped settings, the store failed, the log record of that failure threw, and more than an hour after
  its cap the circuit was still signed in. The cookie path is closed, because an exception there fails the
  request. Nothing was exposed: no circuit runs before 7b adds the first interactive component. The change is B6's
  third source: the run signs the circuit out through the one write point before it logs 3201, so a log that
  throws cannot keep the circuit open. Its two tests come first and must be red on the old provider.
  `EnvanexSessionOptionsGuard` gets no upper bound: a run that has to wait longer than a timer takes now signs its
  circuit out at once, and 3201 says why.
- **H55.** No db-review runs again. The provider's change adds no query, no transaction and no read, because a
  run that fails still ends there, and every other change under `src/` is a comment. Item 3 of the PR-end DB check
  names the files and what must hold (section DB review).

What changes:

- DB review: item 3 of the PR-end check (H55).
- Phase 3: B3, B6, B11, the failure policy, one argued case and two tests (H54).
- Phase 5, Files: item 13 (H53).

## Revision after the branch re-review

This revision answers the re-review r2 of the whole branch, of `eb4d4cc`
(`thoughts/shared/reviews/2026-12-24_feat-pr7-session-security-code-review-branch-r2.md`, NEEDS_REVISION). It
found H54's fix, its tests and the first review's corrections right, and asks for one change, F5, in comments. F5
is made, and so are the observations that name a loose sentence or a loose test. H1 to H55 stay as recorded,
except for two sentences of H54, corrected in place (H56). Nothing here approves a deploy or loosens #16 or any
other deploy gate.

The decisions of 2026-12-24, taken under the human's delegation of 2026-12-22:

- **H56.** The findings. F5: SessionVerdictService.cs and SessionCookieValidator.cs still said that a check never
  throws; they now say what H54 says. This plan made the same claim in CheckAsync's signature comment (Phase 1) and
  in items 6 and 7 of Phase 2's pipeline (O8), and is corrected there. O11: the provider's remarks, B1 and the
  provider's signature comment name the third kind of write, and the circuit tests' remarks name the providers that
  a case makes itself. O6: the first of H54's two tests also asserts which log records were refused, so it shows
  that its check threw. O7 and O9: two sentences of H54, one clause of Phase 3's failure policy and the journal's
  lesson. The framework's base class logs before it signs out, so a log that throws keeps that class signed in, as
  a run made for the human on 10.0.16 confirmed; this provider signs out first. Not made: O10, because only a
  broken log or a broken clock reaches it. The log case changes a name in a record, and the production clock does
  not throw. The coder makes the changes under `src/` and `tests/`; the documents are corrected as in H53.
- **H57.** What the cookie path does with a check that throws rests on reading and on a run made for the human
  outside the repository: a minimal app with this app's error middleware, whose `OnValidatePrincipal` throws,
  answered 500 with no content, and the error page's own pass failed the same way. No repository test drives it.
- **H58.** Item 3 of the PR-end DB check gains a tenth file, SessionCookieValidator.cs, in which only comments
  change. H55's reason holds, so no db-review runs again, and no plan re-review runs, because the branch re-review
  r3 reads this section.

What changes:

- H54: two sentences (H56).
- DB review: item 3 of the PR-end check (H58).
- Phase 1: CheckAsync's signature comment. Phase 2: items 6 and 7 of the pipeline (H56, H57).
- Phase 3: B1, the signature comment of `SetAuthenticationState`, the failure policy, the tests' introduction and
  the first of H54's two tests (H56).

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
  7c), JWT lifetimes or bearer validation. `IssueAsync` gains one failure classification and
  `IdentityService` one early return (Phase 4). No `ReturnUrl`, no `WWW-Authenticate`.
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
| 4 | `GetUsersForClaimAsync(marker)` on `auth.AspNetUserClaims`, once per boot with the demo on or off: a scan, because `ClaimType` and `ClaimValue` are `nvarchar(max)` and the only index is `IX_AspNetUserClaims_UserId` (InitialIdentitySchema.cs:89-90, :190-193). Accepted under the current demo scale (the application writes one claim row per marked account and no other user claims), subject to the db-reviewer's evaluation. The boot's lifecycle transaction on `EnvanexIdentityDbContext`: `BeginTransactionAsync`, then the `UserManager` writes `CreateAsync`, `AddClaimAsync`, `SetLockoutEnabledAsync`, `AddToRoleAsync`, `DeleteAsync` (cascading `auth.AspNetUserRoles`, `auth.AspNetUserClaims`, `auth.AspNetUserLogins`, `auth.AspNetUserTokens`, `auth.RefreshTokens`). `IssueAsync`'s foreign-key failure path, and `IdentityService`'s early return after a failed reset (H12), which keeps a stale tracked update from reaching a later save in the request | A scan, a user-initiated transaction (relevant to a later retrying strategy, R2:990-996), cascading deletes, and a request's shared context | `thoughts/shared/reviews/YYYY-MM-DD_feat-pr7-session-security-db-review-phase4.md` | `Verdict: DB_APPROVED` before Phase 4's tester |
| 5 | None | — | — | — |

PR-end check, run by the human before `/pr` (after `/gate`):

1. Each of the four files exists, and the highest `-rN` of each kind starts with `Verdict: DB_APPROVED`.
2. For each, `git merge-base --is-ancestor <its Head> HEAD` exits 0.
3. `git diff --name-only <Head of the newest db-review> HEAD -- src/ tests/ db/` prints exactly ten files: the
   five of `d04bd50` (H49); `src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs` (H53); for
   H54 and H56, `RevalidatingIdentityAuthenticationStateProvider.cs`, `SessionVerdictService.cs` and
   `SessionCookieValidator.cs` under `src/Envanex.Web/Authentication/`, and `CircuitSessionRevalidationTests.cs`
   under `tests/Envanex.IntegrationTests/Sessions/`. Outside that provider and that test file, every line that the
   same diff adds or removes is a comment; the provider's code change is H54's, which H55 covers. Anything else is
   a code change after the last db-review, and that phase's db-review runs again.
4. The PR body's Verdicts list cites the four files in pr SKILL.md:93's form.

Phase 5 records the automation gap as a known-gap row; fixing it is not part of this PR (H5).

**DBR-1 and DBR-2 of the phase 1 db-review**
(`thoughts/shared/reviews/2026-11-18_feat-pr7-session-security-db-review-phase1.md`; the line numbers below
are that file's).

- DBR-1 (:286-301) asked for the SQL text, the command count and the actual plan of one
  `SessionStateReader.ReadAsync` call, captured by a step with a shell before Phase 2's db-review. A separate
  coder turn on `27c0088`, before Phase 2's coder, captured one call with Extended Events; its records are
  under `TestResults/feat-pr7-session-security/dbr1/27c0088/attempt-1/`.
- The two results, kept apart:
  - Under the original criterion: `INVALID`.
    `TestResults/feat-pr7-session-security/dbr1/27c0088/attempt-1/process-1/facts.txt`, SHA-256
    `4827df36beacfd6e809ed67f9ab7c5df48b9e6c135eeb37d928bedf204104ec8`. Its one unmet condition is the
    command-plan match: the captured plan's statement carries no `StatementText`.
  - Under the criterion the human approved on 2026-11-23, after process-1: `VALID`, with exactly one counted
    command. `TestResults/feat-pr7-session-security/dbr1/27c0088/attempt-1/process-2/facts.txt`, SHA-256
    `8c3862620db224c71e7bfcfcb3f4cbb43d82ebb60f6f304eecd03a707c09a0c9`. Its section D writes the criterion
    out; its section C repeats the original evaluation, with process-1's result.
- Under the approved criterion, process-2 records one `sp_executesql` command that declares `@userId` as
  `uniqueidentifier`, and a matched plan,
  `TestResults/feat-pr7-session-security/dbr1/27c0088/attempt-1/plan-1.sqlplan` (SHA-256
  `35a1278621a9a99174825e793ed43d7274bad602ca72dda1d3eeefb4e7388622`), that reads each of the three tables
  with a Clustered Index Seek on its primary key, joined by Nested Loops, with no Key Lookup and no Warnings
  element. These hold only at the measured size and with the statistics recorded in that attempt's
  `setup.txt`.
- The measurement's scope (H20): the reader as measured,
  `src/Envanex.Infrastructure/Identity/SessionStateReader.cs` at blob
  `1c351241bc176a2f4714d43a89d70b97d0216bdb` (`27c0088`); EF Core 10.0.11, the version at which, at `27c0088` and
  until `a464ee3` moved both to 10.0.16 (H41; the block for the re-measurement on `9f4e3a1` below),
  `Directory.Packages.props` pinned `Microsoft.EntityFrameworkCore.SqlServer` and
  `Microsoft.EntityFrameworkCore.Design`; SQL Server 16.0.4265.3 and compatibility level 160, as `setup.txt`
  records them. If the reader or the EF Core version changes, this measurement is not relied on for the new
  version.
- The resolved EF Core version (H27): for the `Envanex.IntegrationTests` project at `10fc45f`,
  `dotnet package list --project tests/Envanex.IntegrationTests/Envanex.IntegrationTests.csproj --include-transitive --no-restore`
  exited 0 and printed one line for exactly `Microsoft.EntityFrameworkCore`, resolved to 10.0.11 (the caller's
  command output of 2026-11-27, taken as given). The record holds for that project at that commit only; it
  covers no other project and no later commit.
- H20 closes DBR-1 for that measured call. With one counted command, the db-review's single-command
  expectation (:218-219, :353-354) holds for that call, and its `-r1` rule is not triggered.
- Phase 2's db-reviewer read `process-1/facts.txt`, `process-2/facts.txt` and `plan-1.sqlplan`, at the hashes
  above, besides its usual inputs (H20). Phase 3's db-reviewer takes, under H22, the same three files of the
  re-measurement on `9f4e3a1` (H43; the block for that re-measurement below), and assesses the change in the
  call's frequency itself; neither set of DBR-1 records measures it (H22, H43). H22's text stays as recorded.
- DBR-2 (:303-314) stays open: whether `READ_COMMITTED_SNAPSHOT` is on in the target database is UNVERIFIED,
  and the DBR-1 records, taken in a test container, do not answer it.
- A permanent test that would guard "One query", the db-review's route (a) (:299-300), is a separate human
  decision; this revision adds none.

**The phase 2 db-review**
(`thoughts/shared/reviews/2026-12-03_feat-pr7-session-security-db-review-phase2.md`; `Verdict: DB_APPROVED` on
`8f79e2a`, committed as `d2da0fb`; the line numbers below are that file's).

- For the measured call (H20), plan-1.sqlplan records three Clustered Index Seek operators: PK_AspNetUsers
  returned 1 row in 1 execution (NodeId 2), PK_AspNetUserRoles 2 rows in 1 execution (NodeId 6), and
  PK_AspNetRoles 2 rows in total over 2 executions (NodeId 7). process-2/facts.txt:249-251 records the same
  rows, 1, 2 and 2, and no execution counts. The review's "three single-row seeks" (:328) does not match this
  record; its verdict does not depend on it (H30).
- The review's statement that a re-executed request never holds two session-read connections at once
  (:358-359, :388) holds only when the first pass's read has returned before the re-execution starts. When the
  first pass ends at its deadline (DeadlineExceeded), its read may still be running (C6; the review's
  :300-303); on an anonymous-open path, where a failure after a rejection is re-executed (:352-357), the
  re-execution's read can then overlap it. How many session-read connections such a request holds at once, and
  for how long, is UNVERIFIED. The review's :511-515 addresses when the abandoned read's command and connection
  end. Establishing actual overlap and its duration would also require the second pass's connection timing for
  the same request (H30).
- What the two re-execution cases show, and what they do not: Phase 2, Read guarantee (H30).
- The review's re-run rule (:565-566) is not triggered: Phase 2's /gate run passed every case (gates.txt:415),
  and the tester's verdict maps each count the review's cases pin to its green assertion
  (tester-verdict.md:305-313).
- DBR-4 (:437-468) is recorded as an input to 7c's limiter (H33), in the limiter row of the section Where the
  moved items go.

**The DBR-1 re-measurement on `9f4e3a1`** (H39 to H44; the section Revision after Phase 3).

- Why: `a464ee3` moved `Microsoft.EntityFrameworkCore.SqlServer` and `Microsoft.EntityFrameworkCore.Design` from
  10.0.11 to 10.0.16 (`Directory.Packages.props:17-18`), and with them Microsoft.Data.SqlClient from 6.1.6 to
  6.1.8 (the servicing review's F7, item 8), so by H20's rule the `27c0088` measurement is not relied on for those
  versions. The reader is unchanged: `src/Envanex.Infrastructure/Identity/SessionStateReader.cs` is at blob
  `1c351241bc176a2f4714d43a89d70b97d0216bdb` at `9f4e3a1`.
- A coder turn on `9f4e3a1` captured one `SessionStateReader.ReadAsync` call again, under prompt r2a (SHA-256
  `831cc8b50556c56b6836790c6400457024411d3589245fdbddbd4338ee68770a`), and ended with an HTTP 429 error. Its
  records, under `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/`, are accepted as one list (H39):
  `.git/dbr1-9f4e3a1-r2/accepted.sha256`, 63 lines, SHA-256
  `e17ab61bf3a769af1c67765974f1cf3ad4e02773870395f53e9b681d400eaaec`, with the acceptance record
  `.git/dbr1-9f4e3a1-r2/acceptance-decision.txt`, SHA-256
  `3e8c8635b9a14eb8a1a5c1ae883b84c50adb44c77e5ba4e9763287306670ba59`. The basis, as that record states it: the
  Part 3 checks, run with `dbr1-r2a-part3-checks-v2.txt` (SHA-256
  `3161507eafc57c9245a5689ccf0cdd05ea4c11fce0aa6de86c12888b6d9ff44f`), each gave the expected result, the listing
  of the temporary directory with its expected exit 2 included, and REPORT was not run, because there was no
  original reply; each of the 17 new hashes agrees with at least one value from another source (the coder's hash
  lists `raw.sha256`, `process-1.sha256` and `P2.cs.sha256`, the Part 3 output, the coder's report, and files
  rebuilt from the accepted `27c0088` records and the Part 3 output); and immediately before the first write,
  every file under `TestResults/feat-pr7-session-security/` was re-hashed and matched the candidate list exactly.
  The four notes are H39's.
- The two results, kept apart (H40):
  - Under the original criterion: `INVALID`.
    `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/process-1/facts.txt`, SHA-256
    `2444c157a13dc6280034e6fb77aaa9b364b57179915c6f6e257fb95f8e041f5f` (its :159 and :164).
  - Under the criterion the human approved on 2026-11-23, after the `27c0088` process-1, fixed in advance for
    this run: `VALID`, with exactly one counted command, all seven conditions holding for that command against
    `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/plan-1.sqlplan` (SHA-256
    `e90f4c8d8def490139650761ec17defa708a05e58499a014d28d74629b6fb2aa`), and an unambiguous match; condition 6's
    SHA-256 of the normalized SQL matched the required value
    `0d152cb0aac6065b09054230d9c1d61b87733a14a712bd828cc7651deb884270`.
    `TestResults/feat-pr7-session-security/dbr1/9f4e3a1/attempt-1/process-2/facts.txt`, SHA-256
    `efb080a2c38f77d055cbb6524dab8110e23451e400a8dc24bbb634863fb86373` (its :275, :278 and :291).
- The scope (H41): DBR-1's closure is renewed for the measured `SessionStateReader.ReadAsync` call only, with the
  reader at blob `1c351241bc176a2f4714d43a89d70b97d0216bdb`; EF Core 10.0.16 and Microsoft.Data.SqlClient 6.1.8,
  as resolved in `Envanex.IntegrationTests`; local SQL Server 2022 in Testcontainers at 16.0.4265.3, compatibility
  level 160; 10,000 synthetic users, 10,000 user-role rows, two roles and FULLSCAN statistics. The `27c0088`
  decisions and records above stay as they are. After the HTTP 429 error, the coder's end line is unknown.
- The rule (H42): if the reader, the EF Core version or the Microsoft.Data.SqlClient version changes, this
  measurement is not evidence for the new version, and if the single-command result is to be relied on for a new
  version, it is measured again. No package update opens an extra round by itself. By the same rule the `27c0088`
  measurement is not evidence for EF Core 10.0.16 or Microsoft.Data.SqlClient 6.1.8.
- The package graph (H43): for `tests/Envanex.IntegrationTests/Envanex.IntegrationTests.csproj` at `9f4e3a1`,
  `dotnet package list --project tests/Envanex.IntegrationTests/Envanex.IntegrationTests.csproj --include-transitive --no-restore`
  wrote `.git/dbr1-9f4e3a1-r2/graph-before.txt` on 2026-12-13, SHA-256
  `9221cde285f8efb5bd5036cf4b5f3ac7720a4c14f2ef9dafcb2bfa2d95ed00d7`: the project's whole package list, 9,191 bytes,
  in which a grep for the four packages that matter here printed four lines: Microsoft.Data.SqlClient 6.1.8,
  Microsoft.EntityFrameworkCore 10.0.16, Microsoft.EntityFrameworkCore.Relational 10.0.16 and
  Microsoft.EntityFrameworkCore.SqlServer 10.0.16. On 2026-12-14 the same command at the same HEAD wrote
  `graph-after.txt`, which `cmp` found equal to it, and two `project.assets.json` files still had their
  2026-12-13 SHA-256 (the main session's outputs, taken as given). The record holds for that project at that
  commit only. H27's record stays as it is.
- Phase 3's db-review (H43): under H22, it takes `process-1/facts.txt`, `process-2/facts.txt` and
  `plan-1.sqlplan` of this re-measurement, at the hashes above, as inputs, and assesses the change in the call's
  frequency itself; this re-measurement does not measure it either.
- The real environment (H44) is a scope limit of this closure, and no deploy condition is added for it. DBR-2
  stays open and UNVERIFIED, and these records, taken in a test container, do not answer it. #16 and the existing
  deploy controls stay as they are, and nothing here grants a deploy.

## ADR needed? (title, or "no")

Yes. The lockout decision puts the formal record in this, the session PR. Phase 5 creates the file with
its title only; the human writes it:
`docs/adr/0009-session-revalidation-and-the-demo-account-lifecycle.md`,
**"0009 — Session revalidation for the cookie and the circuit, and the demo account's lifecycle"**.

It must cover: why a custom `OnValidatePrincipal` and not `SecurityStampValidator` (AR-C1); the shared
verdict; `ValidatedAt` as the floored check start; the anchored latest verdict moment, the cap rules and
decision 4's bound with its exact wording (section Session bound); H17, the human's decision of 2026-11-13,
in full as recorded in the section Review response, re-review r8; the circuit provider's
one write point and its notification order (H2); G = 0 per path and per kind of failure (AR-K2, H9); a role
change needs a new sign-in, as H18 states it; how lockout, administrative lock (`LockoutEnd`), disable,
deletion and revoking open sessions differ (the lockout decision, R2 S4); demo identity by marker, disable by
deletion in one transaction, lockout off, unmarked accounts never adopted or deleted; deletion while serving
(H12 to H14); the accepted seeder-against-seeder race; the access-token limit as `Jwt:AccessTokenMinutes`; and
the relation to ADR 0008's public-password premise once OQ-1 is answered.

## Session bound

Binding for Phases 1 to 3 (H1; the pending-task rule H11). All instants are read from the host's
`TimeProvider`.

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
- A circuit state task that has not completed successfully when it is set grants nothing (H11): the provider
  publishes anonymous at once, with no run and no wait (Phase 3, B2). A principal is judged only from a
  task that is complete at its set, against its own `ValidatedAt` and `StartedAt`, so neither the latest
  verdict moment nor the cap can depend on when a task completes, and no task can grant access by
  completing later.

**The bound** (never loosened; no tolerance anywhere).

- Lemma. A validation instant that a Valid verdict produced is at or before any revocation its read did not
  see, unless that revocation was undone before the read observed the rows it changed (H18): it is
  `⌊t_c⌋ ≤ t_c ≤` the read, and a read that observes those rows at or after R's commit, while R is still in
  the store, sees R and cannot be Valid. Under locking READ COMMITTED, one statement reads its rows at
  different moments and, before reading a row that another transaction has modified, waits until that
  transaction completes, so an undo that commits after the read starts can be what the read observes; with
  `READ_COMMITTED_SNAPSHOT` on, the statement reads a snapshot of the data as it was at its start (phase 1
  db-review :308-309; Learn, SET TRANSACTION ISOLATION LEVEL).
- Cookie. A request that starts at or after `V + I` is due and is checked; while R is still in the store when
  each due request's read observes the rows R changed, `V ≤ R`, so no request that starts at or after `R + I`
  is served with the revoked principal, and a due request waits for its verdict at most until
  `min(t_c + δ, cap)`.
- Circuit. The anchor in force at R is at or before R; its check is due at `a + I`, and a Valid for it is
  applied only before `min(a + I + δ, cap)`. While R is still in the store, a later anchor comes only from a
  read before R, so it is also before R, and the chain ends at the first check whose read follows R. Unless R
  is undone before that read observes the rows R changed, the circuit is anonymous by `R + I + δ`, however
  many state sets come between, because each set anchors at its principal's V, which the cookie lemma also
  places at or before R.
- Cap. The cookie rejects every request at or after the cap without a read, and an in-flight check stops
  waiting at the earlier of its deadline and the cap. The circuit signs out at the cap without waiting for
  an in-flight check, and waits for the cap when no check falls before it. A Valid at or after the cap is
  never applied, on either path.
- Not covered: an issued access token stays valid until its `exp`, `iat + Jwt:AccessTokenMinutes`
  (15 in appsettings.json:19; the test factory pins 15, EnvanexWebApplicationFactory.cs:63; `ClockSkew` is
  zero, JwtAuthenticationExtensions.cs:121 at `87cad93`, H36; the guard checks only that the value is
  positive, JwtOptionsGuard.cs:30). A limit, not a revocation.

## Session policy

H9, recorded as decided directions; any later change is a separate human decision.

- G = 0. Every non-cancellation failure fails closed on both paths: transient, deadline and unexpected
  alike. Cancellation by the request (cookie) propagates; cancellation of a superseded or disposed run
  (circuit) is quiet. No tolerance in this PR.
- A role change, added or removed, needs a new sign-in: the cookie is rejected and the circuit signed out
  (`SecurityStampValidator` would refresh the roles instead, R2:202, :310). H18 states what the check compares
  and when the rule acts on each path.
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

H10, with H12 to H14. A demo-disable boot deletes the account while an older process may still serve (R2 D3,
T1 H9). Every request path that meets the deletion, from reading the code. One mechanism recurs, and it is
reading, UNVERIFIED (the tests below settle it): a request has one scoped `EnvanexIdentityDbContext`; the
credential check loads the user with a tracking query through the scoped `UserManager` (IdentityService.cs:50;
IdentityInfrastructureExtensions.cs:57-60), and `CookieSignInService` (Program.cs:56) and `RefreshTokenService`
share that context; `FindByIdAsync` is a `FindAsync` (advisor reading: UserStore.cs:264-270 at v10.0.0, not at the
10.0.16 that Envanex.Web ships since `a464ee3`, and not re-read, H47), which
Learn says returns a tracked entity "immediately without making a request to the database"; a failed update is
left Modified, and a later save in the same request sends it again (RefreshTokenService.cs:164-166 records
this hazard).

Isolation (G6). The rows below that speak of waiting assume `READ_COMMITTED_SNAPSHOT` off, the SQL Server
default (Learn), which the Testcontainers database uses and nothing in the repository changes. Where it is on,
as Azure SQL Database defaults (Learn) on the candidate roadmap :68 names (hosting is not decided), by reading
and UNVERIFIED:

- a serving read before the boot's commit does not wait and sees the account. The Session bound already covers
  that as a read before R's commit, and the form-door and token-issue rows apply to it as to any read before
  the deletion;
- a serving write still waits on the boot's row, because a transaction holds the exclusive lock on data it
  modifies until it completes, regardless of the isolation level (Learn, SET TRANSACTION ISOLATION LEVEL).
  When the boot commits, the write meets the account gone or changed: the credential-writes row's lost update,
  which H12's early return answers on the reset path;
- a serving write that commits before the boot writes the row meets the seeding-boot serving-write row.

No new 7c item: 7c's disable verification on the real host (Slicing rationale) runs on whatever isolation that
host uses.

Stop rule for every test below: if a door's outcome differs from the plan's expectation for any reason (a
500, an auth cookie or a refresh token where none is expected, or none where one is expected), the coder
stops and reports.

| Path | What happens when the user is deleted mid-request | Disposition | Verification |
|---|---|---|---|
| `POST /api/auth/login`, token issue | `ValidateCredentialsAsync` succeeds, then `IssueAsync` (LoginCommandHandler.cs:50) inserts a refresh-token row whose foreign key no longer resolves: an unhandled `DbUpdateException`, a 500 | Fixed in Phase 4: `IssueAsync` classifies the foreign-key failure as `AuthErrors.InvalidCredentials`, so the door answers 401 like a wrong password | `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`; `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail` (asserts Information 2004); M23 |
| `POST /login` (form), user deleted after the credential check | By the mechanism above (UNVERIFIED), `FindByIdAsync` (CookieSignInService.cs:68) returns the tracked user rather than null, the claims factory builds a principal from whatever its queries find at that moment, and the form sets the auth cookie. Its content depends on when the deletion lands. `V = S < R`, so the first due request rejects it | Accepted (H13); production behaviour unchanged. Data access rests on its own policy and on CanRead at every read (7b's invoker). A cookie without roles is only what the test's interleaving shows, not a general property. Phase 1 corrects the comment at CookieSignInService.cs:66-73 | `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldIssueACookieThatItsFirstDueRequestRejects` |
| The credential check's own writes | `AccessFailedAsync` (IdentityService.cs:75, wrong password) and `ResetAccessFailedCountAsync` (:90, right password with a non-zero count) update a row that may be gone or changed. By reading, Identity's store reports the lost update as `IdentityResult.Failed` with `ConcurrencyFailure` (UNVERIFIED). The wrong-password path reaches no later save and no `FindByIdAsync`, so it answers `InvalidCredentials` either way. The reset path, if the result were ignored, would continue with the stale update left Modified: the REST door's `IssueAsync` save would resend it, and the form door's `FindByIdAsync` would return the tracked user (both UNVERIFIED) | Fixed in Phase 4 (H12): when `ResetAccessFailedCountAsync` does not succeed, `IdentityService` returns `InvalidCredentials`, and neither door issues a token or a cookie. Nothing later in the request saves the context after that early return (reading, UNVERIFIED; the tests settle it). Two causes are tested apart: the user deleted, and the user present while a write from a scope of its own commits to the same row first. A later sign-in with no new conflict succeeds; nothing guarantees the failure happens only once in real use | `LoginApi_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldAnswer401WithTheInvalidCredentialsDetail`, `LoginForm_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldShowTheLoginErrorAndSetNoCookie`, `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs`; M28 |
| `POST /api/auth/refresh` | The join finds token and user (RefreshTokenService.cs:84-91), then the deletion cascades. The save holds the parent's `RowVersion` update (0 rows, `DbUpdateConcurrencyException`, handled at :157-170) and the child insert (a foreign-key failure, not handled). Which one EF Core reports is UNVERIFIED | Deferred to 7c, with the restart model and E2's retrying strategy, which changes this same save (R2:998-1016). The family is deleted with the user either way, so no access is extended; one request may answer 500 | 7c: a test whose test-only `SaveChangesInterceptor`, added through `ConfigureDbContext<EnvanexIdentityDbContext>` (UNVERIFIED API use), deletes the user just before the rotation's save, asserting 401 `InvalidRefreshToken`. Phase 5 records the known-gap row |
| `POST /api/auth/logout` | The family read finds nothing after the cascade, or its revocation save loses and retries (RefreshTokenService.cs:244-279) | No failure by reading, apart from a deadlock with the cascade, which answers 500 (H51) | Existing tests of the paths it takes: `AuthApiTests.Logout_WithAnUnknownToken_ShouldReturn204`, `RefreshTokenServiceTests.RevokeFamilyAsync_UnknownToken_ShouldReturnSuccess`, `RefreshTokenRevocationRetryTests.RevokeFamilyAsync_WhenTheFinalAttemptLosesToAWriterThatRevokedTheFamily_ShouldReturnSuccess` |
| Cookie validation, circuit revalidation | Reads only: the verdict is `UserMissing` | No failure | Phases 2 and 3 deletion cases |
| Bearer-authenticated endpoints | Read no user (C3.5) | No failure; the token lives to its `exp` | `DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime` |
| The seeding boot, a serving request waiting on it | The lifecycle transaction holds its row locks until commit; with `READ_COMMITTED_SNAPSHOT` off (the isolation paragraph above), a serving request on those rows waits, then sees the account gone. With it on, a serving read does not wait and sees the account until the commit; a serving write still waits, then meets the credential-writes row's lost update | No failure by reading, apart from a deadlock (H51) | — |
| The seeding boot, a serving write landing first | The read phase is outside the transaction. A serving write committed between it and the lifecycle write changes the account's `ConcurrencyStamp`: a wrong-password `AccessFailedAsync` against the public demo email (IdentityService.cs:75; appsettings.json:25) or `ResetAccessFailedCountAsync` (:90). The boot's `DeleteAsync` or update of the entity it read then reports `ConcurrencyFailure` (advisor reading: UserStore.cs:212-230 and :238-254 at v10.0.0 catch `DbUpdateConcurrencyException`; UNVERIFIED; read at v10.0.0, not at the 10.0.16 that Envanex.Web ships since `a464ee3`, and not re-read, H47): `DemoAccount.DeleteFailed`, `LockoutUpdateFailed` or `AddToRoleFailed` | H14: a test and a record. The boot fails as a whole (IdentitySeedingExtensions.cs:23-27) and its transaction rolls back every write; the next boot completes only if no new conflict occurs. The window's size is not used as a reason. A failed disable boot can leave the demo account usable: Phase 5 records it as a known gap, and 7c's verification of a successful disable covers it (Slicing rationale). No deploy gate is loosened | `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot` |

## Conditions carried from review

| Condition | Applied in 7a | Carried by |
|---|---|---|
| CanRead is checked on every read | 7a adds no operation. It keeps the state a check reads current within the bound (Phases 2, 3) | 7b: the invoker evaluates `CanRead` on every call; tests anonymous, no role, after revalidation (framework). Input from B10: a security decision reads the provider's current state (`GetAuthenticationStateAsync`), never a delivered snapshot such as a cascaded task or a value kept from a notification |
| Time bound across a reconnect and a new circuit | Phase 3 anchors every generation at its principal's `ValidatedAt`; the latest verdict moment is fixed; repeated-set, reconnect, new-circuit and bound tests. Phase 2: `/_blazor` requests pass the validator | 7b: the live tests named in the Slicing rationale |
| A late validation result is handled safely | Phase 3: B4's generation compare, reached by `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` and observed through Information 3204 (H15); B4's disposal check, reached by `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` and observed through 3205; the in-lock time check under the one write point; a superseded run's Valid reaching B4 is listed as unreached, with its reason. Phase 1: an abandoned read owns its scope and sources and is read-only | 7b: out-of-order `LoadData` results |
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
2. OQ-3's values are decided (H17, the human's decision of 2026-11-13 that H16 called for before Phase 1's
   coder turn); Phase 1 ships them. Phase 3 needs no decision gate: OQ-13 is decided (H11).
3. Phase 1: coder, human commit, code-reviewer, human commits the review, db-reviewer (phase 1), human
   commits it, tester. Then mutation step S1.
4. Phase 2, the same cycle with db-reviewer (phase 2). Then S2.
5. Phase 3, the same cycle with db-reviewer (phase 3). Then S3. Since the section Revision after Phase 3 (H47):
   once the plan review approves that revision, one coder round makes the Phase 3 code review's R1, with its
   option (a), and the fake-clock fix (Phase 3, Tests to add and the evidence standard); then, in this order, the
   code re-review; Phase 3's db-review, with the inputs H43 names; the tester, whose `/gate` runs on a HEAD that
   contains `a464ee3`; and S3, whose Observed cells stay `pending` until the revision H21 names. H48 changes two of
   these steps: the coder round follows the answer to r19 without another plan review, and Phase 3's db-review runs
   beside the code re-review, on the same commit.
6. Phase 4, the same cycle with db-reviewer (phase 4). Then S4.
7. Phase 5 (docs only, a separate docs commit), applied from this plan without a coder turn; step 8's
   whole-branch review and tester cover it (H50).
8. Explainer, after Phase 5's commit (H50), the human writes ADR 0009, then the PR-end sequence: the
   whole-branch code-reviewer with
   `Range:` from `1286ea1`; `/security-review` (not skipped: `src/` changes); the human commits the review
   files; tester; the three-run median of roadmap :207 (H29); `/gate`; the human's PR-end DB check (section
   DB review); `/pr`. The PR body states that the branch carries `chore/pr7-research`'s research, notes, plan
   and review commits to `main`.

Suggested commit subjects (the human commits):
- Phase 1: `feat(auth): add the shared session verdict and stamp session times at sign-in`
- Phase 2: `feat(auth): revalidate the cookie session on an interval with a deadline`
- Phase 3: `feat(auth): revalidate circuits through one write point on an anchored clock`
- Phase 4: `feat(auth): mark the demo account, disable it by deletion in one transaction, never lock it`
- Phase 5: `docs(roadmap): record the PR 7 split and the state of its blockers`

Every test phase needs Docker running (Testcontainers). Every full `dotnet test` records the
`Envanex.IntegrationTests.dll` summary time, roadmap :207's metric. This PR adds about 145 test methods to
`Envanex.IntegrationTests`, about 185 cases with theories, most of them on one shared session host. The
median is likely to reach 1 m; when a `/gate` record shows it, :207's follow-up applies. H29 places the
three-run median in step 8, right before `/gate`; it is not measured before then, and any further work it
calls for needs the human's own approval.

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
- `src/Envanex.Web/Authentication/EnvanexSessionOptions.cs` — created. Its code defaults equal the values
  appsettings.json ships, which are H17's (G7).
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
  comparer. The comment at :66-73 is corrected to what the code does (H13): `FindByIdAsync` may be answered
  from the request's tracked entity rather than the database (UNVERIFIED), so a deletion after the credential
  check can still yield a cookie, whose content depends on when the deletion lands; the session check rejects
  it at its first due request. The null branch stays.
- `src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs` — modified. Next to
  `CookieSecurePolicyResolver.Resolve` (:38-39): bind once,
  `var sessionOptions = configuration.GetSection(EnvanexSessionOptions.SectionName).Get<EnvanexSessionOptions>() ?? new EnvanexSessionOptions();`,
  then `EnvanexSessionOptionsGuard.ThrowIfInvalid(sessionOptions);`, then register that instance and no
  second binding: `services.AddSingleton(Options.Create(sessionOptions));` and
  `services.AddSingleton<SessionVerdictService>();`. The instance the guard checked is the one
  `IOptions<EnvanexSessionOptions>` serves and the one Phase 2's `ExpireTimeSpan` reads (F11).
- `src/Envanex.Web/appsettings.json` — modified. Adds
  `"Auth": { "Session": { "RevalidationInterval": "00:15:00", "ValidationDeadline": "00:00:15", "IdleTimeout": "08:00:00", "AbsoluteLifetime": "12:00:00" } }`,
  H17's values.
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
    // The initializers equal appsettings.json's values, which are H17's.
    public const string SectionName = "Auth:Session";
    public TimeSpan RevalidationInterval { get; set; } = TimeSpan.FromMinutes(15);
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
    // cancellationToken itself is cancelled. A fault in the check itself, such as a log record that
    // cannot be written, leaves as its own exception; all else is a verdict (H56).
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
  when the read ends, even after the wait has ended. The reader gets the linked token, and EF Core passes it
  down to SqlClient (Learn, EF Core "Asynchronous Programming": "EF Core passes cancellation tokens down to the
  underlying database provider in use (e.g. Microsoft.Data.SqlClient). These tokens may or may not be
  honored - consult your database provider's documentation"), so the real store is asked to abandon its operation at
  `ApplyBefore`, whether the read is still opening its connection or already running its command (Learn,
  Microsoft.Data.SqlClient `SqlConnection.OpenAsync(CancellationToken)`: "The cancellation token can be used to
  request that the operation be abandoned before the connection timeout elapses"; and
  `SqlCommand.ExecuteReaderAsync(CancellationToken)`: "The cancellation token can be used to request that the
  operation be abandoned before the command timeout elapses"). The EF Core sentence names no call, so that the
  request also reaches a read still opening its connection rests on reading that sentence as covering the
  connection open, which is UNVERIFIED (r11, O1): EF Core's relational connection source at the version the
  repository pins settles whether the query's token reaches `SqlConnection.OpenAsync`. Whether and when the operation then ends is
  UNVERIFIED (Learn, SqlClient "Asynchronous programming": "Cancellation is best effort. The operation might
  finish before cancellation takes effect, and the observed exception depends on where cancellation occurs"):
  reading Microsoft.Data.SqlClient's cancellation path at the resolved version (6.1.6 when T1 was written,
  T1:234; at `9f4e3a1`, `Envanex.IntegrationTests` resolves 6.1.8, a record that holds for that project at that
  commit only, H43 and section DB review), or observing
  on the target a real-store read blocked past its deadline (`sys.dm_exec_requests`), settles it. Nothing in
  the design depends on it: the check stops waiting at `ApplyBefore` (C7), and a read the check no longer
  waits for owns its scope and sources (above). For the same reasons, nothing in it depends on whether the token
  reaches a read still opening its connection. Argued, not tested: a fault of a read the check stopped
  waiting for is observed by one continuation that reads `Task.Exception`; a test would depend on
  garbage-collection timing.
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
- **C11.** Once the read's outcome is classified, the check consults no token: it writes 3003 when C9
  applies, then returns. A test that observes 3003 therefore knows the check's outcome is fixed (H15; code
  review checks the rule).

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
  - `AppSettings_SessionSection_ShouldShipTheDecidedValues` (r9, O1: the binding of the shipped
    appsettings.json equals, as literals written in the test, `RevalidationInterval` 15 min,
    `ValidationDeadline` 15 s, `IdleTimeout` 8 h and `AbsoluteLifetime` 12 h, as JwtAppSettingsTests.cs:38-54
    asserts the shipped JWT lifetimes. These are H17's values. Any change to the four values in
    appsettings.json fails this test; H17 records that "Any later loosening of these values is a separate
    human decision based on measurement" (r10, R2))
  - `Host_WithAnInvalidSessionSetting_ShouldNotStart` (G7, J6: override `Auth:Session:ValidationDeadline`
    with `SessionSettingPins.RevalidationInterval`, the pinned interval, so the deadline is not shorter than
    the interval whatever the pinned values are (H17's today); an `InvalidOperationException` naming that key
    is in the exception chain, as in DemoAccountSeederTests.cs:167-194)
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
    `SnapshotAndHold`; after the call, advance ten seconds, then release; `ValidatedAt` is the floored start;
    in `finally` the clock advances to the next whole second)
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
    second; via `ReadAuthTicket`; in `finally` the clock advances to the next whole second). That the instant
    is captured before the credential check is a code property of `CookieSignInService` (its first
    statement), checked at code review: no clock in the credential path moves, so no test can tell the two
    orders apart.

Fixture signatures. Test-only. `src/` gains one test-facing member in this plan, `CurrentRun` (Phase 3,
B12, justified there), and no other seam.

```csharp
internal static class SessionSettingPins
{
    // The shipped values, H17's, as appsettings.json holds them. The guard test reads
    // RevalidationInterval (J6).
    public const string RevalidationInterval = "00:15:00";
    public const string ValidationDeadline = "00:00:15";
    public const string IdleTimeout = "08:00:00";
    public const string AbsoluteLifetime = "12:00:00";

    // UseSetting for the four Auth:Session keys at these values.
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
    public Task ResetAsync();                              // in this order: TimeProvider.Disarm, Reader.ResetAsync, Logs.Clear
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

    public void Disarm();                                  // releases any read already blocked, then clears every armed action and stops recording
}

internal sealed class BlockedClockRead
{
    public Task Entered { get; }                           // a thread holding the lock is blocked in the read
    public int ReadingThreadId { get; }
    public void Release();                                 // idempotent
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
    public Task<CapturedLog> WaitForAsync(int eventId, Guid userId);   // completes when a matching record exists; real-time timeout of 10 s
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
`RunContinuationsAsynchronously`, so a release never runs the code under test inside the release call.

Rules for classes on the shared session host: `InitializeAsync` calls `await host.ResetAsync()`; each
class ensures its own users and roles under emails unique to it (other classes' `ResetIdentityAsync`
deletes them); each lockout case uses a user of its own (Identity stamps lockouts on the system clock,
IdentitySeeder.cs:139-141, for 15 real minutes); every provider scope a test creates is disposed by that
test, and from Phase 3 on the runs started on it are awaited after that disposal (the run-await rule below);
every instant comes from `host.Clock.GetUtcNow()` and every span from
`host.Options` or the host's `IOptions<JwtOptions>`; assertions on reads filter on the test's own user
(`host.Reader.For(userId)`); the clock only moves forward, by whole seconds unless a case says otherwise,
because session claims are whole-second times, and a case that leaves it at a fractional second advances it
to the next whole second in `finally`. Bearer lifetime validation may read the system clock rather than the
host's `TimeProvider` (UNVERIFIED), so no session-host test uses an access token after advancing the clock.

The session-host request rule (N1, Y1). From Phase 3 on, a request that renders a component with a signed-in
principal sets the provider's state, and that starts a run on its host's fake clock (B2). So on the shared
session host, and on any host derived from its factory, no request accepted with a signed-in principal renders
a component: every such request goes to `GET /favicon.png`. That path renders no component and passes the
cookie validator, because `UseAuthentication` runs before `MapStaticAssets` (Program.cs:186, :193) and the
scheme selector sends every path outside `/api` to the cookie scheme (JwtAuthenticationExtensions.cs:71-74 at
`87cad93`, H36); a renewal reaches its response, because Learn's `CookieValidatePrincipalContext.ShouldRenew`
reads "If true, the cookie will be renewed"; and `favicon.png` is in `wwwroot`, which the Testing host serves
(AnonymousExemptionTests.cs:159-166) (Z1). Clearing on that path is shown by Phase 2's
`StaticAssetRequest_WithARevokedSessionPastTheInterval_ShouldServeTheAssetAndClearTheCookie`. On that path,
acceptance is asserted by a renewing `Set-Cookie` on a due request, and by a 200 with no clearing `Set-Cookie`
and no Information 3101 for the user on a request that is not due (Z2); a rejection, by a clearing
`Set-Cookie` and 3101. A request that is rejected may still go to a page, because an anonymous state starts no
run. The sign-in needs no change: `CookieAuthHelper`'s client follows no redirect (CookieAuthHelper.cs:54), and
the sign-in's POST renders `/login` with the anonymous principal, because the client holds no auth cookie when
it posts (Login.razor:54-77, CookieAuthHelper.cs:138), so B2 starts no run (Z3). The two cases that must render
a page for an accepted principal, Phase 2's re-execution cases, each run instead on a session host of their own
(`SessionTestHost.StartAsync`, disposed at the case's end), whose clock nothing advances after the render. Why
the rule is needed, by advisor reading of the TestHost source at v10.0.0, not a record, UNVERIFIED:
HttpContextBuilder.cs:129-141 hands the response to the client and completes its body (`CompleteResponseAsync`)
before `DisposeContext` disposes the request's scope, so the scope's disposal, which disposes the provider and
so cancels the page's run (B7), can lag behind the client's call, with no bound on the lag. The shared host's
clock only moves forward, so an advance in the same test or in any later one could fire such a run, and the run
would reach a later test in two ways: through per-user records, since it reads the store and logs for its own
user, which a later test counts when it uses the same user; and through the clock trigger, since
`AdvanceOnNextRead` is taken by the next `GetUtcNow` call from any thread. For runs that a page starts, the rule
and the re-execution cases' own hosts remove the dependency on that order instead of settling it: no page
starts a run on the shared session host or a host derived from its factory, and a re-execution case's page run
sits on a clock that is never advanced again (Y1). Runs that a test starts directly, by setting a state on a
provider it resolves, are covered by the run-await rule below: none outlives its case. So no run that an
earlier test leaves behind, of either kind, is alive on the shared session host when a later test advances its
clock or arms `AdvanceOnNextRead`.

The run-await rule (Y1). From Phase 3 on, a test that sets a state on a provider it resolves from a scope
captures the task of every run that one of its sets starts: right after the set returns, on the thread that
made the set (`CurrentRun`, B11's first way), whether that is the test thread, a `TestThread` or a subscriber,
which records it for the test. That read follows B11's read rule (r6, R1): no other write's store can land
between the set's store and the read. The late-invalid case's setter thread meets it while run A may still be
discarding, because a verdict that B4 discards stores nothing. A set after whose store another write's store
may still land cannot capture its run that way (B11's limit), so such a set uses a state that starts no run. In
its `finally`, after releasing what the evidence standard names and disposing the provider's scope, the test
awaits every captured task within the real-time bound. The disposal cancels the current run's source, and every
superseded run's source was cancelled by the write that superseded it (B7, B8), so every run ends, through its
token (B5), by a discard (B4) or by its own sign-out, and its task completes only after the run's `finally`
(B8). The await is needed because a step of a cancelled run can still come after the disposal, by the plan's
own text, and is not bounded in time: a run whose B4 applied a `Valid` just before the disposal reads the clock
once more, outside the lock, to compute its next wait (B3). B4 applies that `Valid` in the read's continuation,
which need not run inside the test's own call, since the reader control releases reads through
`RunContinuationsAsynchronously` and the real store's I/O is asynchronous, so this step can run after the
disposal. That the continuation runs on another thread than the test's is UNVERIFIED: the
xUnit 2.9.3 runner may post it to a synchronization context of its own; reading xUnit 2.9.3's test invoker and
assembly runner, or recording `Thread.CurrentThread.IsThreadPoolThread` and the thread's id in the sign-out
setup's first run, settles it (r7, O3). If that context had a single worker, a run blocked at B4's lock or in a
blocked subscriber would also hold up the test's own continuations, so the real-time bounds could not fire (the
review's reading, UNVERIFIED); a case that hangs past its bounds is a stop-and-report for the coder. A second
step may come after the disposal as well: a run whose due-time wait completed just before the disposal, but
whose continuation had not yet run, makes `CheckAsync`'s clock reads (C2, C5) and invokes the reader with its
cancelled token, which the reader control records as a call for the run's user, before C7's rule (1) ends it.
That step exists only if the run's continuation after a completed due-time wait does not run inside the
`Clock.Advance` call that completed the wait, which is UNVERIFIED: reading
`Task.Delay(TimeSpan, TimeProvider, CancellationToken)` and `FakeTimeProvider.Advance` at the pinned versions
settles it (r6, O3). The rule rests on the first step and does not depend on the second. After the await,
neither step can happen, so a run that a test starts reaches no later test, neither through per-user records
nor through `AdvanceOnNextRead`. The rule binds every case on the shared session host that sets a state on a
provider: `CircuitSessionRevalidationTests`, `CircuitStateWriteTests` and
`DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck`.

The registration rule (Y1; H47, section Revision after Phase 3). A case that, after a write whose next wait is
registered outside the test's own call, makes advances of which one is meant to bring that next wait due first
observes that the registration of that wait has completed, and makes none of those advances before. A case whose
advances after such a write all stop before that wait's instant, and that checks there that nothing fell due, is
outside the rule. Such a write is a
verdict that B4 applies as a `Valid`: the run then reads the clock outside the lock and registers its next wait
(B3), on the thread that applied the verdict, with no await between B4's in-lock read and that registration
(RevalidatingIdentityAuthenticationStateProvider.cs:211, :466-471, :441-453, :500-504 at `9f4e3a1`), so outside
any call the test makes. The run's first wait does not count: a run runs inline up to its first await (:310), and
`WaitUntilAsync` calls `Task.Delay` before that await (:453, :504), so the first wait is registered inside the
set call that starts the run, whichever thread makes it; that `Task.Delay` creates its timer through the
`TimeProvider` before it returns is a reading of the runtime's source (section Review response, re-review r19), on
which every case that advances to a first wait already relies.
A deadline timer does not count either: a check registers it, with the same
read-then-register order, before invoking its reader (C5; SessionVerdictService.cs:127-151 at `9f4e3a1`), so
before the reader control records the call that a case awaits before it advances to a deadline. The rule binds
the classes that the run-await rule binds; its observation point, the cases it applies to and its verification
are in Phase 3's evidence standard. Three behaviours stay apart: (i) the registration of the relevant next wait,
which the observation shows; (ii) a due timer's callback running inside the `Clock.Advance` call that makes it
due, the Phase 3 code review's F7 assumption, taken up on its own: a source reading finds it true except while
the fake clock's wake loop is already running (section Review response, re-review r19); (iii) the run's
continuation after
its `Task.Delay` completes, which the run-await rule covers. F7's assumption is not the same question as the
second step's UNVERIFIED condition above, but a part of it: if (ii) fails, the continuation cannot run inside the
`Clock.Advance` call, so the second step becomes possible, but it happens only where a due-time wait completed
just before the disposal and its continuation had not yet run then; if (ii) holds, whether the continuation runs
there still
depends on how the completed delay schedules it (the synchronization-context question above). The rule leaves
the cause of the timeout that the stamp case raised once during the servicing unknown.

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
   bare-500 path (R2 S1). One case stays outside it: a fault in the check itself, such as a log record that
   cannot be written, fails the request and its error page alike (H54, H57).
7. Failure policy, this path (G = 0): transient, deadline and unexpected failures of the store all reject; a
   fault in the check itself fails the request (H54); cancellation by the request propagates. Access is lost
   early, never late (R2 S2 table, row 1).

Read guarantee (H8). A pass whose cookie is not due reads nothing; a pass whose cookie is due reads the
store once. Nothing coordinates passes. N requests in flight with one due cookie read N times; each renews
its own response, and the browser keeps the last `Set-Cookie`. A request re-executed by the status-code
pages (Program.cs:171, `createScopeForStatusCodePages: true`) or by the exception handler (Program.cs:152,
`createScopeForErrors: true`) makes one more pass in a new scope with the same request cookie, so it reads
once per pass: two reads for one re-execution, three for a status-code re-execution that throws. These
re-execution counts are by reading (a new scope resolves a new authentication handler); the two re-execution
tests settle the two-read counts, and if either observes another count, the coder stops and reports. Both are
green in Phase 2's /gate record (H28). They assert read counts only (CookieSessionRevalidationTests.cs:616,
:633): no assertion observes which handler serves a pass, so that mechanism stays UNVERIFIED, and the
framework's source at the resolved version settles it. The three reads for a status-code re-execution that
throws stay UNVERIFIED: no case combines a status-code re-execution with a throw. The phase 2 db-review reads
the green cases as settling the mechanism too (its :348-349 and :498); this plan keeps the narrower reading
(H30).

### Tests to add

Keep-alive (J7), used by the three cap tests below. `I`, `T` (`IdleTimeout`), `L` and `δ` come from
`host.Options`; `S` is the sign-in instant, a whole second, and the cap is `S + L`. A keep-alive is a series of
requests after the sign-in, each due and each finding the cookie alive: every gap is at least `I` and at most
`T - 1 s`, one second inside the idle expiry. To end with a last renewal at `S + D`, it sends `n = ⌊D / I⌋`
requests whose gaps differ by at most one second and sum to `D`; every gap is then at least `I`. It exists when
`n >= 1` and `⌈D / n⌉ <= T - 1 s`, which holds whenever `D >= I` and `T > 2I`. Both claims assume that `I`,
`T` and `L` are whole seconds, so that `D` and every gap are (X1). Every keep-alive request goes to
`GET /favicon.png` (Phase 1, the session-host request rule, N1); each is due, reads the store once and is
asserted by its renewing `Set-Cookie`, so a keep-alive makes `n` reads for the user and the next read is call
`n + 1`. Each cap test states its `D` and its condition, computed from `host.Options`. H17's values meet every
condition, and each cap test's example below is computed from them; if later values do not, the coder stops
and reports instead of inventing a schedule. With H17's values the three cap tests send 47, 46 and 46
keep-alive requests, where an interval of 30 minutes gave 23, 22 and 22; what that adds to the run time is not
measured.

`CookieSessionRevalidationTests` (shared session host; sign-in through the real form via
`CookieAuthHelper.SignInAsync(host.Factory, ...)` unless a case says otherwise; "past the interval" is
`host.Options.RevalidationInterval + 1 s`):

- `CookieOptions_ShouldUseTheHostsTimeProvider` (F4: `IOptionsMonitor<CookieAuthenticationOptions>.Get(Cookie).TimeProvider`
  is reference-equal to the host's registered `TimeProvider`)
- `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie` (Y1: its requests go to
  `GET /favicon.png`, with the class's user, on the shared host)
- `Cookie_OnceDue_ShouldReadOnceAndRenewWithTheCheckStartAsValidatedAt` (via `ReadAuthTicket`: `StartedAt`
  unchanged, `ValidatedAt` the floored check start; the renewed `IssuedUtc` is the renewing request's instant,
  and the renewed `ExpiresUtc` is that instant plus `IdleTimeout`, so behaviour 4's renewal and Session
  policy's `ExpiresUtc = now + IdleTimeout` are tested, not only argued (H26; Phase 2 code review, P3). Y1:
  `GET /favicon.png`, with the class's user, on the shared host)
- `Cookie_AfterARevocation_ShouldRedirectToLoginAndClearTheCookieAtTheNextDueRequest` (Theory: stamp change;
  role removal, asserting first that the stamp did not move; role addition; deletion. Asserts Information
  3101)
- `Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid` (the lockout decision: five wrong
  `POST /api/auth/login` from another client, on a user of its own. Y1: its cookie request goes to
  `GET /favicon.png`, on the shared host)
- `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` (F5, J7: a keep-alive with
  `D = L - I + 1 s`, so its last renewal is at `cap - I + 1 s` and the cookie is next due at `cap + 1 s`; with
  H17's values 47 requests, 46 gaps of 15 min and one of 15 min 1 s, the last at `S + 705 min 1 s`. Then a
  request at `cap - 1 s` is accepted without a read, and a request at the cap, not due, is rejected without a
  read: only the per-request local check can tell them apart. Both go to `GET /favicon.png` (N1): the first
  answers 200 with no clearing `Set-Cookie` and no 3101, the second shows a clearing `Set-Cookie` and
  Information 3101. Condition: the keep-alive's, and `I >= 3 s`, so that `cap - 1 s` falls after the last
  renewal; OQ-3's conditions give it together with the guard's `ValidationDeadline < RevalidationInterval`,
  since `I > δ >= 2 s` (X3))
- `Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored` (the sign-in's auth cookie value is replayed with
  `CreateClientWithAuthCookie`: a control request with it at `S + T - 1 s` to `GET /favicon.png` is accepted,
  is due, reads once and renews; the same value at `S + T + 1 s` to a page answers 302 to `/login`, with no
  read and no 3101, so the idle expiry is what turns it away. Condition: `T >= I + 1 s`, which the keep-alive's
  `T > 2I` implies (H26; Phase 2 code review, P2))
- `Cookie_WhenTheStoreHangs_ShouldBeRejectedAtTheDeadline` (deadline item: non-cooperative read, request in
  flight, `Clock.Advance(ValidationDeadline)`, then 302, the cookie cleared, Warning 3001)
- `Cookie_WhenTheCheckIsDue_ShouldHandTheStoreATokenCancelledAtTheDeadline` (token item)
- `Cookie_WhenTheStoreThrows_ShouldRejectTheSessionAndStillServeTheErrorPage` (302 on a page, the cookie
  cleared, Error 3002; then `GET /Error` from `CreateClientWithAuthCookie` with the old due cookie and the
  store still throwing answers 200)
- `Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession` (F6: reader in
  `Hang(observeToken: true)`; the client cancels; the recorded token is cancelled; no 3101 and no 3002 for the
  user. That TestServer raises `RequestAborted` on a client cancellation is UNVERIFIED; if it does not, the
  coder reports, and only this case's path, from a client cancellation to `RequestAborted`, is recorded as
  unreached by tests; the next case reaches behaviour 6 at the validator either way. No fixture signals that an
  aborted request's pipeline has finished, so the absences are checked once the read has ended. When both waits
  are registered at the cancellation, the check's callback runs first: Learn's `CancellationTokenSource.Cancel`
  runs callbacks synchronously in LIFO order, and the check registers its wait on the read token after the
  fixture's. The case then catches a regression that rejects or reports the abort synchronously only if the
  check's continuation runs inline through the validator, which is UNVERIFIED. The case cannot show behaviour
  6's propagation at the validator, since a regression that swallows the request's `OperationCanceledException`
  and accepts the principal logs nothing; the next case shows it (H24; Phase 2 code review, P1))
- `CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal`
  (H24: on the shared session host and with no HTTP request. A scope from
  `host.Factory.Services.CreateScope()`, disposed by the test, as CookieSessionRevalidationTests.cs:1127 and
  SessionVerdictServiceTests.cs:806 use one (r15, O6); a due principal from `SessionPrincipalFactory` for a
  user of the class, with `StartedAt = ValidatedAt = now - I` in whole seconds (the case needs I < L, so that
  the due principal is before its cap (r15, O5): EnvanexSessionOptionsGuard (Phase 1, Signatures) allows
  I = T = L, and H17's values meet the condition, the cap falling 11 h 45 min after now at the pinned values
  (SessionSettingPins.cs:17, :23; code re-review r1, O2). By that review's reading, a violation fails the case
  at the real-time bound of its wait for the user's read (CookieSessionRevalidationTests.cs:491) and never
  passes it falsely; no guard is added, as neither r15 nor the first code review (its O4) asks one); a
  `DefaultHttpContext` whose `RequestServices` is the scope's `ServiceProvider` and whose
  `RequestAborted` is a token the test cancels; and a `CookieValidatePrincipalContext` built, through the
  constructor Learn documents, from that context, the real cookie scheme from the host's
  `IAuthenticationSchemeProvider`, the scheme's options from
  `IOptionsMonitor<CookieAuthenticationOptions>.Get(EnvanexAuthenticationSchemes.Cookie)`, as
  `CookieOptions_ShouldUseTheHostsTimeProvider` reads them, and a ticket for the principal. The event is the
  real scheme's `ValidatePrincipal`, called on those options' `Events` as the cookie handler calls it (Learn,
  `CookieAuthenticationOptions.Events`: "The handler calls methods on the provider"). The wiring, read at HEAD:
  the `AddCookie` callback for `EnvanexAuthenticationSchemes.Cookie` (JwtAuthenticationExtensions.cs:76) sets
  `cookie.Events = EnvanexAuthenticationEvents.Cookie` (:101) and no `EventsType` (:76-102), so the scheme's
  events are that property's instance (Learn, `AuthenticationSchemeOptions.EventsType`: "If set, will be used
  as the service type to get the Events instance instead of the property"); its `OnValidatePrincipal` is
  `ValidateCookiePrincipalAsync` (EnvanexAuthenticationEvents.cs:56-60, :59), which resolves
  `SessionCookieValidator` from `context.HttpContext.RequestServices` and returns its `ValidatePrincipalAsync`
  (:83-84). The test reaches that object as the `Events` of those options, resolved from
  `host.Factory.Services`, so no fixture member is new. The reader for that user is in
  `Hang(observeToken: true)`; the test starts the event's task, awaits that user's read with
  `WaitForCallAsync(1)`, and only then cancels the token. The task is awaited under its own real-time bound,
  `WaitAsync(RealTimeBound)`, and a `TimeoutException` from that bound fails the case. Checked only after the
  task has completed: the task ended with an exception assignable to `OperationCanceledException`, checked for
  null first, as the code review's R2 asks of the HTTP case; the read's recorded token is cancelled; there is
  no Information 3101 and no Error 3002 for the user; and the context's principal was not rejected:
  `context.Principal`, kept as soon as the context is built, is the same object after the task
  (`ShouldBeSameAs`), and `ShouldRenew` is still false. These checks test the final state of the direct call;
  the handler's behaviour on the HTTP side stays UNVERIFIED (H34). The checks follow the validator's
  own task, so whatever this path logs has been logged by then; the case adds behaviour 6's propagation at the
  validator, and the HTTP case still shows that a client cancellation reaches `RequestAborted` and the read's
  token. The context premise, read at HEAD: on this path `ValidateCookiePrincipalAsync` uses
  `context.HttpContext.RequestServices` (EnvanexAuthenticationEvents.cs:84), and the validator uses
  `context.Principal` (SessionCookieValidator.cs:53) and `context.HttpContext.RequestAborted` (:79) and no
  other member of the context, because `CheckAsync` rethrows the request's cancellation
  (SessionVerdictService.cs:165-170), so :83-101 and `RejectAsync` (:107-116) are not reached. A
  `DefaultHttpContext` supplies `RequestServices` and `RequestAborted`, both settable (Learn), and the ticket
  supplies `Principal`; `scope.ServiceProvider` resolves the singleton validator
  (JwtAuthenticationExtensions.cs:49), whose verdict service reads in a scope of its own
  (SessionVerdictService.cs:252-253) through the host's controllable reader (SessionTestHost.cs:84-87))
- `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce` (one client and its cookie
  container: the first due request renews, the next requests carry the renewed cookie. Y1: `GET /favicon.png`,
  with the class's user, on the shared host)
- `Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore` (H8: four clients from
  `CreateClientWithAuthCookie` with one due cookie; `SnapshotAndHold`; `WaitForCallAsync(4)` proves four
  reads in flight; release; four 200s, each renewing. Y1: `GET /favicon.png`, with the class's user, on the
  shared host)
- `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass` (H8: one due
  request to an unmatched page path answers 404 with the not-found page; two reads. Y1: the re-executed page
  renders for an accepted principal, so this case runs on a session host of its own, started with
  `SessionTestHost.StartAsync` and disposed at the case's end, with the class's user; nothing advances that
  host's clock after the render)
- `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass` (H8: one due
  request to `/session-test/throw` answers 500 with `/Error`'s body; two reads. Y1: `/Error` renders for an
  accepted principal, so this case runs on a session host of its own, as the case above does)
- `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater`
  (H1, change 2: a due request at a whole-second `t0`; `SnapshotAndHold`; after the call, advance 1 s and
  change the stamp; advance to `t0 + ValidationDeadline - 1 s`; release. The renewed ticket's `ValidatedAt` is
  `t0`. A request at `t0 + I - 1 s` is accepted without a read; a request at `t0 + I` reads and is rejected.
  The requests at `t0` and `t0 + I - 1 s` go to `GET /favicon.png` (N1): the first renews, and the second
  answers 200 with no clearing `Set-Cookie` and no 3101)
- `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject` (J7: `k` whole seconds with
  `0 < k < ValidationDeadline`; a keep-alive with `D = L - I - k`, so its last renewal is at `cap - k - I` and
  the request at `cap - k` is due and finds the cookie alive; with H17's values and `k = 5 s`, 46 requests
  with gaps of 15 min 19 s or 15 min 20 s, the last at `S + 704 min 55 s`. Then the due request is sent at
  `cap - k`, with a non-cooperative read; the test awaits that request's own read, `WaitForCallAsync(n + 1)`,
  the call after the keep-alive's `n` reads (N1), and only then advances the clock to the cap; the request
  answers 302 with `LifetimeExceeded`, and that read's token is cancelled. Condition: the keep-alive's, and
  `ValidationDeadline >= 2 s`, so that such a `k` exists)
- `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` (H1, J7: the span test's keep-alive,
  condition and due request at `cap - k`; `SnapshotAndHold` with a valid state; the test awaits the due
  request's own read, `WaitForCallAsync(n + 1)`, and only then arms `host.TimeProvider.AdvanceOnNextRead` to
  the cap (N1), so that the advance cannot fall on the validator's first clock read (behaviour 1); release; the
  request answers 302 with `LifetimeExceeded`. The evidence that the branch under test ran rests on that read:
  no Warning 3001 for the user, so the check that made read `n + 1` decided `Valid`, and the validator's
  application-time read refused it. That read is the first clock read after the arming among the reads the plan
  accounts for: the request makes none between its check's read and that one (C8), no page-started run exists
  on the shared host (the session-host request rule), and no run that a test started outlives its case (the
  run-await rule) (Y1). Any other reader of the host's clock in that window, which the plan does not expect,
  could not make the case pass without the branch under test: before the release, an advance it took would fire
  the check's deadline and log Warning 3001; after the release, the validator's read would still see the cap)
- `Cookie_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldRejectTheSessionWithDeadlineExceeded` (H23: the
  sign-in at a whole-second `S`, then one due request to a page at `t0 = S + I`, whose read is the user's call
  1; its check's `ApplyBefore` is `t0 + δ`, before the cap `S + L`, under the condition `I + δ < L`, which the
  cap tests' `L >= 2I + δ` already implies; with H17's values, `S + 15 min 15 s` against a cap of `S + 12 h`.
  `SnapshotAndHold` with a valid state; the test awaits that request's read, `WaitForCallAsync(1)`, and only
  then arms `host.TimeProvider.AdvanceOnNextRead` to exactly `t0 + δ`, so that behaviour 4's application-time
  read reads it; release; the request answers 302 to `/login` with a clearing `Set-Cookie`, and Information
  3101 carries the user id and `DeadlineExceeded`. The evidence that the branch under test ran rests on that
  read: no Warning 3001 for the user, so the check that made read 1 decided `Valid`, and the validator's
  application-time read refused it. Of the timers the plan accounts for, only the check's deadline source (C5)
  is due at `t0 + δ`; it fires only after the verdict is fixed (C8, C11), or not at all if the read's end has
  disposed it (C6); it cancels only the deadline and linked sources, not the request's token, ends no wait and
  writes no Warning 3001; and the application-time read returns `t0 + δ` either way, so the timer cannot
  decide the case. The application-time read is the first clock read after the arming among the reads the plan
  accounts for: the request makes none between its check's read and that one (C8), no page-started run exists
  on the shared host (the session-host request rule), and no run that a test started outlives its case (the
  run-await rule) (Y1). Any other reader of the host's clock in that window, which the plan does not expect,
  could not make the case pass without the branch under test: before the release, an advance it took would
  fire the check's deadline and log Warning 3001; after the release, the validator's read would still see
  `t0 + δ`)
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

The record of Phase 2's validation (H28, H29):

- The tester's verdict: READY_TO_PUSH on `d2da0fb`
  (`TestResults/feat-pr7-session-security/tester-verdict.md`, SHA-256
  `6cf6d92b4b5ba6fcc7c5ad1675d1f8853c8e97b6e0a0ae2f489f77f9c2d64e9e`). Its own run of the four filtered
  commands narrowed their output with grep (tester-verdict.md:224), the deviation H28 records; they are not run
  again.
- The /gate record (`TestResults/feat-pr7-session-security/gates.txt`, SHA-256
  `f7da8b1da813e81a5a277830182cc89c1fc24e22ced6f1f143d0d46de33d9a5e`): the build at 0 warnings and 0 errors
  (gates.txt:388-389, :392), the format step at `exit=0` (:373), and the full `dotnet test` at 155, 169 and
  517, each Failed: 0 and Skipped: 0 (:407, :410, :415), ending in `gate-exit=0 failed=` (:417).
- The filter record, at the same HEAD
  (`TestResults/feat-pr7-session-security/phase2-filters-d2da0fb-20261203T184546.txt`, SHA-256
  `a1562b92f57d3b42e391b76587e852cdb19582193c6fa96ceba43b78619b3843`): Sessions 80, Blazor 19,
  AnonymousExemptionTests 14 and AuthPipelineTests 7, each `exit=0` (its :14-15, :28-29, :42-43 and :56-57).
- `Envanex.IntegrationTests` at 1 m 11 s (gates.txt:415), so roadmap :207's follow-up applies; its three-run
  median is measured in Pipeline and order's step 8, right before `/gate` (H29).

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
- `tests/Envanex.IntegrationTests/Fixtures/ProviderLockProbe.cs` — created, with `TestThread`.
- `tests/Envanex.IntegrationTests/Fixtures/SessionTimeProvider.cs` — modified in the coder round after the section
  Revision after Phase 3 (H47): it gains `ObserveTimerDueAt` (Signatures below; the evidence standard), which its
  `CreateTimer` completes after delegating to `Clock`, and `Disarm` also clears an armed observation.
  `CreateTimer` still returns `Clock`'s timer, and nothing else in the fixture changes.
- `tests/Envanex.IntegrationTests/Fixtures/StateWriteCounter.cs` — created: a test-only `IStartupFilter`
  whose middleware, at the start of a request carrying the header `X-Session-Test-Request`, resolves the
  request's `AuthenticationStateProvider` and counts its `AuthenticationStateChanged` notifications under
  that header's value, which the test chooses and sends.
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
    // cast. One of the provider's three kinds of write; the other two are its own run's: a verdict it
    // applies, and a sign-out when its wait or its check throws (H54).
    public void SetAuthenticationState(Task<AuthenticationState> authenticationStateTask);

    // What the last store left (B11): a state set stores, after its lock and before it delivers, the task
    // of the run it started, or a completed task when it started none; a run's own sign-out write stores a
    // completed task at the same point; nothing else stores. While the stores land in the order of their
    // writes, the current generation's run task, or a completed task when it has none.
    // Internal for the integration tests (Envanex.Web.csproj:4). See B12.
    internal Task CurrentRun { get; }

    public void Dispose();
}

// Test fixtures
internal sealed record TestThread(Thread Thread, Task Completion);   // Completion faults with the action's exception

internal static class ProviderLockProbe
{
    // The provider's single System.Threading.Lock field, found by reflection; throws unless exactly one exists.
    public static System.Threading.Lock FindLock(RevalidatingIdentityAuthenticationStateProvider provider);

    // A dedicated background thread (IsBackground = true), so its wait state is observable and a stuck
    // thread cannot keep the test process alive; the action's exception is caught into Completion.
    public static TestThread StartThread(Action action);

    // Completes once the thread's ThreadState includes WaitSleepJoin; fails after the real-time bound.
    public static Task WaitUntilBlockedAsync(Thread thread, TimeSpan bound);
}

internal sealed class StateWriteCounter
{
    public const string RequestHeader = "X-Session-Test-Request";
    public int CountFor(string requestId);
}

// SessionTimeProvider (Phase 1's fixture): one member, added in the coder round after the section Revision
// after Phase 3 (H47; the evidence standard, the registration rule). One observation is armed at a time, and
// Disarm clears it without completing it. The task completes, with its continuations run asynchronously, only
// after Clock.CreateTimer has returned for the first CreateTimer call after arming whose period is infinite and
// whose due instant, Clock's own time read directly at that point plus dueTime, equals dueAt.
public Task ObserveTimerDueAt(DateTimeOffset dueAt);
```

Behaviour contract (each item is tested, or listed under "Unreached or argued"):

- **B1. One write point (H2).** Every state write goes through one private method under one
  `System.Threading.Lock`: `SetAuthenticationState` from the hub on start, reconnect and resume (AR-C6) and
  from static rendering (advisor reading of EndpointHtmlRenderer.cs:94-99, UNVERIFIED), both reaching it by
  a cast, every verdict the provider's run applies, and a run's sign-out when its wait or its check throws
  (H54). The lock is used only through C#'s `lock`
  statement, so an `await` inside it is a compile error (CS1996). The provider does not subscribe to its
  own `AuthenticationStateChanged`.
- **B2. A state set (H1; the pending-task rule H11).** The state task is read once, before the lock: whether it
  is complete, faulted or cancelled and, when it completed, its principal and whether that principal is
  authenticated. Inside the lock, the disposed-flag read (B7), then one clock read, then the decision at that
  read and the write together (H45). For an authenticated principal the decision parses it through
  `SessionVerdictService.CheckLocally`, which reads it with `SessionPrincipal.TryRead` and the claim types the
  verdict service holds, reads no clock, does no I/O of its own, and compares its session times with the read
  (later than now, the cap); the decision then compares the read with the latest verdict moment. A throw from the
  parse comes before the write's first field write, so it leaves nothing half-written
  (RevalidatingIdentityAuthenticationStateProvider.cs:188, :239-240, :258-266, :287 at `9f4e3a1`;
  SessionVerdictService.cs:44, :58-72). By kind:
  - a task that is not complete at the set (pending): anonymous is published instead, with Information 3202
    (`PrincipalUnreadable`) after the lock; no run and no wait (H11). Nothing the task later completes with is
    ever applied, so it grants no access, and the latest verdict moment and the cap never depend on its
    completion (Session bound). Advisor reading, not in an advisor record (UNVERIFIED): both framework
    writers pass completed tasks (CircuitHost.cs:636 at v10.0.11 and EndpointHtmlRenderer.cs:98 at
    v10.0.0, both `Task.FromResult`), so this branch is defensive; were a framework writer to pass a pending
    task, the circuit would show anonymous, which fails closed;
  - a task that is faulted or cancelled at the set: anonymous is published instead, with Error 3201 after
    the lock; no run (H11);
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
  `min(a + I + δ, cap)`. A `Valid` that B4 applies sets `a = check.ValidatedAt` and loops. A verdict that B4
  applies as a sign-out (any non-`Valid` verdict, or a `Valid` that B4 refuses for its time) publishes
  anonymous with Information 3202, and the run ends. A verdict that B4 discards (its generation superseded,
  or its provider disposed) publishes nothing, writes only its discard record (3204 or 3205), and ends the
  run (G8). Every wait is bound to the run's token. A wait or a check that throws anything but that token's
  cancellation ends the run with a sign-out (B6, H54).
- **B4. A verdict is applied only while its generation is current, its provider not disposed, and before
  its `ApplyBefore`.** From the check's return to B4's lock the run consults no token (H15; code review checks
  the rule). Inside the lock, in this order: compare the generation; if it is current, read the disposed
  flag; if the provider is not disposed, read the clock once and compare it with `ApplyBefore`; then write (an
  anonymous state for a sign-out; nothing for an applied `Valid`). A verdict whose generation is superseded is
  discarded, whatever it is (K1), and Information 3204
  ("Circuit session verdict for user {UserId} discarded: superseded") is written after the lock, also when the
  provider is disposed as well (a state set after `Dispose` supersedes it, B7). A verdict whose generation is
  current while its provider is disposed is discarded, whatever it is, and Information 3205
  ("Circuit session verdict for user {UserId} discarded: provider disposed") is written after the lock (H46;
  RevalidatingIdentityAuthenticationStateProvider.cs:524, :530 at `9f4e3a1`).
  3204 and 3205 are the observables that the compare was reached and discarded; a discard reads no clock. A
  `Valid` read at or after `ApplyBefore` becomes `LifetimeExceeded` when the time is at or past the cap, else
  `DeadlineExceeded`. An external `SetAuthenticationState` and a verdict take the same lock, so whichever
  enters first is ordered first: a verdict computed for an older generation loses to any write made after its
  set, and a write made after a verdict's application supersedes it.
- **B5.** Cancellation of the run's token, by supersede or dispose, ends the run quietly: no state change,
  no Error log.
- **B6. Error 3201** has three sources: a state task that is faulted or cancelled at the set (B2, H11); a
  subscriber's exception rethrown to the run after its own delivery (B10); and a wait or a check that throws
  instead of answering (H54). For the second, the run logs 3201
  and ends. When no other write lands during that delivery, the state stays the anonymous state the run
  itself wrote, raised once. When another write lands during it, B10's exception path applies: that write's
  state is raised too, the state ends as the newer one, 3201 is still logged once (carrying the exception, or
  an `AggregateException` when the subscriber threw more than once), and the run ends. `Dispose` raises
  nothing (B7), so it cannot change this (G4). For the third, the run first signs the circuit out through the one
  write point, under B4's generation compare and disposed flag, and then logs 3201 with the exception. It writes
  no 3202, because there is no verdict, as for a faulted state task. A subscriber that throws on that sign-out is
  logged as in the second source. When a run logs 3201 the state is already settled, so a log that throws there
  is ignored. A run never faults.
- **B7.** `Dispose` takes the lock to set the provider's disposed flag and to take the current run's source and
  completion handle, if any, out of their field; it leaves the generation and the state as they are, so a
  delivery in progress raises nothing again and B10's argument, which speaks of writes only, stays true (G1).
  Taking the source makes `Dispose` its owner (B8, J1): after the lock it cancels the source, then attaches the
  source's disposal to the run's completion handle. Any in-flight verdict then fails B4's disposed check, or its
  generation compare when a later write has superseded it. Later writes are stored and delivered but start no
  run: a state set reads the disposed flag inside its lock (B11). No verdict is applied after `Dispose`. An
  authenticated state stored after `Dispose` is therefore never revalidated and never capped. That loosens no
  bound for a live circuit: by the plan's reading of the framework, no production writer or reader reaches a
  disposed provider (UNVERIFIED; 7b's live tests observe the hub) (O1). Because `Dispose` takes the lock, a test
  must release whatever it holds or blocks under that lock before its scope is disposed (the evidence standard
  below).
- **B8. Tokens and outstanding reads.** The run's token is the token the verdict service receives and, linked
  with the deadline, the token the store receives. Each generation has at most one read in flight. A read's
  token is cancelled at the earliest of its generation's supersede, the disposal and its `ApplyBefore`; a
  read that honours it ends there, and a read that does not keeps its own scope until it ends (Phase 1, C6).
  Three state sets during one hung check therefore leave three reads, each token cancelled by the deadline.

  Who owns a run's source (J1). The write that starts a run creates, inside its lock, the run's cancellation
  source together with a completion handle, a `TaskCompletionSource` created with
  `TaskCreationOptions.RunContinuationsAsynchronously`, and stores both in the current-run field. The run
  receives its token at its start and completes the handle as the last act of a `finally` that encloses its
  whole body, so the handle completes on every path. The source leaves the field exactly once, inside the
  lock, and the party that removes it owns it from then on: a superseding write (B11), `Dispose` (B7), or the
  run's own sign-out write (B3). No other party cancels or disposes it. An owner other than the run cancels
  the source after its lock and, once `Cancel` has returned, attaches the source's disposal to the run's
  completion handle as a continuation on the thread pool, so the source is disposed only after the run has
  completed, and never inside `Cancel` or inside the run. The run as owner cancels nothing and disposes the
  source in that `finally`, after its last use of the token. A run that ends by a discard (B4) or through its
  token (B5) never removed its source, so it disposes nothing. So no path calls `Cancel` on a disposed source,
  and no path disposes a source while its run may still register on its token or read it (Learn:
  `CancellationTokenSource.Cancel` and `CancellationToken.Register` throw `ObjectDisposedException` once the
  source is disposed; the `CancellationTokenSource` class page's Thread Safety section allows `Dispose` only
  when all other operations have completed). One use outlives the run: an abandoned read's linked source
  (Phase 1, C6) keeps its registration on the run's token until the read ends, and removes it then. Learn lists
  no exception for `CancellationTokenRegistration.Dispose` and does not say whether a removal after the
  source's disposal is allowed; the advisor's reading of the comments on `Dispose` in the runtime source
  (CancellationTokenSource.cs:525-543 at v10.0.0) is that the implementation tolerates `Dispose` alongside
  registrations. UNVERIFIED, recorded as reading and not as a record: no test observes it, because C6 observes
  an abandoned read's fault without reporting it. No seam-free test can force the interleavings this rule
  closes, so it is a code-review item ("Unreached or argued").
- **B9. The bound.** As section Session bound: every generation's anchor is a validation instant at or
  before any revocation R it has to catch, every check's `ApplyBefore` is at most `a + I + δ`, and so the
  circuit is anonymous by `R + I + δ` however many reconnects, resumes or new circuits came between. AR-K2's
  sum of the cookie window, the circuit interval and the validation time collapses to one interval and one
  deadline.
- **B10. Write order and notification order (H2).**
  - What the write order guarantees: the lock totally orders the writes. Each write increments the
    generation and replaces the state in one critical section, and `GetAuthenticationStateAsync` returns the
    state of the latest write. Only writes move the generation; `Dispose` does not (B7).
  - What the notification order guarantees, and nothing more: the generations raised strictly increase, and
    after the last write the newest state is raised. A raised state may already have been replaced by a newer
    write when a subscriber handles it; that newer state's notification follows. So subscribers see the
    newest state eventually, never in reverse order, and not necessarily every state.
  - The limit: the provider raises only through the base `NotifyAuthenticationStateChanged` and cannot
    isolate subscribers, so a subscriber placed after one that throws on the newest state's raise does not
    see that state.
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
    more. A newer state is therefore never left undelivered by a throwing subscriber, within the limit above.
  - Input to 7b: a security decision reads the provider's current state (`GetAuthenticationStateAsync`),
    never a delivered snapshot such as a cascaded `Task<AuthenticationState>` or a value a component kept
    from a notification. This is why no security decision depends on delivery, the limit included.
- **B11. What runs inside the lock.** Four kinds of critical section, and no others:
  - a write's: for a verdict or a failed check's sign-out (H54), the generation compare and then the
    disposed-flag read, either of which ends the section with a discard; for a state set, the disposed-flag
    read, which decides only whether a run starts (B7); then one `TimeProvider.GetUtcNow()` call; for a state
    set, B2's decision at that read (H45): the parse through
    `SessionVerdictService.CheckLocally` with its later-than-now and cap compares and the latest-verdict
    compare, which call virtual members of `ClaimsPrincipal` and `ClaimsIdentity` under the lock, and, when
    anonymous is published instead, the anonymous state's allocation; then, unless the verdict is an applied
    `Valid`, the field writes (state, generation, the current run's source and completion handle, which a set
    that starts a run creates there together with the run and its cap, B8; the delivery role);
  - a delivery's: the raised-versus-current compare, then either the role release or the raised-generation
    update and the state read; no clock read;
  - `Dispose`'s: the disposed flag set and the current run's source and completion handle taken; no clock
    read, no generation or state change;
  - a read's: `GetAuthenticationStateAsync`'s state read; its "no state set" exception is thrown after the
    lock.

  Nothing else runs inside the lock: no event, no cancellation, no disposal, no run start, no logging. After a
  write's lock, in this order: if it took a superseded run's source, cancel it and then attach its disposal to
  that run's completion handle (B8); start the new run if any (it runs inline to its first await); store into
  `CurrentRun`, if the write is one that stores (below); deliver; log. A run's own sign-out write took its own
  source: it cancels and attaches nothing, and the run disposes the source in its `finally` (B8). After a check
  returns, the run's first clock read is the one inside the lock. A run that fails inside the set that started
  it (H54) signs out before that set stores and delivers, so the set stores the run's completed task, and what
  is delivered is the anonymous state.

  `CurrentRun` (B12) is not a critical section: it returns what the last store into it left there. The store
  rule (r6, R1): a state set stores the task of the run it started, or a completed task when it started none
  (B2's branches that start no run, and every set after `Dispose`, B7); a run's own sign-out write (B3) stores a
  completed task; nothing else stores, neither a verdict that B4 discards (3204, 3205), nor a `Valid` that B4
  applies, nor `Dispose`. Both stores sit at the point named in the order above, after the new run starts and
  before the delivery, so a write that a subscriber makes during a delivery stores after the deliverer's write
  has stored, never before it (the nested-set case). While the stores land in the order of their writes,
  `CurrentRun` is therefore the current generation's run task, or a completed task when that generation has
  none. B11's limit: when two writes' after-lock steps overlap, the earlier write's store can land after the
  later one's, and `CurrentRun` then holds the earlier write's task until the next store.

  The read rule (J3, restated in r6, R1): a test reads `CurrentRun` only where, by the store rule, no other
  write's store can land between the store it relies on and the read. The plan's reads meet it in one of two
  ways. The first: on the thread that made a set, right after the set returns, when every other write whose
  after-lock steps may still be running stores nothing or has already stored. On the test thread with no other
  write possible, that holds at once; the plan's two reads made while another write is in progress meet it as
  follows. The late-invalid case's setter thread reads while run A may still be discarding: run A's verdict,
  superseded by that set, stores nothing, and the newer principal's run waits for a due time the case never
  reaches. The nested-set subscriber reads during run A's delivery: run A's sign-out write stored before it
  delivered, and the new state's run waits for its due time. The second: after a write that another thread
  made, once the test has awaited the completion of that writer and of every other write whose store could land
  later, through the `TestThread`'s `Completion` or the task of the run that made the write, captured the first
  way. A read that checks a part of the store rule (below) relies on that part: if it fails, the read sees
  another store, and the check fails. Of the sets the plan names, the one that would start a run and after
  whose store another write's store may still land is the external-writer race's newer set: run A's sign-out
  write leaves the lock before that set enters it, but its store may land after that set's. So that set uses a
  state that starts no run, and captures nothing (the run-await rule, Phase 1); the delivery cases' sets start
  no run in any case.

  How the store rule is checked (r6, R1; completed in r7, S1 and O2), each part by a test that observes it
  without a seam: that a set stores its run's task, and before it delivers, by change 10's later set; that a set
  that starts no run stores a completed task, for one of B2's no-run branches by
  `Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun`, which is enough because every branch shares the
  one after-lock store, and for a set after `Dispose` by
  `Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun`; that a run's sign-out write stores a
  completed task, by change 10's first read, and before it delivers, by the nested-set case; that `Dispose` and
  a verdict discarded for a disposed provider store nothing, by the disposal-discard case; that a verdict
  discarded as superseded stores nothing, by
  `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun`; and that an applied `Valid`
  stores nothing, by `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart`.
- **B12. `CurrentRun`, the one test-facing member.** Internal and read-only, with no production caller. It
  replaces the internal `ValidateSecurityStampAsync` the current tests call (SecurityStampRevalidationTests.cs:57).
  Without it, a test of "a superseded verdict changes nothing" has no completion point to await except
  wall-clock time, which would make it non-deterministic. It changes no behaviour, and no other type in this
  plan gains a seam; the tests' reflection on the provider's lock (`ProviderLockProbe`) reads a field and
  adds nothing to `src/`. What it returns, which writes store into it, and the rule by which a test reads it
  are B11's (J3; r6, R1).

Failure policy, this path (G = 0): transient, deadline and unexpected failures all fail closed; the run's
own cancellation is quiet. This matches today's base class for transient and unexpected failures (AR-C5),
for the unexpected ones since H54, goes further than that class when the log throws (H56), and fixes its
non-quiet cancellation path (AR-C5, K1).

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
- That a thread waiting on a contended `System.Threading.Lock` reports `ThreadState.WaitSleepJoin`. Learn's
  `ThreadState` page names `Monitor.Enter`, not `Lock`, and no advisor record settles it. Advisor reading of
  the runtime source at v10.0.0, recorded as reading and not as a record: Lock.cs:504, comwaithandle.cpp:28,
  threads.cpp:3160, comsynchronizable.cpp:444-445. `CircuitStateWriteTests`' first run settles it: if
  `WaitUntilBlockedAsync` never completes while the lock is known to be held, the coder stops and reports.

Unreached or argued, with the reason:
- The old B7's unsubscribe: there is no subscription to the provider's own event (B1).
- A `TimeProvider` that calls back into the provider from inside the lock: no production `TimeProvider`
  does. `System.Threading.Lock` is re-entrant (Learn, the Lock class remarks: "A thread can enter a lock
  multiple times before exiting it, such as recursively"; `Lock.Enter`: "If the lock is already held by the
  current thread, the lock is entered again"), so such a call would re-enter. Not tested.
- A write landing between a delivery's last check and its release: there is no such point, because B10 makes
  them one critical section. The tests below place a write at the latest point an observer can reach, a
  deliverer blocked at that critical section; no test separates the two parts without a seam, so the single
  critical section is also a code-review item.
- A superseded run's `Valid` reaching B4's compare (H15): no seam-free observable shows that a `Valid` check
  has returned before the supersede cancels its token, because C9 logs nothing for a `Valid`, and a log per
  successful check only for this is not justified. The token path that a superseded `Valid` takes instead is
  tested (`Provider_WhenASupersededRunsReadReturnsValidAfterTheSupersede_ShouldEndThroughItsTokenAndScheduleNoCheck`);
  B4's compare itself is reached by the invalid variant, to which M12 is bound.
- A verdict both superseded and disposed (`Dispose`, then a state set, then an older run's verdict): B4's
  order discards it as superseded, with 3204. Not tested separately: both branches discard and publish
  nothing, each is reached by its own test, and the order is a code-review item on which M30's expected red
  depends.
- A check that throws in a run that is superseded or whose provider is disposed (H54): its sign-out takes the
  generation compare and the disposed flag that a verdict takes (B4), and both discards have their tests. Not
  tested separately, because a supersede and `Dispose` cancel the run's token, on which a wait and a check end
  quietly (B5).
- Code-review items, not tested (F15, J1): that a write cancels the superseded run's source only after its
  lock (B8); the after-lock order of B11; that nothing cancels, disposes, starts a run or logs inside the lock
  (B11); and B8's ownership rule: a run's source leaves the current-run field once, inside the lock, only the
  party that removed it cancels or disposes it, and a disposal by any owner other than the run waits for that
  run's completion handle, while the run as owner disposes its source in its `finally` (X2). No seam-free test
  can force the interleavings the ownership rule closes, because they need a pause between a write's lock exit
  and its cancel; the late-invalid case's setter `Completion` (J5) reports an `ObjectDisposedException` on a
  run where the interleaving does happen. No part of B11's store rule (r6, R1) is left to code review: since r7
  (S1) each part is observed by the test B11 names, and the store's place in the after-lock order by change 10
  and the nested-set case.

### Tests to add

`CircuitSessionRevalidationTests` (shared session host). Providers are resolved from
`host.Factory.Services.CreateScope()`, disposed by each test; H54's two cases make theirs with the class's
`CreateProvider`, for other options or another log. Principals come from `SessionPrincipalFactory`
with chosen whole-second times. A state is set through `SetAuthenticationState`, the call `SetCircuitUser`
makes (AR-C6). A "reconnect" is a second call on the same provider; a "new circuit" is a provider from a new
scope. A flip is awaited through `AuthenticationStateChanged`; "nothing applied" is asserted after awaiting
the generation's `CurrentRun`, captured right after its set.

- `AuthenticationStateProvider_ShouldBeTheRevalidatingIdentityProvider` (moved)
- `TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider` (a scope's
  `GetServices<IHostEnvironmentAuthenticationStateProvider>()` holds no instance of the provider's type)
- `StaticRender_ShouldWriteTheAuthenticationStateOnce` (Theory: a signed-in `GET /`, an anonymous
  `GET /login`; a host from `_fixture.WebApplicationFactory.WithWebHostBuilder` with `StateWriteCounter`; the
  test sends `StateWriteCounter.RequestHeader` with a fresh Guid and reads `CountFor` that Guid after the
  response: one notification. Two writes on the request's thread would each finish their delivery before
  returning, so a count of one shows one write)
- `Provider_BeforeAnyStateIsSet_ShouldThrowLikeTheFrameworkProvider`
- `Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun` (r7, O2: a principal validated at the current
  time is set first, and its run's task is captured; then an anonymous state is set and published as given, and
  `CurrentRun`, read right after that set, is a completed task and not the captured one, so a set that takes one
  of B2's no-run branches stores a completed task (B11))
- `Provider_BeforeTheCheckIsDue_ShouldNotReadTheStore`
- `Provider_AfterARevocation_ShouldSignTheCircuitOutAtItsNextCheck` (Theory: stamp change, moved and
  extended; role removal; role addition; deletion. Asserts Information 3202)
- `Provider_AfterFailedSignInsLockTheUserOut_ShouldKeepTheCircuitSignedIn` (the lockout decision; a user of
  its own)
- `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart` (the anchor is the floored check
  start; once the second read has started, `CurrentRun` is still the task captured right after the set, so the
  applied `Valid` stored nothing (B11, r6 R1))
- `Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime` (validated at T0; at
  `T0 + I - 1 min` set the same principal again; one read at `T0 + I`, not at `T0 + 2I - 1 min`)
- `Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime`
- `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`
  (G7, instants relative to the pinned options: validated at T0, revoked at `T0 + I/3` in whole seconds, new
  circuit at `T0 + I - 1 min`; anonymous by `T0 + I`, which is before `R + I + δ`: B9)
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
- `Provider_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldSignTheCircuitOutWithDeadlineExceeded` (H23: a
  principal from `SessionPrincipalFactory` with `StartedAt = ValidatedAt = T - I` in whole seconds, set at
  `T`, so that its check is due and starts at `T`; its `ApplyBefore` is `T + δ`, before the cap `T - I + L`,
  under the same condition `I + δ < L`; with H17's values, `T + 15 s` against a cap of `T + 11 h 45 min`.
  `SnapshotAndHold` with a valid state; after `SetAuthenticationState` returns, the test awaits the run's read
  with the reader's `WaitForCallAsync`, call 1 for the case's own user, and only then arms
  `host.TimeProvider.AdvanceOnNextReadUnder(providerLock, ...)` to exactly `T + δ`, after the set because the
  set's own in-lock clock read (B2) would otherwise take it; release, so that only B4's in-lock read can take
  the advance; anonymous with Information 3202 `DeadlineExceeded`, and no Warning 3001 for the user, so the
  check decided `Valid` and B4 refused it. Of the timers the plan accounts for, only the check's deadline
  source (C5) is due at `T + δ`; it fires only after the verdict is fixed (C8, C11), or not at all if the
  read's end has disposed it (C6); it cancels only the deadline and linked sources, not the run's token, ends
  no wait and writes no Warning 3001; and B4's in-lock read returns `T + δ` either way, so the timer cannot
  decide the case)
- `Provider_WhenTheStoreHangs_ShouldSignTheCircuitOutAtTheDeadline` (deadline item, non-cooperative read)
- `Provider_ShouldHandTheStoreTheRunsTokenAndCancelItWhenTheStateIsSuperseded` (token item)
- `Provider_WhenTheStoreThrows_ShouldSignTheCircuitOut` (Error 3002 from the service, Information 3202)
- `Provider_WhenACheckThrowsInsteadOfAnswering_ShouldStillSignTheCircuitOut` (H54: the store fails, every log
  record throws, and the subscriber throws on the sign-out; the state is anonymous all the same, the run ends
  without a fault, and the log refused 3002 and then two 3201, but no 3202, H56)
- `Provider_WhenItsWaitIsLongerThanATimerTakes_ShouldSignTheCircuitOutAtTheSet` (H54: an interval of 50 days,
  which the guard accepts; a subscriber sees anonymous only; one Error 3201, `CheckThrew`, with the
  `ArgumentOutOfRangeException`; no read and no 3202)
- `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (K1, H15; the evidence
  standard below applies. Run A's read for an overdue principal hangs and the user is deleted; the test
  captures run A's task (`CurrentRun`) right after that set. `BlockNextReadUnder(providerLock)` is armed, and
  the newer principal, validated at the current time so that its run, run B, waits for a due time the case
  never reaches (B3), is set on a dedicated setter thread, whose in-lock clock read blocks while it holds the
  lock (`Entered`): its write, and with it the cancellation of run A's source, waits. Read A is then released;
  the test awaits Information 3003 (`UserMissing`) for the user, which by C11 fixes run A's outcome and, by
  B4's no-token rule, sends run A to B4's lock. The newer set's clock read is released; the setter thread
  records `CurrentRun` right after its set returns, which captures run B's task for the run-await rule (r6,
  R1), and the test awaits Information 3204 for the user, which shows that B4's compare was reached and
  discarded run A's verdict. The setter's read meets B11's read rule although run A may still be discarding
  when the set returns: run A's verdict, superseded by that set, stores nothing, and run B stores nothing
  before its due time, so no store lands between the setter's store and its read. The test then awaits run A's
  task and the setter thread's `Completion`, which completes successfully (J2, J5), and only then asserts no
  Information 3202 for the user at all (G8; O2: none is legitimate anywhere in the case), that the newer
  principal is the state, and that no anonymous notification follows it. Why this suffices: once 3003 is
  written no token is consulted until B4's compare, and the newer set cannot cancel run A before its own lock is
  released, so run A has nowhere to go but the compare; the two rules are code-review items. Without the
  compare (M12), run A's anonymous overwrites the newer state and no 3204 is written)
- `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun` (r7, S1: the late-invalid
  case's holder variant; the evidence standard below applies, and no `...Under` trigger is armed, because run
  B's first clock read is made on the holder thread while it holds the lock. Run A's read for an overdue
  principal hangs and the user is deleted; the test captures run A's task (`CurrentRun`) right after that set.
  A dedicated holder thread enters the provider's lock, as in the disposal-discard case. Read A is released;
  the test awaits Information 3003 (`UserMissing`) for the user, which by C11 and B4's no-token rule sends run
  A to B4's lock, where it must wait for the holder. On the test's signal, the holder, still holding the lock,
  sets a newer principal, validated at the current time so that its run, run B, waits for a due time the case
  never reaches (B3), re-entering the lock (Learn, `Lock.Enter`): that set's after-lock steps, the cancellation
  of run A's source, run B's start, the store of run B's task, the delivery and the log, all run on the holder
  thread before it lets the lock go. The holder then records `CurrentRun` (B11, the first way: run A cannot
  enter the lock yet), which also captures run B's task for the run-await rule, and releases the lock. The test
  awaits Information 3204 for the user, then run A's task and the holder's `Completion`, which completes
  successfully (J5), and only then reads `CurrentRun` (B11, the second way): still the task the holder
  recorded, which has not completed. A store by run A's superseded discard could land only after the holder's
  store, so the case fails for any value such a discard stores other than run B's own task, and a store of run
  B's own task would leave `CurrentRun` where the store rule puts it (B11). It also asserts no Information
  3202 for the user and that the newer principal is the state. It attaches no subscriber: the newer set
  delivers while the holder holds the lock, so a subscriber would run under it and could record nothing that
  depends on the lock. It does not replace the late-invalid case, whose setter `Completion` keeps its J1 role:
  a holder cannot produce the ownership interleaving, because run A is blocked while the holder cancels.
  Without the compare (M12), run A's anonymous overwrites the newer state and no 3204 is written; with a
  superseded discard that stores (M31), the final read sees a completed task)
- `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` (G1; the
  evidence standard below applies. Run A's read for an overdue principal hangs and the user is deleted; the
  test captures run A's task (`CurrentRun`) right after that set. A dedicated holder thread enters the
  provider's lock. Read A is released; the test awaits Information 3003 (`UserMissing`) for the user, which by
  C11 and B4's no-token rule sends run A to B4's lock, where it must wait for the holder. The holder, still
  holding the lock, disposes the provider's scope, re-entering the lock through `Dispose` (Learn,
  `Lock.Enter`), then releases the lock. The test awaits Information 3205 for the user, which shows that B4's
  disposed check was reached and discarded run A's verdict. It then awaits run A's task and the holder's
  `Completion`, which completes successfully (J2, J5), and only then asserts no 3204 and no 3202 for the user,
  no notification after the disposal, that the state read after the disposal is still the principal set
  before it, and that `CurrentRun` is still run A's task, so neither `Dispose` nor the discarded verdict stored
  into it (B11, r6 R1). Without the disposed check (M29), run A publishes anonymous with 3202 and no 3205 is
  written; were `Dispose` to advance the generation (M30), B4's order would write 3204 in place of 3205)
- `Provider_WhenALateValidResultArrivesAfterTheDeadline_ShouldStaySignedOut`
- `Provider_WhenASupersededRunsReadReturnsValidAfterTheSupersede_ShouldEndThroughItsTokenAndScheduleNoCheck`
  (F6, H15, the token path: run A's read is held with a valid snapshot; a principal validated later supersedes
  it, cancelling run A's token; A's read is then released; run A ends quietly through its token (B5), applies
  nothing, and no read happens at A's would-be next due time. B4 is not reached; see "Unreached or argued")
- `Provider_WhenDisposedDuringACheck_ShouldCancelTheStoresTokenAndApplyNoVerdict`
- `Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun` (a principal set before `Dispose` starts
  a run, whose task the test captures; after `Dispose` a new principal is set, stored and delivered;
  `CurrentRun`, read right after that set, is a completed task and not the captured one, so a set that starts
  no run stores a completed task (B11, r6 R1))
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
- `ProviderLogs_ShouldCarryTheUserIdAndNeverTheEmail` (R1 of the Phase 3 code review, option (a), H47: the
  principal is validated at the current time, `CreatePrincipalAsync(email, now, now)`, and is still built before
  the stamp change and set after it; the case then calls `AdvanceTo(now + Interval)` before its waits for the
  anonymous notification and the 3202 record (CircuitSessionRevalidationTests.cs:1630-1631 at `9f4e3a1`). So the
  set's run waits on the fake clock for its first wait when `Circuit.Set` reads `CurrentRun`, as in
  `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`
  (:487-497): that wait is registered inside the set call (Phase 1, the registration rule's first-wait reading),
  and nothing but the case's own later advance brings it due, so no other write's store can land between the
  set's store and that read, as B11's read rule and the run-await rule require; the case makes no request, and
  its `finally` disposes the scope and awaits the captured run, as before. Its one advance brings due a wait
  registered inside the case's own call, so the registration rule does not apply. What the case still relies on:
  that the anonymous notification and the 3202 record are observed within the two real-time bounds after its
  advance, which needs the due timer's callback to run and the run's continuation to reach them; it relies
  neither on (ii), the callback running inside the advancing call, nor on the continuation running there)

Evidence standard, for every case that blocks, holds or orders (all of `CircuitStateWriteTests`, the late
invalid case, its holder variant and the disposal-discard case above). An ordering claim rests on observed
facts, never on elapsed real time:
- The provider's lock comes from `ProviderLockProbe.FindLock`. A clock read is shown to be made under that
  lock because `SessionTimeProvider` blocks, advances or records only reads made while the reading thread
  holds it; the in-lock reads are recorded in order with their thread ids (`RecordReadsUnder`) and asserted.
- A writer that must wait at the lock runs on a dedicated background thread (`ProviderLockProbe.StartThread`)
  and is shown blocked (`WaitUntilBlockedAsync`, `WaitSleepJoin`) while the lock is known to be held, after
  any wait of its own inside a subscriber has signalled its end. Learn's `Thread.ThreadState` page warns that
  "Your code should never use thread state to synchronize the activities of threads"; these tests use it only
  as evidence in tests, never in production code, and the wait-state claim is listed UNVERIFIED above.
- A subscriber records what it observes, including `providerLock.IsHeldByCurrentThread`, the state it
  received and its thread id, into a list the test owns; it asserts nothing itself. The test thread asserts
  the records, because an exception inside a subscriber on a run's thread becomes Error 3201 rather than a
  failed test (B6).
- Every case asserts that no Error 3201 was logged that it does not expect.
- Every `TestThread`'s `Completion` is awaited within the real-time bound and asserted to have completed
  successfully, unless the case expects an exception, which is then asserted from it (J5). A
  `SetAuthenticationState` or a `Dispose` that throws after doing its work therefore fails the case.
- A case that asserts an absence or a state after a discard record (3204, 3205) first awaits, within the
  real-time bound, the task of the run that wrote the record, captured right after that run's set (B11): the
  record is written before the run ends (B3, B4), so seeing it does not show that the run has finished (J2).
- Every case releases, in `finally` and before its scope is disposed (B7: `Dispose` takes the lock), every
  blocked clock read, held reader read, holder thread and blocked subscriber it created.
- Real-time bounds (10 s) only turn a hang into a failure; they prove nothing.
- The registration rule (Phase 1, after the run-await rule; H47). This bullet applies to every case on the shared
  session host that, after a `Valid` that B4 applies, makes advances of which one is meant to bring that `Valid`'s
  next wait due, whether or not the bullets above apply to it. Such a case arms
  `host.TimeProvider.ObserveTimerDueAt(dueAt)` after the reader has recorded the call whose verdict B4 will apply
  and before the release that lets that verdict be applied, with `dueAt` the next wait's instant by B3:
  `SessionTimes.DueAt` of the check's floored start, or the cap when that is at or after the cap. It completes
  every release step it makes for that verdict before it awaits the returned task, since awaiting it while one of
  those steps is still outstanding could hold the case until its bound; it awaits the task within the real-time
  bound, and only then makes its first advance after those steps. The
  task completes only after `Clock.CreateTimer` has returned for the first `CreateTimer` call after arming whose
  period is infinite and whose due instant, `Clock`'s own time read directly at that point (so no trigger is
  taken) plus `dueTime`, equals `dueAt`. It completes through a `TaskCompletionSource` created with
  `RunContinuationsAsynchronously`, so the case's continuation never runs inside the run's `CreateTimer` call,
  and a mismatch leaves it incomplete, so the case fails at its bound and never advances early. Neither the run's
  first wait nor a deadline timer can complete it: the first wait was registered inside the case's set, before
  arming; the deadline timer of the check whose verdict B4 applies was registered before that check invoked its
  reader, so before arming; and the next check's deadline timer is registered only after the next wait has
  completed, which needs the advance that follows the observation, and its instant, `min(a' + I + δ, cap)`, is
  not the next wait's. No real-time bound changes. The cases, from a scan of both classes at `9f4e3a1`, with
  line numbers of CircuitSessionRevalidationTests.cs unless another file is named:
  - `Provider_AfterARevocation_ShouldSignTheCircuitOutAtItsNextCheck` needs it. After the first check's `Valid`
    (:266), the advance at :272 is meant to bring the next wait, due at `validatedAt + 2I`, due. It arms between
    :265 and :266 and awaits before :272.
  - `Provider_ForAValidUser_ShouldCheckAgainOneIntervalAfterEachCheckStart` needs it. After the first check's
    `Valid` (:365), the advance at :374 is meant to bring the next wait, due at `anchor + I`, due, and the advance
    at :370 already follows the write. It arms between :364 and :365 and awaits before :370. The advance at :378
    follows the second check's recorded call (:375), so it concerns that check's deadline timer, which the rule
    does not count.
  - `Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval`
    needs it. After the snapshot's `Valid` (:678), the advance at :688 is meant to bring the next wait, due at
    `checkStart + I`, due, and the advance at :683 already follows the write. It arms before the release at :677,
    completes its existing release steps, the one at :678 included, and only then awaits the observation; it makes
    the advance at :683 only after the observation has completed. This is the case that timed out once at :690
    during the servicing; the cause of that
    timeout stays unknown.
  - `Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime` advances after such a write (:421,
    then :425) and does not need it: :425 stops one minute before the next wait's instant, `validatedAt + 2I`, and
    is meant to bring nothing due, since :427 asserts that no second read happened. The next wait is registered no
    earlier than the clock read that computed its remaining time, so an advance that lands between the two can
    make it later, never earlier: the fake clock anchors a relative due time at registration (section Review
    response, re-review r19).
  - `Provider_AfterFailedSignInsLockTheUserOut_ShouldKeepTheCircuitSignedIn` (:328),
    `Provider_BeforeTheCheckIsDue_ShouldNotReadTheStore` (after :228) and
    `Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime` (after :459): a `Valid` is
    applied and no advance follows it, so the rule does not apply.
  - Every other advance in the class brings due a first wait registered inside the case's own set, or a deadline
    timer registered before the call the case has awaited, or follows a set that starts no run; none follows a
    `Valid` that B4 applies. The three cases that use a `TestThread` (the late-invalid case, its holder variant
    and the disposal-discard case) never advance the clock. `CircuitStateWriteTests` advances it nowhere: its
    clock calls are reads (CircuitStateWriteTests.cs:65, :127, :198, :458, :567).
  - The ProviderLogs case, as R1's option (a) makes it: its one advance brings due its run's first wait,
    registered inside its set, so the rule does not apply.
  - `DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck` (Phase 4): the rule applies to it when it is written,
    not in this round.

  How each behaviour is shown, and what stays UNVERIFIED (line numbers of CircuitSessionRevalidationTests.cs at
  `9f4e3a1` unless another file is named):
  - (i) By the observation, in the three cases that need it. An observation that never completes is a
    stop-and-report for the coder: the match condition is not loosened.
  - (ii) By the source reading in section Review response, re-review r19, not by a test: it holds except while
    the fake clock's wake loop is already running. In CircuitSessionRevalidationTests and CircuitStateWriteTests,
    no case's outcome on the code under test depends on it. What depends on it there is what these checks can
    catch; on the code under test each of them holds either way:
    - on (ii), the checks, on the line after an advance that stops one second before a deadline, that the read's
      token is still live: :377-380 (the one that the Phase 3 code review's F7 names), :532-534, :861-862 and
      :1750-1752. Each catches a deadline that falls earlier, and only if (ii) holds;
    - on (ii) and (iii) together, both running inside the advancing call, the point-in-time checks, right after
      an advance that stops short of an instant, that no further read happened or that the state is unchanged:
      :223-226, :370-372, :425-427, :456-457, :535, :626-627, :683-686, :728-729, :863, :1248-1249 and :1753.
      Each catches a wait that falls due early.
    On the same shared session host, the outcomes of two checks do depend on (ii):
    SessionVerdictServiceTests.cs:467-468 and CookieSessionRevalidationTests.cs:351-352 each assert, on the line
    after `_host.Clock.Advance(OneSecond)` and with no await between, that a token is cancelled. Their passing
    runs are consistent with (ii) and do not prove it.
  - (iii) Only by its effect: each case's own await, within the real-time bound, of a notification, a recorded
    read or a log record shows that the continuation ran by then, without needing it to run inside the advancing
    call. Where and when it runs is not shown and stays UNVERIFIED (Phase 1, the run-await rule).

  So no case relies on (ii) or (iii) where the plan says none may: the run-await rule rests on its first step
  only, as it says, and no ordering claim rests on elapsed real time. Verification: Phase 3's Validation commands
  and the tester's /gate on the round's HEAD, which show the cases green with the observation in place; the
  round's two runs with a forced gap (H48), which are expected to show the three cases red without the
  observation and green with it; and code review, which checks that each of the three cases arms, releases,
  awaits and advances in that order, and that the member completes only after `Clock.CreateTimer` has returned
  and only for the matching call. What that cannot show: that the ordering gap caused the earlier timeout, or
  that the scheduler allows the interleaving without a forced gap; where and when the continuation in (iii) runs;
  and that no other interleaving can still time a case out. A green run, or many, does not prove that a race is
  absent.

"The sign-out setup" means: an overdue principal is set, its read hangs, the user is deleted, and the read is
released, so the run applies anonymous in its own continuation, outside the test's release call; that it runs
on another thread than the test's is UNVERIFIED (Phase 1, the run-await rule, names what settles it). Delivery
cases that need no run use completed, unauthenticated states, told apart by a claim.

`CircuitStateWriteTests` (shared session host; H2; no seam in `src/`):

- `Provider_WhenAnInvalidVerdictIsApplied_ShouldStartNoRunAndALaterStateSetShouldStartOne` (change 10: after
  the sign-out setup, the recorded in-lock reads are [the set's, the verdict's]; the test awaits run A's task,
  captured right after the first set, and only then reads `CurrentRun` (B11, the second way): a completed
  task, and not run A's task, so run A's sign-out write stored one (B11, r6 R1); one store read; then a
  subscriber is attached and a fresh state set adds one in-lock read; the subscriber records `CurrentRun` when
  that set's own delivery reaches it, and `CurrentRun`, read right after that set (the first way), is the same
  task, which has not completed, and no read beyond the setup's has happened: a run that waits for its due
  time; so the set stored its run's task, and before it delivered (r6, R1; r7, O1))
- `Provider_WhenASubscriberSetsAStateFromInsideANotification_ShouldNotDeadlockAndShouldDeliverItAfterwards`
  (the sign-out setup, with a subscriber that sets a new principal when it receives anonymous; the subscriber
  records that the lock was not held; the nested write's in-lock read is recorded on the subscriber's thread
  after the verdict's; the nested call returns without raising, and the subscriber records `CurrentRun` right
  after it (B11, the first way: run A's sign-out write stored before it delivered); notifications [anonymous,
  new]; the recorded task, the new state's run, has not completed, and no read beyond the setup's has
  happened: it waits for its due time; after awaiting run A's task, the test reads `CurrentRun` again: still
  the recorded task, so run A's store came before its delivery and nothing stored after it (r6, R1))
- `Provider_WhenAStateIsSetWhileAVerdictIsBeingApplied_ShouldWaitForTheLockAndKeepTheNewerState` (the
  external-writer race: the sign-out setup with `BlockNextReadUnder(providerLock)` armed before the release,
  so `Entered` shows B4's clock read blocked on a thread that holds the lock; `SetAuthenticationState(newer)`
  runs on a dedicated thread, observed blocked while the read is still held, with newer an unauthenticated
  state told apart by a claim, so that it starts no run: its set may overlap run A's after-lock store, where
  `CurrentRun` cannot capture a run (the run-await rule, Y1); the read is released; the writer thread's
  `Completion` completes successfully; the recorded in-lock reads are [the verdict's, the writer's], on those
  two threads; the final state is the newer one, and no anonymous notification follows it)
- `Provider_WhenAStateIsSetWhileANotificationIsBeingDelivered_ShouldDeliverTheNewerStateAfterIt` (the
  notification-order race: the sign-out setup, with a subscriber attached after the first set that records at
  exit and blocks on its first notification, the run's anonymous; `SetAuthenticationState(newer)` runs on a
  dedicated thread, whose in-lock read is recorded and whose `Completion` completes successfully without the
  subscriber having been called for it; releasing the subscriber yields records [anonymous, newer] and the
  newer state)
- `Provider_WhenTwoStatesAreSetDuringOneDelivery_ShouldDeliverOnlyTheNewest` (the same, with two sets during
  the blocked delivery: two more in-lock reads recorded; records [anonymous, newest]; the middle state is never
  raised)
- `Provider_WhenAStateIsSetAtTheEndOfADelivery_ShouldStillDeliverIt` (the exit race, B10: state S1 is set on a
  dedicated deliverer thread; its subscriber blocks inside the raise of S1; a dedicated holder thread enters
  the provider's lock, re-entrantly usable as Learn's Lock remarks and `Lock.Enter` describe; the subscriber is
  released and sets an exit signal as its last act; the test awaits that signal and only then observes the
  deliverer thread blocked at the lock, that is, at its check-and-release section; the holder, still holding
  it, sets S2, whose in-lock read is recorded on the holder's thread and which returns without raising; the
  holder releases the lock; the deliverer raises S2; records [S1, S2]; the holder's and the deliverer thread's
  `Completion`s complete successfully (J5); a third set from another thread is then raised by that thread, so
  the role was released)
- `Provider_WhenASubscriberThrowsDuringADelivery_ShouldStillDeliverTheNewerStateAndRethrowAfterwards` (the
  exception path, B10. Theory: the subscriber throws once; it throws on every raise. S1 is set on a dedicated
  thread; inside the raise of S1, before throwing, the subscriber has S2 set on a second dedicated thread,
  whose `Completion` completes successfully without raising; the deliverer catches, raises S2, releases the
  role, and then rethrows from the S1 call, which the test asserts from the first thread's `Completion`: the
  exception itself, or an `AggregateException` of two; records [S1, S2]; the state is S2; a third set is raised
  by its own thread)
- `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun` (B6: the sign-out
  setup with a subscriber that throws on anonymous, and no other write during that delivery; the subscriber's
  records show exactly one anonymous raise; exactly one Error 3201, carrying that exception; the run's task
  completes; the state stays anonymous)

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
scope's disposal cancels it before anything is due. That holds on the shared host, whose clock is real, so a
run is a full interval of real time from due. On the shared session host the scope's disposal may lag behind
the client's call, with no bound on the lag (UNVERIFIED; Phase 1, the session-host request rule), and that rule
keeps the lag from mattering for runs that a page starts: no request accepted with a signed-in principal
renders a component on that host or a host derived from its factory, and the two re-execution cases that must
render one each run on a session host of their own, whose clock nothing advances after the render (N1, Y1).
Runs that a case starts directly on a provider are awaited by that case after it disposes the provider's scope
(Phase 1, the run-await rule), so no run of either kind reaches a later case on that host.

---

## Phase 4: The demo account — marker, one transaction, lockout off, deletion while serving

### Files

- `src/Envanex.Infrastructure/Identity/DemoAccountMarker.cs` — created.
- `src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs` — modified. Signature unchanged. The lifecycle
  below. The remarks (:9-27) are rewritten for the marker, deletion, the one transaction and lockout; the
  accepted race now covers seeder against seeder only; the password line notes it is pending OQ-1.
- `src/Envanex.Infrastructure/Identity/IdentityService.cs` — modified:
  - the condition at :82 becomes `user.LockoutEnabled && user.LockoutEnd > _timeProvider.GetUtcNow()`.
    `AccessFailedAsync` still writes `LockoutEnd` on a non-lockable user (AR-C4), so without this EventId
    1002 claims a lockout that `IsLockedOutAsync` denies (R2 S4);
  - the call at :90 keeps its result: when `ResetAccessFailedCountAsync` does not succeed, the method returns
    `AuthErrors.InvalidCredentials` at once, before `GetRolesAsync` (:96), so neither door issues a token or a
    cookie (H12). The success path's call order is unchanged, so IdentityServiceTimingOrderTests' order
    assertions still hold.
- `src/Envanex.Infrastructure/Identity/RefreshTokenService.cs` — modified: `IssueAsync` (:50-68) classifies
  the foreign-key failure (section Deletion while serving; below) and logs EventId 2004.
- `tests/Envanex.IntegrationTests/Fixtures/DemoSeederProvider.cs` — created: the provider-building helper now
  private at DemoAccountSeederTests.cs:274-297, shared, with an optional failure.
- `tests/Envanex.IntegrationTests/Fixtures/FailingDemoUserManager.cs` — created, with `DemoSeederFailure`,
  `DemoSeederStep` and `DemoSeederFailureKind` (the `CountingUserManager` pattern).
- `tests/Envanex.IntegrationTests/Fixtures/DeletingIdentityService.cs` — created.
- `tests/Envanex.IntegrationTests/Fixtures/InterferingUserManager.cs` — created, with `InterferencePlan`,
  `InterferencePoint` and `Interference` (the `CountingUserManager` pattern, registered the way
  IdentityServiceTimingOrderTests.cs:194 registers it).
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

// ServingWriteBefore: before calling base, commits a wrong-password AccessFailedAsync on the same user
// through a UserManager from a scope of its own (a serving process, in effect), then calls base on the
// entity the boot read.
internal enum DemoSeederFailureKind { IdentityResultFailure, Exception, ServingWriteBefore }

internal sealed class DemoSeederFailure
{
    public DemoSeederFailure(DemoSeederStep step, DemoSeederFailureKind kind, int callNumber = 1);
    public bool Armed { get; set; }                       // true until a test disarms it to retry on the same provider
}

internal sealed class FailingDemoUserManager : UserManager<EnvanexUser>
{
    // The CountingUserManager constructor, plus DemoSeederFailure and IServiceScopeFactory. For
    // IdentityResultFailure and Exception, each override delegates to base first; when armed for its step
    // and call number, it then returns IdentityResult.Failed with the code "InjectedFailure", or throws
    // InvalidOperationException. The real write has happened by then. For ServingWriteBefore, see above.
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

internal enum InterferencePoint { BeforeAccessFailed, BeforeResetAccessFailedCount }
internal enum Interference { DeleteUser, CommitAccessFailedFromAnotherScope }

internal sealed class InterferencePlan
{
    public InterferencePlan(string email, InterferencePoint point, Interference interference);
    public bool Armed { get; set; }                       // true until a test disarms it; a disarmed plan interferes with nothing (G2)
    public string? StoreOutcome { get; }                  // what base returned: "Succeeded", the IdentityError codes, or the exception type
}

internal sealed class InterferingUserManager : UserManager<EnvanexUser>
{
    // The CountingUserManager constructor, plus InterferencePlan and IServiceScopeFactory. While the plan
    // is armed, for the plan's user and point only, performs the interference through a UserManager from a
    // scope of its own, then calls base and records what it returned or threw in StoreOutcome before
    // passing it on. Disarmed, it only delegates.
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
| true | marked, Viewer or no role | none, or each Viewer or no role | Roles; then one transaction, only if something is to be written: delete each other marked account, then set lockout off if on, then add `Viewer` if missing; commit. Password unchanged (OQ-1) |
| false | never read | none | Roles only (today's outcome) |
| false | never read | one holds a role other than `Viewer` | `DemoAccount.HasOtherRoles` naming it, nothing written, roles included |
| false | never read | each Viewer or no role | Roles; then one transaction: delete each; commit |

**Order** (F11, G3). Inside the transaction the deletions of other marked accounts come first, and the
configured account's steps follow in one fixed order: create, mark, lockout off, add `Viewer`, each only when
its row of the table calls for it. The order changes no end state, since one transaction holds all of them,
and deleting first frees any user name or email an old account still holds before the insert.

**Lifecycle transaction** (H3).

- It holds every lifecycle write of one boot: `DeleteAsync` of each other marked account (enabled) or of
  each marked account (disabled), and `CreateAsync`, `AddClaimAsync(marker)`, `SetLockoutEnabledAsync(false)`
  and `AddToRoleAsync(Viewer)`.
- It does not hold `IdentityRoleSeeder.EnsureRolesAsync`, which opens its own scope (IdentityRoleSeeder.cs:25),
  runs after the read phase and commits on its own before the transaction begins; roles are structural and
  idempotent. It does not hold the read phase, so a serving write can land between the two (section
  Deletion while serving, the seeding-boot row, H14).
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

**Seeder against seeder** (OQ-9, kept apart from the above). Two boots in the lifecycle at once: the loser
fails, either on `UserNameIndex` or `EmailIndex` after its insert waits on the winner's uncommitted key, or
earlier with `DuplicateEmail` when its `UserValidator`'s read waits and then sees the winner's row, or with a
delete that finds nothing; which happens is UNVERIFIED. Either way its transaction rolls back, its boot
fails, and the next boot converges. Accepted as today (roadmap :206), decided in 7c with the restart model.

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

**The credential check's own writes** (H12). `IdentityService` returns `InvalidCredentials` when
`ResetAccessFailedCountAsync` does not succeed. By reading, UNVERIFIED: a lost update on a deleted or changed
row returns `IdentityResult.Failed` (`ConcurrencyFailure`) and leaves the user Modified in the request's
context; nothing later in the request saves that context after the early return, because the REST handler
stops on the failure (LoginCommandHandler.cs:41-45) and the form door returns before `FindByIdAsync`
(CookieSignInService.cs:59-64). The wrong-password path is unchanged: it reaches no later save. The
`DeletionWhileServingTests` theories keep the two causes apart (H12) and record the store's outcome
(`InterferencePlan.StoreOutcome`) in the test output. A later sign-in with no new conflict succeeds; the plan
states no guarantee that the failure happens only once in real use. The stop rule of section Deletion while
serving applies.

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
- `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot`
  (H14, `ServingWriteBefore`; named for what its rows show (J4). Theory, each row set up so that the failing
  step is the boot's first write on that account's row (G3): a disabled boot's `Delete` of the only marked
  account, which holds `Viewer`; an enabled boot's `LockoutOff` on the marked account at `Demo:Email`, which
  holds `Viewer` with lockout on, so no `AddToRole` follows; an enabled boot's `AddToRole` on the marked
  account at `Demo:Email`, which holds no role with lockout already off, so no `LockoutOff` precedes it. No
  other marked account exists in any row. The reason for these setups: a transaction holds the exclusive lock
  on data it modifies until it completes, regardless of the isolation level (Learn, SET TRANSACTION ISOLATION
  LEVEL), and the serving write runs from a scope of its own while the boot waits for it inside the override;
  had the boot already written that row, each would wait on the other. Asserts: the step's failure code
  (`DeleteFailed`, `LockoutUpdateFailed`, `AddToRoleFailed`), its message carrying the Identity code the store
  returned (expected `ConcurrencyFailure`, UNVERIFIED); the boot committed nothing, so the account is as the
  serving write left it; then a new normal provider's boot, with no new conflict, succeeds and converges. With
  no earlier write in the boot, these rows do not exercise the rollback, and M21 is not bound to them)
- `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext` (G5: in one scope, resolve
  `UserManager<EnvanexUser>`, `IUserStore<EnvanexUser>` and `EnvanexIdentityDbContext`; the store is the same
  scoped instance the manager was built with; cast it to
  `UserStore<EnvanexUser, IdentityRole<Guid>, EnvanexIdentityDbContext, Guid, IdentityUserClaim<Guid>, IdentityUserRole<Guid>, IdentityUserLogin<Guid>, IdentityUserToken<Guid>, IdentityRoleClaim<Guid>, IdentityUserPasskey<Guid>>`
  and assert its `Context` is the scope's context. Learn shows `public TContext Context { get; }` on that
  ten-parameter type, which the four- and nine-parameter `UserStore` types derive from. Which closed type
  `AddEntityFrameworkStores<EnvanexIdentityDbContext>` registers is advisor reading of the framework source at
  v10.0.0, not at the 10.0.16 that Envanex.Web ships since `a464ee3`, and not re-read (H47); not a record
  (IdentityEntityFrameworkBuilderExtensions.cs:49-66 registers the ten-parameter store
  when the context derives from the nine-parameter `IdentityDbContext`, which `EnvanexIdentityDbContext` does
  through IdentityDbContext.cs:49, :77 and :111); UNVERIFIED. If the cast throws `InvalidCastException`, the
  coder stops and reports)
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
  `V + I - 1 s`, the documented window; rejected at `V + I`, with Information 3101 carrying the verdict
  `UserMissing` (Z2). Its positive control and its request at `V + I - 1 s` go to `GET /favicon.png` (Phase 1,
  the session-host request rule, N1) and answer 200 with no clearing `Set-Cookie` and no 3101)
- `DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck` (deciding test, circuit, provider level; the
  registration rule, Phase 1 after the run-await rule, applies to it when it is written, if it falls within
  that rule's scope; it is not part of the coder round after the section Revision after Phase 3, H47)
- `DemoDisable_ShouldRefuseTheDemoRefreshToken` (`POST /api/auth/refresh` answers 200 before and 401 after)
- `DemoDisable_ShouldRefuseNewSignInsThroughBothDoors` (both doors succeed before; after, the API answers 401
  and the form 200 with `#login-error` and no auth cookie)
- `DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime` (on the shared, real-clock host: a
  read with the demo's access token answers 200 before and after the disable, and the token's `exp - iat`
  equals the host's `Jwt:AccessTokenMinutes`. The expiry is AuthPipelineTests.cs:92's case)
- `Deletion_ShouldRefuseTheUsersRefreshToken` (the framework's deletion case for the refresh token)

`DeletionWhileServingTests`. Each case uses a user of its own. Hosts: for the first case, a host from
`_fixture.WebApplicationFactory.WithWebHostBuilder` whose `ConfigureTestServices` registers `IdentityService`,
maps `IIdentityService` to `DeletingIdentityService` and adds a `CapturingLoggerProvider`; for the form-door
deletion case, a host derived the same way from the session host's factory, so it shares the session host's
clock and the test can make the cookie due; for the theories and the follow-up sign-in, a host of the case's
own from the shared factory whose `ConfigureTestServices` registers `UserManager<EnvanexUser>` as
`InterferingUserManager` and the case's `InterferencePlan` as a singleton. The stop rule of section Deletion
while serving applies to every case.

- `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail`
  (also asserts Information 2004 with the user id, F10)
- `LoginForm_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldIssueACookieThatItsFirstDueRequestRejects`
  (H13: the form answers the sign-in redirect with an auth cookie, expected by the mechanism above and
  UNVERIFIED; the cookie's claims are written to the test output as this interleaving's observation only; the
  clock advances past the interval; the first request with the cookie answers 302 to `/login` and clears it.
  If no cookie is issued, the stop rule applies)
- `LoginApi_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldAnswer401WithTheInvalidCredentialsDetail`
  (Theory, H12: `BeforeAccessFailed` with `DeleteUser`, after a wrong password; `BeforeResetAccessFailedCount`
  with `DeleteUser`, after one wrong password and then the right one; `BeforeResetAccessFailedCount` with
  `CommitAccessFailedFromAnotherScope`, likewise. Asserts 401 with the invalid-credentials detail, no 500, and
  no refresh-token row for the user; writes `StoreOutcome` to the test output)
- `LoginForm_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldShowTheLoginErrorAndSetNoCookie`
  (the same Theory at the form door: 200 with `#login-error`, no auth cookie, no 500)
- `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs` (H12, G2: on a user and a
  host of its own, with an armed plan `BeforeResetAccessFailedCount` with `CommitAccessFailedFromAnotherScope`,
  it first reproduces the refusal through the API: one wrong password, then the right one answers 401, and
  `StoreOutcome` is recorded. It then sets `Armed = false` and signs in through the API on the same host with
  the right password: 200. This shows only that sign-in works again when no new conflict occurs)

### Validation

```
dotnet build -warnaserror
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.DemoAccountSeederTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.IdentityServiceTests
dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~Envanex.IntegrationTests.Identity.IdentityServiceTimingOrderTests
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
   Playwright checks for the sign-in flow. 7c carries the first deploy, and everything after 7c
   ships continuously. Known gaps that name PR 7 without a slice close in 7b or 7c; 7a closes only
   the rows that name it.
   ```

3. Row :173: text verbatim; its "Closes in" cell becomes `PR 7c — **blocker on the deploy**`.
4. Row :174 becomes:

   ```
   | **BLOCKER — the demo account's lifecycle is not yet fully driven by configuration.** Closed in PR 7a: the demo account is the account carrying the `envanex:demo_account` claim, and an unmarked account at `Demo:Email` is never adopted or deleted; `Demo:Enabled=false` deletes every marked account in one transaction, so both sign-in doors and its refresh tokens refuse it at once, its cookies at their next due request and its circuits at their next check, within `Auth:Session:RevalidationInterval + Auth:Session:ValidationDeadline`; an issued access token stays valid until its expiry, `Jwt:AccessTokenMinutes` after issue. Open: `Enabled=true` must set the configured password on an existing account, pending the password decision (OQ-1 of the PR 7a plan); and the circuit half of the revocation is tested at provider level only, its live verification is 7b's `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline` for the demo disable. **Must be closed before the demo goes public.** | PR 7b — **blocker on the deploy**; 7a closed the parts listed |
   ```

5. Row :175 becomes:

   ```
   | **BLOCKER — session revalidation: the cookie half is closed, the circuit half is not yet verified live.** Closed in PR 7a and tested end to end on the cookie: `OnValidatePrincipal` checks, on the first request `Auth:Session:RevalidationInterval` after the session's last validation, that the user exists and that its security stamp and role set are unchanged, under `Auth:Session:ValidationDeadline`, failing closed; the cookie expires `Auth:Session:IdleTimeout` after its last renewal and ends `Auth:Session:AbsoluteLifetime` after sign-in; a lockout from failed sign-ins ends no live session, by decision of 2026-10-23 (ADR 0009). A deletion, stamp change, role change or demo disable that is still in the store when the check reads it reaches every cookie request within `RevalidationInterval + ValidationDeadline` (`CookieSessionRevalidationTests`; ADR 0009 states the bound exactly). Implemented in PR 7a and tested at provider level only: the circuit's provider is the one write point for its authentication state and signs the circuit out within the same bound for such a change, on a clock anchored to the session's last validation (`CircuitSessionRevalidationTests`, `CircuitStateWriteTests`). Open, PR 7b: the live verification, `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline`, `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`, `LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound`, `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` and `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall`. **Must be closed before the first public deploy.** | PR 7b — **blocker on the deploy**; 7a closed the cookie half |
   ```

6. Row :204 becomes:

   ```
   | The shared demo account could be locked out by anyone: five wrong passwords locked it for 15 minutes, across any number of client addresses. Its password is public, so lockout protects nothing on it (pending the password decision, OQ-1 of the PR 7a plan). Closed in PR 7a: lockout is off for the marked demo account, and a wrong password on a lockout-disabled account no longer logs EventId 1002 | PR 7a — closed |
   ```

7. Row :205: text verbatim; its "Closes in" cell becomes `PR 7c, with the first deploy`.
8. Row :209: text verbatim; its "Closes in" cell becomes `PR 7c — before the first deploy`.
9. Row :210: "its design phase is described under PR 7 above" becomes "its design phase opens PR 7b, as
   described under PR 7 above"; its "Closes in" cell becomes `PR 7b — design phase first`.
10. Three rows inserted directly above the **Residual risks of the agent guards** row (:214):

   ```
   | `/pr` does not gate query-only db-reviews. Its precondition 7 requires `db-review` files only when a plan answers **Touches schema?** with yes or a changed path lies under `db/`, `src/Envanex.Infrastructure/Migrations/` or `src/Envanex.Infrastructure/Persistence/`. A phase that adds or changes a production query elsewhere, as PR 7a's phases 1 to 4 do under `Identity/` and `Web/Authentication/`, is reviewed because its plan requires it, and the human checks those verdicts by hand before `/pr` (the PR 7a plan, section DB review) | its own chore — make precondition 7 read a plan's DB review section |
   | A refresh-token rotation that races the deletion of its user, as a demo-disable boot overlapping a still-serving process can produce, may fail its save on the child row's foreign key rather than on the parent's concurrency check that `RotateAsync` handles, and answer 500 for that one request. Which of the two EF Core reports is not established. By reading, a sign-in's token insert, a rotation and a logout can also deadlock with that deletion, and a request that SQL Server picks as the victim answers 500. The family is deleted with the user either way, so no access is extended. PR 7a handles the two sign-in doors and token issue for a deletion that has already committed | PR 7c, with the restart model and the retry strategy |
   | A demo-disable boot that meets a serving write to the demo account between its read and its write (a wrong password against the public demo email, or a reset of the failed-access count), or that SQL Server picks as the victim of a deadlock with a request on that account, fails as a whole and rolls back every write, so the demo account stays usable until a later boot succeeds; the next boot completes only if no new conflict occurs (the PR 7a plan, section Deletion while serving) | PR 7c — its verification of a successful disable covers it |
   ```

11. Row :181 (no refresh-token pruning job): this text follows "grows without bound", and its "Closes in" cell stays
    (H51):

   ```
   . The demo account gathers a row per API sign-in and refresh too, and disabling the demo deletes them all in one statement. With thousands of them SQL Server may lock the whole table until that boot commits, so count them before a disable
   ```

12. Row :61 (`fix(domain)`): its status cell becomes `done (#19)`.
13. Row :206 (two hosts that start at once) becomes the row below, in the commit that records the branch review
    (H53):

   ```
   | The demo account's lifecycle is not safe against two hosts starting at once, whether they create the account, correct it or delete it. The loser fails its boot and the next boot converges; two enabled boots with different `Demo:Email` values can both succeed, and two marked accounts then exist until the next boot. An App Service overlapped restart or slot swap can briefly run two processes even on one instance. Accepted while production is a single instance | PR 7c, with the restart model |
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

Each step runs against the phase's committed code: through `/mutate`, which the human invokes, or in a coder
turn the human starts for it, which calls the two scripts directly and never invokes `/mutate` (mutate
SKILL.md:48). Logs go to `TestResults/feat-pr7-session-security/mutations/<ID>.txt`. Rules as
`.claude/skills/mutate/SKILL.md`. "Observed" stays `pending` until the planner fills it from the step's logs,
as H21 sets out.

| ID | Step | File | Mutation | Expected red | Observed |
|---|---|---|---|---|---|
| M1 | S1 | `SessionVerdictService.cs` | Drop the role-set comparison | `CheckAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged`, `CheckAsync_AfterARoleIsAdded_ShouldBeRolesChanged` | Red 2 of 26: both named tests, each a Shouldly assertion on `check.Verdict` (`M1.txt`) |
| M2 | S1 | `SessionVerdictService.cs` | Create the deadline source after invoking the reader, with a relative `ValidationDeadline` from that instant | `CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded` | Red 5 of 26 (`M2.txt`). The named test fails with a `TimeoutException` from its own real-time bound, not a Shouldly assertion; caught under H19. Also red: `CheckAsync_WithAnAnchoredDeadline_ShouldStopWaitingThereRatherThanAfterValidationDeadline` and `CheckAsync_WhenTheCheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapWithLifetimeExceeded` (`TimeoutException`); `CheckAsync_Logs_ShouldCarryTheUserIdAndNeverTheEmail` and `CheckAsync_WhenTheStoreThrows_ShouldReturnStoreFailedAndLogTheErrorWithItsException` (`ObjectDisposedException`). As applied, the deadline source is created with `Timeout.InfiniteTimeSpan` before the reader is invoked, and `deadlineSource.CancelAfter(_options.ValidationDeadline)` follows the invocation |
| M3 | S1 | `SessionVerdictService.cs` | Hand the reader the caller's token, not the linked one | `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` | Red 2 of 26 (`M3.txt`): the named test (Shouldly, `read.Token.CanBeCanceled`) and `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded` (a `TimeoutException` from its own 10 s bound). `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope` stayed green, the gap f20b8c1 closes; M3-rerun shows it closed |
| M4 | S1 | `SessionVerdictService.cs` | Classify an exception after the deadline fired as `StoreFailed` (swap C7's clauses 2 and 3) | `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded` | Red 8 of 26 (`M4.txt`), each a Shouldly assertion on the verdict, which was `StoreFailed` in all eight: the named test and, in the log's order, `CheckAsync_WithAnAnchoredDeadline_ShouldStopWaitingThereRatherThanAfterValidationDeadline`, `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope`, `CheckAsync_Logs_ShouldCarryTheUserIdAndNeverTheEmail`, `CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded`, `CheckAsync_WhenTheStoreIgnoresItsTokenAndHangs_ShouldReturnDeadlineExceededAtTheDeadline`, `CheckAsync_WhenTheCheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapWithLifetimeExceeded` and `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline`; each expected `DeadlineExceeded`, the span case `LifetimeExceeded`. As applied, C7's clause 2, the `if (deadlineToken.IsCancellationRequested)` branch, is removed instead of swapped with clause 3 |
| M5 | S1 | `SessionVerdictService.cs` | Take `ValidatedAt` from a clock read after the read returns | `CheckAsync_ShouldReportTheCheckStartFlooredToTheSecondAsValidatedAt` | Red 1 of 26: the named test, a Shouldly assertion on `check.ValidatedAt` (`M5.txt`) |
| M6 | S1 | `SessionVerdictService.cs` | Ignore `latestVerdictAt` (always `t_c + ValidationDeadline`) | `CheckAsync_WithAnAnchoredDeadline_ShouldStopWaitingThereRatherThanAfterValidationDeadline` | Red 2 of 26 (`M6.txt`). The named test fails with a `TimeoutException` from its own real-time bound, not a Shouldly assertion; caught under H19. Also red: `CheckAsync_WhenTheAnchoredDeadlineHasAlreadyPassed_ShouldReturnDeadlineExceededWithoutReadingTheStore`, a Shouldly assertion (`check.Verdict` was `Valid`, not `DeadlineExceeded`) |
| M3-rerun | S1 | `SessionVerdictService.cs` | As M3, on f20b8c1's code: hand the reader the caller's token (code review r2, F7) | `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` (:461), `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded` (a `TimeoutException` at :408 after its 10 s bound), `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope` (:656, not :645, :647, :654 or :658); exactly 3 of 26 | Red 3 of 26 (`M3-rerun.txt`), exactly the three tests in Expected red: :461 and :656 Shouldly assertions, :408 a `TimeoutException` from its own 10 s bound; the other 23 green |
| S1-fix-A | S1 | `SessionStateReader.cs` | The reader ignores its token: `.FirstOrDefaultAsync(ct)` becomes `.FirstOrDefaultAsync(CancellationToken.None)` at :40 (code review r2, F7) | `ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException` (SessionStateReaderTests.cs:92) and `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope` (SessionVerdictServiceTests.cs:656); exactly 2 of 31 | Red 2 of 31 (`S1-fix-A.txt`), exactly the two tests in Expected red, both Shouldly assertions (:92 and :656); the other 29 green |
| S1-fix-B | S1 | `SessionVerdictService.cs` | The check swallows the caller's cancellation: :165-174 become `if (cancellationToken.IsCancellationRequested) { return new SessionCheck(SessionVerdict.StoreFailed, validatedAt, applyBefore); }`, which neither throws nor logs (code review r2, F7) | `CheckAsync_WhenTheCallersTokenIsCancelled_ShouldThrowOperationCanceledException` (:595); exactly 1 of 26 | Red 1 of 26 (`S1-fix-B.txt`), the test in Expected red, a Shouldly assertion (:595); the other 25 green |
| M7 | S2 | `SessionCookieValidator.cs` | Remove the not-due early return | `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie` | Red 4 of 27 (`M7.txt`; M7.txt's line 83 holds an auth-cookie value, quoted nowhere, H32), each a Shouldly assertion: the named test (:117) and, in the log's order, `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` (:244), `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce` (:541) and `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater` (:685) |
| M8 | S2 | `SessionCookieValidator.cs` | Accept every verdict | `Cookie_AfterARevocation_ShouldRedirectToLoginAndClearTheCookieAtTheNextDueRequest` | Red 10 of 27 (`M8.txt`), each a Shouldly assertion: the named Theory's four cases (:169) and, in the log's order, `BlazorHubRequest_WithARevokedSessionPastTheInterval_ShouldReachTheHubAnonymous`'s two cases (:878), `Cookie_WhenTheStoreThrows_ShouldRejectTheSessionAndStillServeTheErrorPage` (:379), `StaticAssetRequest_WithARevokedSessionPastTheInterval_ShouldServeTheAssetAndClearTheCookie` (:896), `CookieLogs_ShouldCarryTheUserIdAndNeverTheEmail` (:913) and `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater` (:695). As applied, only `check.Verdict == SessionVerdict.Valid &&` is removed from the condition that applies a verdict, so any verdict applied before `ApplyBefore` is accepted as a `Valid` one is, and M10's clock re-check stays: that is the difference from "Accept every verdict" |
| M9 | S2 | `SessionCookieValidator.cs` | Remove the per-request local check | `Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore` | Red 1 of 27 (`M9.txt`): the named test, a Shouldly assertion (:251) |
| M10 | S2 | `SessionCookieValidator.cs` | Remove the clock re-check after the verdict | `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` | Red 2 of 27 (`M10.txt`), each a Shouldly assertion: the named test (:780) and `Cookie_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldRejectTheSessionWithDeadlineExceeded` (:838). The second frame of each red's stack trace in the test file, :797 and :856, the closing brace of each case's `finally`, is the same failure |
| M11 | S2 | `JwtAuthenticationExtensions.cs` | Set `cookie.TimeProvider = TimeProvider.System` in the `AddCookie` callback | `CookieOptions_ShouldUseTheHostsTimeProvider` | Red 3 of 27 (`M11.txt`), each a Shouldly assertion: the named test (:97) and, in the log's order, `Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored` (:287) and `Cookie_OnceDue_ShouldReadOnceAndRenewWithTheCheckStartAsValidatedAt` (:148) |
| S2-abort | S2 | `SessionCookieValidator.cs` | Catch the request's `OperationCanceledException` around `CheckAsync` and return without rejecting the principal (H25; Phase 2 code review, P1) | `CookieEvents_WhenTheRequestIsAbortedDuringTheCheck_ShouldThrowOperationCanceledExceptionAndNotRejectThePrincipal` alone; every other case of the run stays green, `Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession` included | Red 1 of 27 (`S2-abort.txt`): the named test alone, a Shouldly assertion at its null check (:499); the second frame of its stack trace in the test file, :512, the closing brace of the case's `finally`, is the same failure. The other 26 are green, `Cookie_WhenTheRequestIsAbortedDuringTheCheck_ShouldCancelTheReadAndNotRejectTheSession` included; the log names failing tests only, so this rests on its summary (Failed 1, Passed 26, Skipped 0, Total 27) |
| M12 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Remove the generation compare before applying a verdict | `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState`, `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun` | Red 2 of 57 (`M12.txt`), both a `TimeoutException`: the named tests (:1005, no 3204 for the user; :1106, the wait that ends the case) |
| M13 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Anchor a new generation's first check at the time of the set | `Provider_OnReconnectWithTheSamePrincipal_ShouldKeepThePrincipalsDueTime`, `Provider_ForANewCircuitWithAnOlderValidatedAt_ShouldCheckAtThePrincipalsDueTime`, `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`, `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline` | Red 18 of 57 (`M13.txt`), each a `TimeoutException`, because no check starts when the case expects one: the four named tests (:430, :472, :507, :1743), eight more in the same file (:540, :739, :778, :827, :985, :1054, :1132, :1743), and six in CircuitStateWriteTests, all in their shared sign-out setup (W:654) |
| M14 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Pass `latestVerdictAt: null` (deadline from each check's start) | `Provider_WhenTheStateIsSetRepeatedlyDuringAHungCheck_ShouldStillSignOutByTheFirstChecksDeadline`, `Provider_ForAnOverduePrincipal_ShouldCheckAtOnceWithTheRemainingDeadline` | Red 3 of 57 (`M14.txt`), each a `TimeoutException`, because no anonymous state is delivered in time: the named tests (:549, :1776) and `Provider_WhenTheStateIsSetRepeatedlyDuringASlowCooperativeCheck_ShouldStillSignOutByTheFirstChecksDeadline` (:1776) |
| M15 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | `SetAuthenticationState` writes state and generation without taking the lock | `Provider_WhenAStateIsSetWhileAVerdictIsBeingApplied_ShouldWaitForTheLockAndKeepTheNewerState` | Red 7 of 57 (`M15.txt`): the named test (W:231, one in-lock read instead of two), five more in CircuitStateWriteTests (W:83, W:171, W:343, and W:613 twice), and `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` (:994, a `TimeoutException`). As applied, a state set takes a lock of its own instead of none |
| M16 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Each writer raises its own notification right after its lock, without the delivery loop | `Provider_WhenAStateIsSetWhileANotificationIsBeingDelivered_ShouldDeliverTheNewerStateAfterIt`, `Provider_WhenTwoStatesAreSetDuringOneDelivery_ShouldDeliverOnlyTheNewest` | Red 6 of 57 (`M16.txt`): the named tests (W:607, both), both rows of `Provider_WhenASubscriberThrowsDuringADelivery_ShouldStillDeliverTheNewerStateAndRethrowAfterwards` (W:419, W:428), `Provider_WhenASubscriberSetsAStateFromInsideANotification_ShouldNotDeadlockAndShouldDeliverItAfterwards` (W:168), and `Provider_WhenAStateIsSetAtTheEndOfADelivery_ShouldStillDeliverIt` (W:329, a `TimeoutException` of the lock probe: the setting thread was never seen waiting) |
| M17 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Remove B4's in-lock time check | `Provider_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldSignTheCircuitOutWithDeadlineExceeded` (H49) | Red 1 of 57 (`M17.txt`): the named test (:834), a `TimeoutException`, because no anonymous state is delivered. The at-cap case stays green, as H49 explains |
| M17-cap | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | B4 turns a late `Valid` into `DeadlineExceeded` at the cap too: the `LifetimeExceeded` arm is removed (H49) | `Provider_WhenAValidVerdictIsAppliedAtTheCap_ShouldSignTheCircuitOutInstead` | Red 1 of 57 (`M17-cap.txt`): the named test (:790), whose 3202 text says `DeadlineExceeded` and not `LifetimeExceeded` |
| M24 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | The deliverer raises once and releases the delivery role without checking for a newer generation | `Provider_WhenAStateIsSetAtTheEndOfADelivery_ShouldStillDeliverIt` | Red 7 of 57 (`M24.txt`): the named test (W:339) and six more in CircuitStateWriteTests (W:165, W:239, W:419, W:431, and W:625 twice) |
| M25 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | On a subscriber's exception, release the role and rethrow at once | `Provider_WhenASubscriberThrowsDuringADelivery_ShouldStillDeliverTheNewerStateAndRethrowAfterwards` | Red 2 of 57 (`M25.txt`): both rows of the named test (W:419, W:431) |
| M26 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | Publish a pending state task as given and start a run that awaits it | `Provider_WhenTheStateTaskIsPendingAtTheSet_ShouldPublishAnonymousAtOnceWithoutAReadOrARun` | Red 3 of 57 (`M26.txt`): the named test (:1425), and the two cases of a pending task that completes after its latest verdict moment (:1467) or after the cap (:1501). As applied, the set publishes the pending task and a continuation sets its completed state, instead of a run that awaits it |
| M27 | S3 | `Program.cs` | Register the provider as `IHostEnvironmentAuthenticationStateProvider` after :55 | `StaticRender_ShouldWriteTheAuthenticationStateOnce`, `TheProvider_ShouldNotBeRegisteredAsAHostEnvironmentAuthenticationStateProvider` | Red 3 of 57 (`M27.txt`): the named tests, the first in both of its rows (:146) and the second (:103) |
| M29 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | B4 ignores the disposed flag | `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` | Red 1 of 57 (`M29.txt`): the named test (:1161), a `TimeoutException`: no 3205 for the user |
| M30 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | `Dispose` also increments the generation inside its lock | `Provider_WhenDisposedWhileAnInvalidVerdictWaitsForTheLock_ShouldDiscardItAndPublishNothing` (B4's order then writes 3204 in place of 3205) | Red 1 of 57 (`M30.txt`): the named test (:1161), a `TimeoutException`: no 3205 for the user |
| M31 | S3 | `RevalidatingIdentityAuthenticationStateProvider.cs` | B4's superseded discard stores a completed task into `CurrentRun` | `Provider_WhenAVerdictIsDiscardedAsSuperseded_ShouldLeaveCurrentRunOnTheNewerRun` | Red 1 of 57 (`M31.txt`): the named test (:1095) |
| M18 | S4 | `DemoAccountSeeder.cs` | Disabled path deletes the account at `Demo:Email`, ignoring the marker | `SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail` | Red 5 of 39 (`M18.txt`): the named test (:374), and four more cases that a marked account decides (:352, :391, :772, :781). As applied, a disabled boot replaces the marked accounts by the one at `Demo:Email` |
| M19 | S4 | `DemoAccountSeeder.cs` | Mark an unmarked account at `Demo:Email` instead of refusing it | `SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailWithNotMarkedAndChangeNothing` | Red 2 of 39 (`M19.txt`): both rows of the named test (:281). As applied, `AddClaimAsync` takes the place of the refusal |
| M20 | S4 | `DemoAccountSeeder.cs` | Remove `SetLockoutEnabledAsync(false)` | `SeedAsync_WhenDemoIsEnabled_ShouldCreateTheAccountMarkedLockoutDisabledAndInViewer`, `DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn` | Red 16 of 39 (`M20.txt`): the named tests (:258, :671), the ten rows of the step theory (:772, :781, and :871 eight times), the serving-write theory's `LockoutOff` row (:596), and three converging boots (:871). As applied, the flag that asks for the step is always false |
| M21 | S4 | `DemoAccountSeeder.cs` | Remove the transaction (no `BeginTransactionAsync`, no commit) | `SeedAsync_WhenAnEnabledBootFailsAtAStep_ShouldRollBackEveryWriteAndARetryShouldConverge`, `SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge`. These show the rollback on the same failure path as a serving write (an `IdentityResult` failure, no commit); the serving-write theory is not bound to M21 (G3) | Red 12 of 39 (`M21.txt`): the named tests and nothing else, ten rows (:496) and two (:539), each because the failed boot's writes stay |
| M22 | S4 | `IdentityService.cs` | Restore `user.LockoutEnd > now` at :82 | `ValidateCredentialsAsync_FiveWrongPasswordsOnALockoutDisabledUser_ShouldNotLogLockedOut` | Red 1 of 16 (`M22.txt`): the named test (:225) |
| M23 | S4 | `RefreshTokenService.cs` | Remove the 547 classification in `IssueAsync` | `IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`, `LoginApi_WhenTheUserIsDeletedAfterTheCredentialCheck_ShouldAnswer401WithTheInvalidCredentialsDetail` | Red 2 of 37 (`M23.txt`): the named tests, the first by the `DbUpdateException` that escapes `IssueAsync` (RefreshTokenServiceTests.cs:110; H49), the second by its assertion that the answer is no 500 (DeletionWhileServingTests.cs:94) |
| M28 | S4 | `IdentityService.cs` | Ignore the result of `ResetAccessFailedCountAsync` at :90 (H12) | `LoginApi_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldAnswer401WithTheInvalidCredentialsDetail` and `LoginForm_WhenTheCredentialCheckLosesAWriteToAConcurrentChange_ShouldShowTheLoginErrorAndSetNoCookie`, their `CommitAccessFailedFromAnotherScope` rows | Red 5 of 9 (`M28.txt`): the named rows (:178, :215), the `DeleteUser` rows after the same point (:178, :215), and `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs` (:241). As applied, the call stays and its result is replaced by a success |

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
- **OQ-3** Values (R2 q3, q4). Decided by the human on 2026-11-13 (H17): interval 15 min, deadline 15 s, idle
  8 h, absolute 12 h, one interval for both paths, as the starting configuration of PR 7's demo; the code
  defaults and appsettings.json both carry them. The reasons, the cost that is not measured yet and the rule
  for any later loosening are H17's. Candidate (b), the pausing free database, as an input to the hosting
  decision and not a reason to
  loosen anything: its first connection after a pause fails with 40613 and its resume takes about a minute
  (T1:197-198), longer than the 15 s deadline, so with fail-closed a cookie whose check falls during a resume
  is rejected; the user then signs in against the same resuming database (R2:254, :263-264). The sources'
  consequence for circuits, that a lone circuit with no other traffic can find the database paused at its next
  check (corrections C2.4, :217-225; R2:341-342), was derived for a 30-minute interval. For H17's 15-minute
  interval, by T1's scenario figures (T1:194-199, :210-225; corrections C2.4-C2.5), a signed-in circuit's
  checks meet the "never pauses" row's condition, "a session or query at least every 15 min" (T1:225), since
  by those figures the database pauses no earlier than S + D, about 19 minutes, after its last query
  (T1:210-217): so on candidate (b) the database does not pause while a signed-in circuit's checks keep
  succeeding (corrections :218-220: the pattern "holds only while every revalidation succeeds"; likewise
  :242-246), which lasts at most until that circuit's cap (B3), and meanwhile it consumes its allowance at
  that row's rate, gone after about 40.7 hours online at minimum billing (T1:225). A sign-out ends a
  circuit's run, and a run checks nothing after its cap (B3); a set that publishes anonymous starts no run
  (B2). A run starts only at a set that publishes an authenticated principal as given, B2's last branch, and
  on an open circuit that set is the hub's on a reconnect, a second set on the same provider (B1; AR-C6,
  advisor reading, OQ-11), whose principal has just passed the cookie path (B2). Before the cap, a reconnect
  whose request's cookie is accepted, either not due or due with a read that finds the user unchanged
  (Phase 2, behaviours 2 to 4), brings such a principal, so a circuit that a failed check signed out, such as
  one whose check met a paused database (corrections C2.4), then checks again. At or after the cap, the
  cookie rejects every request (Session bound, Cap), so only a new sign-in's cookie brings such a principal,
  with a cap of its own. While no such set comes, the circuit stays open (R2:310) and checks no more, and the
  database can then pause with it open. Two premises of this are runtime behaviour and UNVERIFIED (r11, R1):
  that the hub sets the state on a reconnect, which 7b's
  `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` settles; and that a
  signed-out circuit's dropped transport reconnects to the same circuit without a full navigation, which
  dropping and reconnecting such a transport in 7b's harness settles, as for
  `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`. Under AutoPause, exhaustion leaves the database
  inaccessible until the next calendar month (T1:199), and with G = 0 every due cookie and every circuit check
  then fails closed. This consequence is scenario arithmetic, UNVERIFIED on the target (T1:229-237;
  corrections C2.5); S in particular is implementation behaviour, not a guarantee (T1:212-213). It is to be
  measured on the real host, as H17 requires: observing `app_cpu_billed` and the pause events with one
  circuit open settles it. For the cookie cap
  tests, with each value a whole number of seconds (X1), `IdleTimeout > 2 × RevalidationInterval`,
  `AbsoluteLifetime >= 2 × RevalidationInterval + ValidationDeadline` and `ValidationDeadline >= 2 s` together
  suffice (Phase 2, Keep-alive); the at-cap test's `RevalidationInterval >= 3 s` comes from them together with
  the guard's `ValidationDeadline < RevalidationInterval` (X3). H17's values meet all of them. Values outside
  them may meet a test's own condition, and where one does not, the coder stops and reports (J7).
- **OQ-4** Failure policy (R2 q2, q6; AR-K2). The human's chosen direction of 2026-11-08 (H9), subject to
  the re-review: G = 0, fail closed on every non-cancellation failure on both paths, no tolerance in this PR;
  any later tolerance is a separate human decision. Candidate (b)'s consequence is the one OQ-3 states.
- **OQ-5** Role change (R2 q5). The human's chosen direction of 2026-11-08 (H9), subject to the re-review: a
  role change, added or removed, needs a new sign-in; the cookie is rejected and the circuit signed out, rather
  than the principal rebuilt in place (`SecurityStampValidator` would refresh it, R2:202, :310). H18
  (2026-11-18) states what the check compares and when the rule acts on each path.
- **OQ-6** Demo disable method and identity (R2 q12, q13). Assumed: deletion plus a marker claim, every
  lifecycle write of one boot in one transaction (H3). Why: no schema; deletion must be tested anyway
  (framework); the marker stops a wrong `Demo:Email` from adopting or deleting another account and finds
  accounts left by an email change. Deletion against a still-serving process: section Deletion while serving,
  where every path but the refresh rotation is fixed, accepted with its scope, or tested and recorded in this
  slice (H10, H12 to H14).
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
- **OQ-13** A circuit state task that has not completed when it is set. Decided by the human on 2026-11-10
  (H11): it is published as anonymous at once, with no run and no wait; a faulted or cancelled one likewise,
  with Error 3201 (B2). Why, in H11's words: simplicity and failure behaviour. The bounded-wait alternative
  would also keep the latest verdict moment and the cap, provided it published nothing derived from the task
  before judging it; it is not chosen. Both known writers pass completed tasks (advisor reading, UNVERIFIED).
