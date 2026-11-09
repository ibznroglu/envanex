Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..2b58995a3ae0244add10f03f9798c62a5747d45d
Head: 2b58995a3ae0244add10f03f9798c62a5747d45d

## Findings

`plan:N` is line N of the plan at `2b58995`. I read the whole plan, the prior review, both advisor records, the
R2 passages the plan cites, and every source and test file the plan names. I have no shell, so nothing was
built, run or queried. Every runtime or framework claim below that no advisor record or Learn page settles is
marked UNVERIFIED, with the command or test that settles it. H1 to H10 bind. OQ-13 is evaluated, not decided.

The plan's anchors into `src/`, `tests/`, `docs/roadmap.md`, the skills and gate.sh match the files at HEAD. I
checked every one cited in the review response and in Phases 1 to 5, for example Program.cs:52-56, :152, :171;
CookieSignInService.cs:58, :68-80; IdentityService.cs:75, :82, :90, :96; RefreshTokenService.cs:50-68, :84-91,
:157-170, :244-279; EnvanexWebApplicationFactory.cs:63, :76, :78-82; RateLimitedWebApplicationFactory.cs:49;
LoginRateLimitedWebApplicationFactory.cs:48; SqlServerFixture.cs:228-236; DependencyInjectionTests.cs:62-86;
SecurityStampRevalidationTests.cs:57; DemoAccountSeederTests.cs:167-194, :274-297;
IdentityServiceTimingOrderTests.cs:194; RefreshTokenConfiguration.cs:52-56; InitialIdentitySchema.cs:89-90,
:190-193; AuthPipelineTests.cs:92; appsettings.json:19, :25; roadmap :54-57, :62, :68-78, :173-175, :204-210,
:214; pr SKILL.md:61-72, :93; db-reviewer.md:54; gate.sh:206.

### Blocking

**F1. Deletion while serving: two of the four doors behave differently from what the plan reads, and the coder
has no rule for it.** plan:279, :280, :1482-1488, :1557-1564; review-response row 21 (plan:98).
- One request scope shares one `EnvanexIdentityDbContext`:
  - The credential check loads the user with a tracking query through the scoped `UserManager`
    (IdentityService.cs:50), and the store writes through the scoped context
    (IdentityInfrastructureExtensions.cs:57-60).
  - `CookieSignInService` gets the same scoped manager (Program.cs:56, CookieSignInService.cs:68).
  - `RefreshTokenService` gets the same context, and RefreshTokenService.cs:164-166 records this hazard in its
    own comment: "a later SaveChangesAsync in the same request would re-attempt both writes".
- **Form door, user deleted after the credential check** (plan:279, test plan:1558).
  - Learn (`DbSet<TEntity>.FindAsync`): "If an entity with the given primary key values is being tracked by
    the context, then it is returned immediately without making a request to the database."
  - By reading, Identity's `UserStore.FindByIdAsync` is a `FindAsync`. UNVERIFIED. To settle it, read
    UserStore.cs:266-269 at the pinned 10.0.11 (Learn links the v10.0.0 lines), or run the planned test.
  - If so, `FindByIdAsync` (CookieSignInService.cs:68) returns the tracked user, not null. The claims factory
    builds a principal with no roles, because its claim and role queries find nothing after the cascade, and
    the form sets the auth cookie.
  - The test's "ShouldShowTheLoginErrorAndSetNoCookie" is then red.
  - The Session bound still holds: V = S < R, so the cookie is rejected at its first due request. But the
    plan's claim "returns null" and the test's expectation are wrong.
- **Form door, `BeforeResetAccessFailedCount`** (plan:1563-1564): the same outcome.
- **REST door, `BeforeResetAccessFailedCount`** (plan:1559-1562).
  - The failed `ResetAccessFailedCountAsync` leaves the user Modified in the shared context. By reading,
    `UserStore.UpdateAsync` turns the concurrency exception into `ConcurrencyFailure` and does not clear the
    tracker.
  - `IssueAsync`'s single save (RefreshTokenService.cs:62-63) then sends the stale UPDATE as well as the INSERT.
    The UPDATE's zero rows raise `DbUpdateConcurrencyException`.
  - The planned classification handles only an inner `SqlException` 547 (plan:1473), so this request answers
    500, against "401 ... no 500".
  - UNVERIFIED (EF's command order). The planned theory settles it.
- The `BeforeAccessFailed` rows are fine by reading: the wrong-password path reaches no later save and no
  `FindByIdAsync`.
- The stop rule covers only "a door answers 500 because the store threw" (plan:280, :1486-1487). Neither
  outcome above is that case.
- The coder would have to choose a production fix: clear the tracker, reclassify a reset's
  `ConcurrencyFailure`, re-read untracked at the form door, or accept the bounded cookie. That decision affects
  security and behaviour (the CLAUDE.md coder rule).
- Row 21's "closed in this slice" is therefore not established.

**F2. B4's superseded-verdict branch is reached by no test, and M12 survives by reading.** plan:1059-1066,
:1075-1081, :1213-1219, :1697.
- A supersede cancels the old run's source (B8, B11). The check's wait is
  `readTask.WaitAsync(linked.Token)`, linked to the run token (C5, C7). Clause (1) rethrows, and B5 ends the run
  quietly.
- `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState` releases read A only after
  the supersede. So run A has already ended through the token, and its verdict never reaches B4's generation
  compare.
- `Provider_WhenASupersededRunReceivesAValidVerdict_ShouldNotScheduleAnotherCheck` has the same shape. Run A
  never receives its Valid, so the test does not reach the branch its name claims (F6 of the prior review).
- M12 ("Remove the generation compare") therefore leaves both tests green. UNVERIFIED; running M12 settles it.
- The compare guards only the window between a check's return and B4's lock. That window is not listed under
  "Unreached or argued" (plan:1143-1150), against plan:1022.
- Row 17 (plan:94) is not met in substance for this branch.

**F3. A failed CircuitStateWriteTests case can hang the serial run or crash the test host (advisor point e).**
plan:654, :676, :679-684, :1004-1013, :1238-1289.
- `Disarm` "clears every armed action" (plan:676). It does not say that it releases a read already blocked in
  `BlockNextReadUnder`.
- `ResetAsync` releases reader holds before it disarms (plan:654). A released run can therefore still hit an
  armed block.
- B4's "disposed generation" compare (plan:1061-1062) implies that `Dispose` takes the lock. Two cases fail
  while that lock is held: case 3 (plan:1260-1265), where the run's thread is blocked in its in-lock clock read,
  and case 6 (plan:1274-1280), where the holder thread holds the lock. In either case the test's own
  `using var scope` disposal blocks.
- `DatabaseCollection` runs serially (SqlServerFixture.cs:45-47) on xunit 2.9.3 (Directory.Packages.props:46).
  The plan sets no per-test timeout. So the whole run would hang. UNVERIFIED at run time.
- `StartThread` (plan:1009-1010) says only "non-pool". Learn ("Foreground and background threads") says:
  "All threads generated by creating and starting a new Thread object are by default foreground threads", and
  "An unhandled exception in either foreground or background threads results in termination of the
  application."
- In case 7 (plan:1281-1286), the S1 call runs on a dedicated thread and is expected to throw. Unless the action
  captures it, that expected exception kills the testhost.
- Blocked foreground threads may also keep the process alive. Whether vstest's testhost exits explicitly is
  UNVERIFIED.
- Row 12 (plan:89) predates these new fixtures and does not cover them.

**F4. An assertion inside a subscriber can fail without failing the test.** plan:1244-1246 with B6 plan:1069-1072.
- "Inside every subscriber, `providerLock.IsHeldByCurrentThread` is asserted false."
- In the sign-out setup the subscriber runs on the run's pool thread. B6 turns any subscriber exception there
  into Error 3201 and ends the run. A failed assertion becomes a log line, and the case can pass.

**F5. B6's second source has a branch that is unreachable or contradictory (advisor point b, confirmed).**
plan:1069-1072, :1287-1289.
- The run delivers only after its own sign-out write. Every write increments the generation (plan:1089-1090,
  B4 plan:1060-1061). So "publishes anonymous if its generation is still current" is never true for the run's
  generation.
- If "its generation" means the generation of the run's own write, the republish is redundant: the state is
  already anonymous. It also raises again to the throwing subscriber and sends its exception back to the run,
  against "A run never faults".
- The branch is neither tested nor listed under "Unreached or argued". The test at plan:1287-1289 counts neither
  the raises nor the 3201 records, so it cannot tell the readings apart.

**F6. B10's eventual-delivery guarantee needs its limit (advisor point a, confirmed).** plan:1091-1094,
:1103-1107.
- "Subscribers see the newest state eventually." Yet subscribers after a throwing one in the invocation list
  "follow the base event's semantics": they are skipped for that raise.
- If the throw happens on the newest state's raise, those subscribers never see it.
- The provider raises only through the base `NotifyAuthenticationStateChanged` (plan:1099) and cannot isolate
  subscribers. The limit therefore has to be stated, not designed away.
- The 7b input at plan:1108-1110 is what keeps security decisions independent of it.

**F7. Case 6's "blocked at the lock" is not an observed fact as written (advisor point c, confirmed), and the
wait-state mechanism is an unlisted runtime claim (advisor point d, confirmed with one correction).**
plan:1009-1013, :1129-1150, :1238-1244, :1274-1280.
- A deliverer still waiting inside the blocking subscriber and a deliverer waiting at the provider's lock both
  report `WaitSleepJoin`. Learn's ThreadState page covers both "requesting a lock" and "waiting on a thread
  synchronization object such as ManualResetEvent".
- So `WaitUntilBlockedAsync`, called right after the subscriber is released, can see the subscriber's own wait.
  The claim holds only if the subscriber signals its exit as its last act and the wait state is observed after
  that signal.
- By reading, M24 is caught under either interleaving. The gap is the evidence claim, not M24's protection.
- Whether a thread waiting on a contended `System.Threading.Lock` reports `WaitSleepJoin`:
  - Learn does not say so. ThreadState names `Monitor.Enter`, and the Lock remarks say only that `Interrupt`
    can interrupt threads waiting to enter a lock.
  - No advisor record settles it.
  - So by the plan's own rule it belongs in "Framework claims, UNVERIFIED, and what settles them", with a
    stop-and-report if `WaitUntilBlockedAsync` never completes while the lock is held.
  - Learn (`Thread.ThreadState`) also warns: "Your code should never use thread state to synchronize the
    activities of threads". The evidence standard should acknowledge that it does so in tests.
- The correction: re-entrancy is documented on Learn. The Lock class remarks say "A thread can enter a lock
  multiple times before exiting it, such as recursively", and Lock.Enter says "If the lock is already held by
  the current thread, the lock is entered again". It needs a citation at plan:1145-1146 and in case 6
  (plan:1277), not an UNVERIFIED mark.

**F8. OQ-13's "Why" misstates the trade-off, and an open security decision sits in front of Phase 3.**
plan:208, :223-227, :1032-1039, :1782-1788, :323-335.
- "Waiting would let a task grant access at a time the provider does not control" does not hold for the
  alternative as described:
  - the wait is bound to the run's token and ends no later than `ValidationDeadline`;
  - a task completing inside it is judged at completion by B2's rules, against its own ValidatedAt and
    StartedAt;
  - nothing completing after the wait is applied.
- The sentence is true only of a design that publishes the pending task itself as the state, which is M26's
  mutation.
- "Refusing it keeps the latest verdict moment and the cap independent of completion" is true, but the
  alternative keeps them too. That is the advisor's reading, and I agree.
- The choice turns on simplicity and failure mode:
  - Planned rule: no wait path. A writer that passes a pending task gets a visible, fail-closed sign-out. No such
    writer is known; that is advisor reading, UNVERIFIED.
  - Alternative: such a writer works if its task completes within the deadline. The cost is a wait path to
    specify and test: supersede, dispose and deadline during the wait, plus the state published meanwhile.
- The alternative's interim published state is not defined.
- The Session bound section is headed "Binding for Phases 1 to 3 (H1)" (plan:208), yet it carries OQ-13's
  undecided rule (plan:223-227).
- Under CLAUDE.md, a coder stops on an open decision that affects security. Pipeline and order (plan:329) does
  not place the human's OQ-13 decision before Phase 3, so Phase 3's coder turn would stall.

**F9. One direction of "the seeding boot against the serving process" is missing.** plan:285, :1434-1435.
- The read phase is outside the transaction.
- A serving write committed between it and the lifecycle write changes the account's `ConcurrencyStamp`. Two
  such writes exist: `AccessFailedAsync` on any wrong password against the public demo email (IdentityService.cs:75;
  appsettings.json:25; plan:308) and `ResetAccessFailedCountAsync` (:90).
- The boot's `DeleteAsync` or `UpdateUserAsync` on the entity it read then reports `ConcurrencyFailure`. By
  reading this is UserStore's concurrency handling; UNVERIFIED.
- The result is `DeleteFailed`, `LockoutUpdateFailed` or `AddToRoleFailed`, a rollback, and a failed boot
  (IdentitySeedingExtensions.cs:23-27).
- plan:285 says "No failure by reading". The row and its disposition are missing.

### Minor

- **F10.** EventId 2004 is planned (plan:1320, :1475), but no test asserts it.
  `IssueAsync_ForAUserThatNoLongerExists_...` (plan:1530) runs on a provider with plain `AddLogging()`
  (RefreshTokenServiceTests.cs:506-507).
- **F11.** The two cookie cap tests (plan:909-916) need a cookie signed in through the form to reach "the cap
  falls k seconds after the check starts". With IdleTimeout 8 h below AbsoluteLifetime 12 h (plan:385), the
  cookie idles out first unless a keep-alive schedule like F5's (plan:880-884) renews it. No schedule is given.
- **F12.** The test cannot learn its request's server-side `TraceIdentifier` from the response.
  `StateWriteCounter.CountFor(traceIdentifier)` (plan:970-972, :1016-1019, test plan:1164-1167) gives no way
  to obtain it.
- **F13.** It is not said how `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext`
  (plan:1518-1519) reaches the manager's store. `UserManager.Store` is not public. Its exact accessibility is
  UNVERIFIED; `dotnet build` settles it. The scope's `IUserStore<EnvanexUser>` is the same scoped instance.
- **F14.** Two cases set the shared clock to a fractional second (plan:607-608, :626-627). The shared-host rule
  says "whole seconds unless a case says otherwise" (plan:751), but nothing realigns the clock afterwards.
- **F15.** Some ordering rules are neither tested nor listed under "Unreached or argued", against plan:1022:
  - B8's "a write only cancels the superseded run's source, after the lock" (plan:1080-1081);
  - B11's after-lock order, and "no cancellation, no run start, no logging" inside the lock (plan:1115-1117).
- **F16.** In Phase 5's paragraph (plan:1609-1611), "Everything after it ships continuously" follows "7a closes
  only the rows that name it". "It" now reads as 7a rather than the first deploy.
- **F17.** plan:1680-1681 says "through `/mutate` (... or a coder turn ...)". A coder turn never invokes
  `/mutate`; it calls the scripts (mutate SKILL.md:48, coder.md:35-36).
- **F18.** plan:1453-1454 states the seeder race's failure as fact ("waits ... then fails on `UserNameIndex` or
  `EmailIndex`"). The loser's `UserValidator` read may block first and return `DuplicateEmail` instead. The
  outcome is the same: the loser's boot fails and the next boot converges. UNVERIFIED.
- Note, no change needed: IdentityServiceTests.cs:271 already declares a private nested
  `CapturingLoggerProvider`. Inside that class, by reading, the nested type wins over the new Fixtures type of
  the same name (plan:400). `dotnet build -warnaserror` settles it.

### Item 1. Review response, row by row

| # | Pointed text exists | Answers the finding | Note |
|---|---|---|---|
| 1 | yes (plan:218-227, :1030-1086) | yes | The pending-task part rests on OQ-13 (F8) |
| 2 | yes | yes; "met differently" for the cap is sound under H1 | Tests named |
| 3 | yes (plan:1428-1455) | yes | F9 adds a missing direction |
| 4 | yes (plan:1457-1465, :1721-1730) | yes; sound under H4 | — |
| 5 | yes (plan:1621-1625) | yes | — |
| 6 | yes (plan:174, :855-862) | yes; sound under H8 | Re-execution UNVERIFIED with a stop-and-report |
| 7 | yes | yes | — |
| 8 | yes (plan:106-111, :332-335) | yes | The human's `git merge-base` settles it |
| 9 | yes | yes | F16 wording |
| 10 | yes | mostly; "met differently" is sound | Evidence and fixture gaps: F3, F4, F5, F7 |
| 11 | yes | yes | — |
| 12 | yes | yes for F1's items | New fixture hazards: F3 |
| 13 | yes (plan:540-546, M2) | yes | — |
| 14 | yes | yes; detects a developer env var when present | — |
| 15 | yes | yes; the Learn quote is verified | M11 is a sound regression |
| 16 | yes (plan:880-884) | yes; the arithmetic checks (23 x 31 = 713) | — |
| 17 | yes | partly: the superseded-Valid branch is unreached (F2); 2004 is unasserted (F10) | — |
| 18 | yes (plan:551-557) | yes | — |
| 19 | yes | yes | — |
| 20 | yes | yes | — |
| 21 | yes | deferral sound and verification named; "closed in this slice" not established | F1 |
| 22 | yes | yes | — |
| 23 | yes (plan:179-187, :1640) | yes; sound under H5 | — |

### Item 2. Bounds

- No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a
  tolerance.
- The plan holds the line at plan:128-131, :149, :218-222, :229-249, :255-257, :1082-1086, :1618 and :1624.
- The idle-timeout statements (plan:261-266) concern a separate limit and narrow it.
- Observation only: B4's in-lock check makes "a Valid is never applied at or after `ApplyBefore`" exact. The
  moment of a sign-out is when a timer on the host `TimeProvider` fires (B3, C5). That matters when 7b measures
  its live tests on a real clock.

### Item 3. The completion pass

- **B10 write order and exit path:** correct. The final check and the role release form one critical section.
- **B10 notification guarantee:** needs F6's limit.
- **B10 exception path:** feeds F5.
- **B2 pending task:** internally consistent. F8 applies.
- **Evidence standard:** F3, F4, F7.
- **The credential check's writes:** F1.
- **Program.cs without the interface registration:** consistent and sound. See plan:954-966, the test at
  :1162-1167, M27 and OQ-11, with the framework claims marked UNVERIFIED and settled by named tests.
- **Cross-references:** plan:1022's rule fails for F2, F5 and F15. Rows 17 and 21 claim "met" without the
  substance (F1, F2). The Session bound's "(H1)" covers OQ-13's undecided rule (F8).

### Item 4. Advisor points

- a: confirmed (F6).
- b: confirmed (F5).
- c: confirmed (F7).
- d: confirmed for `WaitSleepJoin`. Re-entrancy is Learn-documented, so it needs a citation, not an UNVERIFIED
  mark (F7).
- e: confirmed, and wider. Unhandled exceptions on dedicated threads end the process (F3).

### Item 5. OQ-13

- Both rules keep the latest verdict moment and the cap. The alternative does so provided it publishes nothing
  derived from the task before judging it.
- The "Why" at plan:1784-1788 is inaccurate as worded (F8).
- The human's choice is between simplicity with an immediate fail-closed sign-out and a bounded wait whose
  interim state must be defined.

### Item 6. Framework claims stated as fact without a record and without UNVERIFIED

- plan:279 and :280, on `FindByIdAsync` and the REST door's path after a reset (F1).
- plan:1482-1485, "the paths after them answer InvalidCredentials" (F1).
- plan:1009-1013 and :1243-1244, on the wait state (F7).
- plan:1145-1146, on re-entrancy: true, but uncited (F7).
- plan:285, "No failure by reading" (F9).
- plan:1453-1454, on the race's failure detail (F18).

## Required changes

1. **F1, Deletion while serving and Phase 4.**
   - Mark the readings at plan:279, :280 and :1482-1485 UNVERIFIED.
   - Name the mechanism: one scoped context, the tracked user, `FindAsync`, and a failed update left Modified.
   - Then give each door a decided outcome, or route the decision to the human: the form door after the check;
     the form door at `BeforeResetAccessFailedCount`; the REST door at `BeforeResetAccessFailedCount`.
   - Align the test expectations (plan:1557-1564).
   - Widen the stop rule to "a door answers 500, or the form sets an auth cookie, for any reason".
   - If a production change is chosen, add its file to Phase 4's Files and a mutation row.
2. **F2, B4's superseded-verdict branch.** Choose one:
   - make it reachable deterministically and re-describe both tests and M12 to reach it. For example, hold the
     newer set's in-lock clock read with `BlockNextReadUnder` while the old check returns, with an observed
     signal that it returned. Then state that the run goes from the check's return straight to B4;
   - or list the branch under "Unreached or argued" with its reason. Rename the two tests to what they reach,
     the token path, and re-target or drop M12.
3. **F3, the fixtures.**
   - `Disarm` releases any read already blocked, and `ResetAsync` disarms before it releases reader holds.
   - `StartThread` creates background threads, catches the action's exception and exposes completion with it.
   - Every case releases blocked reads, the holder thread and blocked subscribers in `finally`, before its scope
     is disposed.
   - State whether `Dispose` takes the lock.
4. **F4, subscriber observations.** Subscribers record what they observe, the test thread asserts the records,
   and every case asserts no unexpected Error 3201.
5. **F5, B6.**
   - Delete "the run publishes anonymous if its generation is still current", or define the generation and the
     re-raise and list the branch per plan:1022.
   - Make `Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_...` assert exactly one anonymous raise and
     one 3201.
6. **F6, B10.** State the limit: a subscriber after one that throws on the newest state's raise does not see
   that state. Keep plan:1108-1110 as the reason security does not depend on it.
7. **F7, case 6 and the framework list.**
   - The subscriber in case 6 sets an exit signal as its last act, and the test awaits that signal before
     `WaitUntilBlockedAsync`.
   - Add the `WaitSleepJoin` claim to plan:1129-1141 as UNVERIFIED, with a stop-and-report.
   - Cite Learn for re-entrancy at plan:1145-1146 and plan:1277.
   - Acknowledge Learn's thread-state caution.
8. **F8, OQ-13.**
   - Rewrite the "Why" at plan:1784-1788 per item 5, and define the alternative's interim published state.
   - Mark plan:223-227 as OQ-13's assumption, not H1.
   - Add to Pipeline and order that the human decides OQ-13 before Phase 3's coder turn.
9. **F9, the seeding boot.** Add the missing direction to the table at plan:285, with its disposition and its
   verification, or mark it as argued.
10. **F10 to F18.** Make each minor correction listed:
    - F10: assert 2004 with a capture, or list it as unasserted;
    - F11: give the keep-alive schedule;
    - F12: say how the test obtains the trace id;
    - F13: say how the test reaches the store;
    - F14: realign the clock after the fractional cases;
    - F15: list the after-lock orderings as code-review items;
    - F16: fix the wording;
    - F17: fix the wording;
    - F18: mark the failure detail UNVERIFIED.
