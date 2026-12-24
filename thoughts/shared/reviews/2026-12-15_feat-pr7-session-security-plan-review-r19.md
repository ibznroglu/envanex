Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..0398245c843082214f687834f11c5721d50c9c8c
Head: 0398245c843082214f687834f11c5721d50c9c8c

## Findings

### How this re-review was done

- **Citations.**
  - `plan:N` is line N of the plan at HEAD (blob 8c57ae2b, per the caller).
  - `CSRT:N` is line N of `tests/Envanex.IntegrationTests/Sessions/CircuitSessionRevalidationTests.cs` at HEAD.
  - `Provider:N` is line N of `src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs`,
    `SVS:N` of `src/Envanex.Web/Authentication/SessionVerdictService.cs`, and `STP:N` of
    `tests/Envanex.IntegrationTests/Fixtures/SessionTimeProvider.cs`, all at HEAD. Per the caller, the only commit
    after `9f4e3a1` changes the plan alone, so these lines equal the `9f4e3a1` lines the plan cites.
- **Read.**
  - The diff `.git/r19-0398245/plan.diff` in full: 13 hunks, the 21 changed places (section 1).
  - The plan at :1-130, :370-1069, :1150-1274, :1273-1836, :2151-2869 and :3076-3383.
  - r18 in full. The Phase 3 code review's R1, D1, D2, F2, F7 (its :345-358) and F8. The servicing review's F4, F7
    and F8. The Phase 1 code review's F5.
  - The provider: Write (:185-352), RunAsync (:426-494), WaitUntilAsync (:500-505) and the messages (:509-531).
    SessionVerdictService.cs.
  - SessionTimeProvider.cs in full; SessionTestHost.cs; SessionReaderControl.cs. In CSRT, every case the evidence
    standard's scan names, every other case with an advance, the ProviderLogs case (:1615-1656) and the helpers
    (:1695-1700, :1707-1781, :1814-1833, :1997-2068). SessionVerdictServiceTests.cs:350-564.
  - Directory.Packages.props, Directory.Build.props and .editorconfig.
- **Grep.**
  - Every `Clock.Advance`, `AdvanceOnNextRead` and `StartThread` under `tests/Envanex.IntegrationTests/Sessions`.
  - Every `IsCancellationRequested.ShouldBe` in CSRT, with the lines before it. Every
    `IsCancellationRequested.ShouldBeTrue` and `IsCompleted.ShouldBeTrue` in SessionVerdictServiceTests,
    CookieSessionRevalidationTests and CookieSignInSessionTimesTests, with the lines before it.
  - How each session class gets its host: all five take `_fixture.GetSessionHostAsync()`, in `DatabaseCollection`.
  - The plan: the H39 to H47 entries, and no H48 or later; every SqlClient and 6.1.x mention; every v10.0.0,
    10.0.11 and 10.0.16 mention; the version note (all five F8(b) places carry it); "inside the advancing call" and
    kindred phrases; CR (none); trailing whitespace (none).
  - The reviews, for any earlier account of a callback or a continuation running inside an advance: r6:91 and the
    Phase 3 code review :357 and :519 only.
- **Not opened.** `TestResults/feat-pr7-session-security/mutations/M7.txt`, anything under `.git/k2-phase3/`, any
  other file under `.git/` except the diff, and anything under `TestResults/`.
- **No shell.** I built, ran, hashed and diffed nothing. The commits, blobs, hashes, the records check and the
  diff's provenance are the caller's, taken as given. Runtime claims are marked UNVERIFIED (section 8).
- **Decisions and scope.**
  - H1 to H47 bind as recorded, and nothing here re-decides them. What r1 to r18 settled is taken up only where
    this change touches it.
  - The human's clarifications of 2026-12-15 are applied as given. The three wording options at plan:23, :2396 and
    :812-815 are not raised.
  - No cookie value, connection string, password, password hash or security stamp is quoted here. This review
    approves no deploy, and nothing in it loosens #16 or any other deploy gate.

### Summary

- **One finding, F1, with one required change, text only** (section 4). The evidence standard's account of which
  checks rely on behaviour (ii) (plan:2769-2771) has three problems:
  - it names one check, where CSRT has four of the same form;
  - it leaves out the point-in-time checks, which rely on (ii) and (iii) together;
  - its "no case's outcome depends on it" lacks the scope that makes it true. On the same session host, two cases'
    outcomes do depend on (ii).
- **The rest of the change checks out against the code and the tests at HEAD.**
  - 2(a): R1's option (a) meets Y1, the run-await rule and B11's read rule (section 2).
  - 2(b): among the run's timers, only the relevant next wait can complete the observation. One host-wide reading
    stays UNVERIFIED, and if it fails, the case fails closed (section 3).
  - 2(c): the stamp case's order is right. It is the only order that does not hold the case to its bound (section 5).
  - B2, B4, B11, the registration rule and the timeout paragraph cite the provider correctly.
  - H39 to H47 and the clarifications of 2026-12-15 are applied with no concrete contradiction (section 6).
- **Observations O1 to O8 ask for no change** (section 7).

### 1. The 21 changed places

1. **Slicing rationale, item 3 (plan:16-34).** It adds the runtime requirement to 7c's deploy steps. #16's steps and
   roadmap :209 stay verbatim, and no DBR-1 scope widens. This matches plan:776-779 and the clarification. It adds
   a requirement and loosens none. plan:62's "two inputs" is not an exhaustive list (item 3's host-fact steps are
   7c's too), so the two do not contradict.
2. **r1 row F1 (plan:162).** The version note, as F8(b) asks.
3. **r2 row G5 (plan:193).** The same.
4. **Revision after Phase 3 (plan:670-840).**
   - The R1 row matches the Phase 3 review's R1 and its option (a) (CSRT:1621-1631).
   - The D1 and D2 rows match H45 and H46.
   - The F8(b) list names exactly the places that the change makes accurate.
   - The timeout paragraph's references (Provider:502, :504; CSRT:683, :688, :690, :365-375, :266-272) match HEAD.
   - The "What changes" list matches the diff.
5. **The DBR-1 scope bullet (plan:953-960).** 10.0.11 is made accurate in time (O1).
6. **The DBR-1 inputs bullet (plan:968-971).** It matches H43 and the clarification.
7. **The re-measurement block (plan:1001-1058).** It restates H39 to H44 consistently. Its hashes equal those in
   H39's and H40's text; I compared the strings and did not open the files (O2).
8. **Deletion while serving, the mechanism paragraph (plan:1159-1160).** The version note.
9. **Deletion while serving, the seeding-boot row (plan:1196).** The same.
10. **Pipeline step 5 (plan:1242-1246).** H47's order.
11. **C6 (plan:1487-1489).** 6.1.6 at T1 and 6.1.8 at `9f4e3a1`, scoped to that project and commit. The UNVERIFIED
    reading stays.
12. **The registration rule (plan:1789-1815).**
    - Its references hold: Provider:211, :310, :441-453, :466-471, :500-504 and SVS:127-151.
    - The three behaviours stay apart.
    - The timeout's cause stays unknown.
13. **Phase 3 Files (plan:2177-2180).** `SessionTimeProvider.cs` is the file the member needs. STP:99-100 is its only
    `CreateTimer`, and STP:168-192 is its `Disarm`.
14. **Signatures (plan:2240-2245).** A member of `internal sealed class SessionTimeProvider` (STP:14). `Clock` is the
    `FakeTimeProvider` (STP:32), and a direct read of it takes no trigger (STP:10-13).
15. **B2 (plan:2256-2265).** The cited lines hold:
    - Provider:188, the task read before the lock;
    - :239-240, the disposed flag, then the one clock read;
    - :258-266, CheckLocally, then the latest-verdict compare;
    - :286-287, the first field write;
    - SVS:44 and :58-72.
    A throw from the parse comes before :287.
16. **B4 (plan:2299-2304).** The 3204 and 3205 texts equal Provider:524 and :530.
17. **B11, a write's section (plan:2391-2399).** It covers the state set's in-lock operations at Provider:239-296 (O5).
18. **The ProviderLogs entry (plan:2674-2687).** Section 2.
19. **The evidence standard's registration-rule bullet (plan:2714-2784).** Its mechanics and its scan: sections 3 and
    5. F1: section 4.
20. **LifecycleScope (plan:3120-3121).** The version note. The stop-and-report stays.
21. **The DemoDisable circuit case (plan:3150-3152).** O3.

### 2. Review point 2(a): ProviderLogs under R1's option (a) - met

- **The set is Valid, and it starts a run.**
  - Between :1620 and the set at :1628, nothing advances the fake clock. RecreateUserAsync, CreatePrincipalAsync,
    OpenCircuit and RevokeAsync (CSRT:1843-1878, through UserManager directly) arm no trigger, and ResetAsync
    disarmed every trigger (STP:168-192).
  - So B2's one clock read equals the principal's session times. CheckLocally finds no session time later than that
    read and the cap still ahead, and the read comes before LatestVerdictAt (Provider:260-266).
  - The set publishes the principal and starts a run (:291-296).
- **The run's task is what Circuit.Set captures.**
  - The run runs inline (:310) to its first await. WaitUntilAsync, with a positive remaining time, calls Task.Delay
    (:453, :502-504), which registers the first wait inside the set call (U1).
  - The write stores the run's task (:312-315) before it delivers (:319-321). Circuit.Set reads CurrentRun after
    SetAuthenticationState returns (CSRT:1997-2005).
  - The only other write that could store in between is the run's own sign-out, and that needs the wait to fire.
    Nothing advances the clock before the set returns:
    - the case's one AdvanceTo comes after the set;
    - no other class runs at the same time (DatabaseCollection);
    - no earlier run survives (the run-await rule).
  - So B11's read rule holds, and Y1's capture is the run's task. The run-await rule's await in EndAsync
    (CSRT:2056-2068) covers it.
- **After AdvanceTo(now + Interval).**
  - The first wait falls due. The run's check reads the real store and gets StampChanged.
  - B4 signs the circuit out (Provider:217-233). The write stores a completed task, delivers anonymous and logs 3202
    (:339).
  - The waits at :1630-1631 observe the notification and the record within their bounds. That needs the callback
    to run and the continuation to reach them. It does not need either to run inside the advance, as plan:2684-2687
    says.
- **Rules it does not engage.**
  - It makes no request, so the session-host request rule does not apply.
  - Its one advance brings due a first wait registered inside its own set, so the registration rule does not apply
    (plan:2763-2764).
- **Coverage.** The logged path (store read, then StampChanged, then 3202) is the one the overdue principal exercised.
  Only the set's timing moves, as in CSRT:487-497, the analogy that plan:2679 draws.

### 3. Review point 2(b): what can complete the observation - sound among the run's timers

- **The window** runs from the arming to the observation's completion. These could call CreateTimer on the session
  TimeProvider in it:
  - **The relevant next wait.** After B4's in-lock read (Provider:211), the writer returns Applied with no await
    (:302-351 do nothing for an applied Valid). It re-enters the loop (:466-471) and registers the wait (:441-453,
    :502-504). In all three cases, BlockNextReadUnder (CSRT:263, :362, :668) blocks that read until
    LetTheWriteThroughAsync releases it (:1695-1700). So the registration cannot come before an arming made before
    that release.
  - **The run's first wait.** It was registered inside the case's set, before the arming.
  - **The current check's deadline source.** SVS:127-134 creates it before the reader is invoked (SVS:151, :255), and
    the case arms only after the reader has recorded that call.
  - **The next check's deadline source.** It is created only after the next wait completes, which needs the advance
    that follows the observation. Its instant, min(a' + I + delta, cap), is not a' + I.
  - **Test-side waits.** Task.Delay(RealTimeBound), WaitAsync(RealTimeBound) and Lock.TryEnter use the system clock,
    not this provider. src/ has no other timer on the TimeProvider (grep).
- **The match is exact.** Every instant is a whole second, or 2.5 s past one in the valid-user case. So the remaining
  time is a whole number of milliseconds, and Task.Delay's conversion to milliseconds (U1) loses nothing:
  - revocation: dueAt = validatedAt + 2I, remaining I;
  - valid-user: dueAt = anchor + I, remaining I - 0.5 s;
  - stamp: dueAt = checkStart + I, remaining I - delta + 1 s.
  Each dueAt is SessionTimes.DueAt of the check's floored start (Provider:441, :463, :471), as plan:2718-2719 says.
- **Residual (U4).** A framework component on the host could create an infinite-period timer on the registered
  TimeProvider at exactly dueAt inside a window. If one did, the case would fail closed:
  - the case would advance before the registration;
  - an early advance can only anchor the wait later (plan:2752-2753);
  - so the case times out, and a case that should fail cannot pass.
  plan:2727's "never advances early" is stated for a mismatch, and it holds for one.

### 4. F1: the evidence standard's account of reliance on (ii) and (iii) (plan:2768-2776)

- **What the plan says** (plan:2769-2771): "(ii) by nothing in this round, which leaves it UNVERIFIED and taken up on
  its own; on the code under test no case's outcome depends on it, and the one check known to rely on it, the
  valid-user case's token check (:377-380), relies on it only to catch the regression that the Phase 3 code
  review's F7 names".
- **Three more checks of the same form in CSRT.** Each advances to one second before a deadline and, on the next line,
  asserts that the read's token is still live:
  - :532-534, `Provider_ForAnOverduePrincipal_ShouldCheckAtOnceWithTheRemainingDeadline`;
  - :861-862, `Provider_WhenTheStoreHangs_ShouldSignTheCircuitOutAtTheDeadline`;
  - :1750-1752, `SetRepeatedlyDuringACheckAsync`, shared by both hung-check cases (:645-650).
  Each catches a deadline anchored earlier only if the deadline timer's callback runs inside the advance. That is
  (ii), exactly as F7 says of :379 (Phase 3 code review :353-358). F7 examined only the coder's added checks (its
  heading, :345), which is why it names one.
- **Point-in-time checks that rely on (ii) and (iii) together.** Right after an advance that stops short of an
  instant, these assert that no further read happened or that the state is unchanged:
  - :223-226, :370-372, :425-427, :456-457, :535, :626-627, :683-686, :728-729, :863, :1248-1249 and :1753.
  Each catches an early-due wait only if both the callback (ii) and the run's continuation (iii) run inside the
  advancing call. On the code under test they pass either way.
- **Outcomes that do depend on (ii), on the same host.**
  - All session classes share the host (`_fixture.GetSessionHostAsync()`), and the bullet defines its reach as "every
    case on the shared session host" (plan:2714-2715).
  - On that host, SessionVerdictServiceTests.cs:467-468 and CookieSessionRevalidationTests.cs:351-352 each assert
    `read.Token.IsCancellationRequested.ShouldBeTrue(...)` on the line after `_host.Clock.Advance(OneSecond)`, with
    no await between. Whether they pass on the code under test depends on (ii).
  - The plan's sentence holds within CSRT and CircuitStateWriteTests. Without that scope, it does not.
- **Effect.**
  - The paragraph exists to account for reliance on (ii) and (iii), and it understates that reliance.
  - H47 leaves (ii) to be taken up on its own. Whoever takes it up, or reads S3's logs, would learn from
    plan:2770-2771 that one assertion depends on it. In fact, four token checks and a dozen point-in-time checks in
    CSRT depend on it to protect, and two outcomes elsewhere on the host depend on it to pass at all.
  - The conclusion at plan:2774-2776 is unaffected. No code, test, coder step or mutation row changes.
- **Not a re-decision.** H47 decides that (ii) is taken up on its own and kept apart from the other behaviours. F1
  concerns only the planner's account of where (ii) matters.

### 5. Review point 2(c): the stamp case's order - correct

- **The stamp case (CSRT:653-704).**
  - **Arming.** The case arms after :670, when the reader has recorded the call, and before :677. The advances at :673
    and :675 fire nothing: the deadline is at checkStart + delta, and the run is held at the read (:666).
  - **Release steps.** It completes :677 (the held read is released and its record completed). It completes :678 (B4's
    blocked read is released, and WaitForTheLock, CSRT:2019-2023, returns once the writer has left the lock).
  - **The await.** Only then does it await the observation, within the bound. An await before :677 would wait on a run
    held at its read, and an await between :677 and :678 on a run blocked at B4's read. Either would hold the case
    to its bound, which is why plan:2720-2722 and :2744-2746 order it this way.
  - **The advance.** After WaitForTheLock, the writer reaches Task.Delay without blocking (Provider:302-351 do nothing
    for an applied Valid; then :466-471, :441-453 and :502-504). The observation completes after Clock.CreateTimer
    returns, through a RunContinuationsAsynchronously source, so the case's continuation does not run inside the
    run's call. The advance at :683 then cannot land between :502 and :504.
  - :680 and :682 may sit on either side of the await.
- **The other two cases** satisfy the same order.
  - Revocation: arm between :265 and :266, and await before :272. :271's RevokeAsync may sit on either side.
  - Valid-user: arm between :364 and :365, and await before :370. :369's Hang may sit on either side.
- **The scan**, checked against every advance in CSRT:
  - reconnect: :425 stops one minute before validatedAt + 2I, and a late registration can only make the wait later,
    so :427 holds either way;
  - lockout (:328), not-due (after :228) and older-validated (after :459): no advance follows the applied Valid;
  - superseded-valid: run A's Valid never reaches B4 (:1257-1258). :1248 brings nothing due, and :1252 brings due run
    B's first wait, registered inside :1237's set;
  - every other advance brings due a first wait registered in the case's own set, or a deadline registered before an
    awaited call, or brings nothing due (O7);
  - the TestThread cases advance nothing, and CircuitStateWriteTests only reads the clock (:65, :127, :198, :458,
    :567).

### 6. H39 to H47 and the clarifications of 2026-12-15

- **H39 to H44, in DB review.** Each is applied with no contradiction:
  - H41's scope: plan:1035-1039;
  - H42, with its consequence for 27c0088: plan:1040-1043;
  - H43's inputs: plan:968-971 and :1053-1055, with H27's record kept (plan:961-965);
  - H44's limits, with DBR-2 open: plan:1056-1058 and :972-973.
- **H45.** B2 and B11 now describe the in-lock parse. B11's prohibitions (plan:2407) stay.
- **H46.** B4 quotes the code's texts, and no production code changes.
- **H47.** Each of its terms is applied:
  - the order: plan:1242-1246;
  - the observation before the advance: plan:1789-1791 and :2716-2722;
  - the three behaviours kept apart: plan:1805-1809 and :2768-2774;
  - the timeout's cause unknown: plan:809, :1815 and :2747-2748;
  - no bound lengthened: plan:2732;
  - the fix in tests, with any production change going to the human first: plan:812-815;
  - S3's cells pending: plan:3329-3341.
  F1 corrects an account inside that bullet and leaves each of these terms as decided.
- **The clarifications of 2026-12-15.** No concrete contradiction in either:
  - F4 stays a condition that 7c verifies, and the roadmap does not change (plan:16-34, :776-779);
  - Phase 3's db-review takes the two facts.txt files and plan-1.sqlplan of the `9f4e3a1` run as inputs, and assesses
    the call's frequency separately, with the 27c0088 records kept as history (H43; plan:729-732, :968-971,
    :1053-1055).

### 7. Observations (no change required)

- **O1.** plan:959-960 still names only the reader and the EF Core version. H42 (plan:725-728) and plan:1042-1043
  carry the SqlClient extension, including its consequence for 27c0088, so a reader of the block is not misled.
- **O2.** The package-graph bullet (plan:1044-1049) records an unfiltered
  `dotnet package list ... --include-transitive --no-restore`, which prints headers and every top-level and
  transitive package, yet says the file holds four lines.
  - UNVERIFIED (I did not open the file): either the file holds more than four lines, or the recorded command line
    omits a filter.
  - Settled by the line counts of `graph-before.txt` and `graph-after.txt`, and by the main session's exact command
    line.
  - H43 accepted the record as given, and nothing in Phase 3 reruns the command.
- **O3.** plan:2765-2766 says that the rule applies to the DemoDisable case "when it is written". plan:3150-3152 adds
  "if it falls within that rule's scope". The rule's own condition (plan:1789-1793) governs, so the two agree.
- **O4.** The member's contract (plan:2240-2245) leaves three things open:
  - what a second arming does;
  - whether "Clock's own time read directly at that point" is read before or after delegating;
  - what the coder does if an observation never completes.
  With one arming per case and no advance in the window, the first two change no outcome. On the third, plan:2727
  makes a missed observation a failure at the bound, and code review checks the match (plan:2778-2780), so the
  match condition cannot be loosened silently. Optional: a one-line stop-and-report.
- **O5.** B11's verdict branch (plan:2392-2399, unchanged since r18) does not name what Provider:213-232 do: the
  ApplyBefore compare and its mapping, the anonymous allocation of a verdict sign-out, and `TakenByItsRun`. B4
  (plan:2296-2298) names them. Pre-existing, and H45 is scoped to the state set.
- **O6.** C5's "a clock advance that lands before registration shortens the wait" (plan:1470-1471) treats the clock
  read and the timer creation as one point. The registration rule (plan:1801-1803) and the reconnect bullet
  (plan:2752-2753) separate them. Read as "before the read made at registration", C5 is accurate. Pre-existing.
- **O7.** The scan's catch-all (plan:2758-2760) leaves out advances that bring nothing due (for example CSRT:223,
  :456, :532 and :626). Its operative clause, "none follows a Valid that B4 applies", is what the rule needs, and it
  holds.
- **O8.** No green run reaches the new fixture's other branches: a non-matching call, and Disarm of an incomplete
  observation. They are verified by code review, as plan:2778-2780 says, which follows the fixture practice of the
  earlier phases.

### 8. UNVERIFIED claims and what settles each

- **U1.** Task.Delay(TimeSpan, TimeProvider, CancellationToken) calls CreateTimer before it returns, with the whole
  milliseconds of the remaining time as dueTime and Timeout.InfiniteTimeSpan as period.
  - Settled by dotnet/runtime's Task.cs (DelayPromise) at the runtime the tests run on (`dotnet --list-runtimes`).
  - Or by a temporary recording of (dueTime, period) in SessionTimeProvider.CreateTimer during the three cases.
- **U2.** FakeTimeProvider 10.10.0 anchors a timer at its own current time plus dueTime when CreateTimer runs. Settled
  by the dotnet/extensions FakeTimeProvider source at the 10.10.0 tag.
- **U3.** Behaviour (ii), including WakeWaiters' re-entry gate.
  - Settled by the same source.
  - If SessionVerdictServiceTests.cs:467-468 and CookieSessionRevalidationTests.cs:351-352 have been passing, that is
    consistent with (ii), but it does not prove it.
- **U4.** No other component calls CreateTimer on the registered TimeProvider with an infinite period at exactly dueAt
  inside an observation window.
  - Settled by a temporary recording of the CreateTimer calls, with stack traces, during the three cases.
  - If it fails, the case fails closed (section 3).
- **U5.** That the three cases and ProviderLogs pass with the coder round's change, and that the new member builds
  without warnings under `latest-recommended` with warnings as errors. Settled by Phase 3's Validation
  (`dotnet build -warnaserror`, `dotnet test`, `dotnet format --verify-no-changes`) and by the tester's /gate on the
  round's HEAD.
- **U6.** O2's line count.
- **U7.** The caller's facts: the commits, blobs, hashes, the records check and the diff's provenance.

## Required changes

- **R1 (F1). Text only, in plan:2768-2776, the evidence standard's paragraph "How each behaviour is shown".** No code,
  test, Files, Signatures, Validation or mutation row changes.
  - **(a)** Replace "the one check known to rely on it, the valid-user case's token check (:377-380), relies on it
    only to catch the regression that the Phase 3 code review's F7 names". The replacement accounts for every check
    in CircuitSessionRevalidationTests at `9f4e3a1` whose protective value rests on behaviours kept apart:
    - **On (ii).** The assertions, on the line after an advance that stops one second before a deadline, that the
      read's token is still live: :377-380, :532-534, :861-862 and :1750-1752. Each catches a deadline that falls
      earlier, and only if (ii) holds.
    - **On (ii) and (iii) together, both running inside the advancing call.** The point-in-time checks right after
      an advance that stops short of an instant, that no further read happened or that the state is unchanged:
      :223-226, :370-372, :425-427, :456-457, :535, :626-627, :683-686, :728-729, :863, :1248-1249 and :1753. Each
      catches a wait that falls due early.
    - State that on the code under test each of these holds either way. The planner may name the class of checks,
      with these lines as its members, instead of listing them in the sentence.
  - **(b)** Scope "on the code under test no case's outcome depends on it" to CircuitSessionRevalidationTests and
    CircuitStateWriteTests. Record that on the same shared session host, SessionVerdictServiceTests.cs:467-468 and
    CookieSessionRevalidationTests.cs:351-352 each assert, on the line after `_host.Clock.Advance(OneSecond)` and
    with no await between, that a token is cancelled, so whether they pass depends on (ii). Their passing runs are
    consistent with (ii) and do not prove it (plan:2782-2784).
  - Keep the conclusion at plan:2774-2776, and H47's terms, as recorded.
- **Optional, not required:** O4's one-line stop-and-report.
