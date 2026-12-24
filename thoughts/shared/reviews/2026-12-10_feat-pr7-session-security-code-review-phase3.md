Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 3
Range: 4bc52490f27596246b1c2e7ee3ae311572e712e3..91f2fe7388d9b42a43e12a26f357b35a9a9038b2
Head: 91f2fe7388d9b42a43e12a26f357b35a9a9038b2

## Findings

### How this review was done

- **Scope.**
  - Commit 91f2fe7, one commit on 4bc5249: Phase 3 of the plan.
  - Phase 3's Files, Signatures, B1-B12, Tests to add and Validation.
  - What Phase 3 cites from Phases 1 and 2: Y1, the session-host request rule, the shared-host rules, the fixtures, C5,
    C6, C8, C9, C11 and the human's decisions.
- **Citations.**
  - `plan:N` is line N of the plan at HEAD (blob 3b833c79, per the caller's output). Every other file:line is that file
    at HEAD as I read it.
  - "The provider" is RevalidatingIdentityAuthenticationStateProvider.cs. A bare `:N` in a test context is
    CircuitSessionRevalidationTests.cs.
- **Read in full:**
  - the provider (645 lines);
  - CircuitSessionRevalidationTests.cs and CircuitStateWriteTests.cs, which are new files and were read at HEAD rather
    than through the diff body;
  - ProviderLockProbe.cs and StateWriteCounter.cs;
  - SessionVerdictService.cs, SessionPrincipal.cs and SessionTimes.cs;
  - the fixtures SessionTimeProvider.cs, CapturingLoggerProvider.cs and SessionReaderControl.cs;
  - the deleted SecurityStampRevalidationTests.cs, through the caller's diff.
- **Read in part:**
  - the plan:
    - Phase 3 (:1866-2475);
    - TryRead and CheckLocally, and C1-C11 (:1155-1252);
    - the shared-host and session-host request rules (:1453-1496);
    - Y1 (:1498-1530);
    - H11 and H15 (:116-140);
    - the mutation rows (:2916-2952);
  - Program.cs :44-60;
  - SessionTestHost.ResetAsync and SessionPrincipalFactory;
  - the Phase 2 code reviews, for their layout.
- **Grep.**
  - In src:
    - `_lock`, `Lock`, `IHostEnvironmentAuthenticationStateProvider`, `CurrentRun` and `internal`;
    - `ClaimsIdentity.`, `ClaimsIdentityOptions` and `TryRead`.
  - In src/Envanex.Web/Authentication: `AuthenticationStateChanged`, `NotifyAuthenticationStateChanged` and
    `ConfigureAwait`.
  - In the provider: nested-type and `public` declarations.
  - In Sessions/:
    - `_ = circuit.Set(`;
    - the clock triggers and `RecordedReads`;
    - the overdue-principal constructions.
  - In src and tests: `ValidateSecurityStampAsync`, `SecurityStampRevalidationTests` and
    `RevalidatingServerAuthenticationStateProvider`. None matches.
  - In obj/: generated LoggerMessage source. None is on disk.
- **Learn.** `FakeTimeProvider.SetUtcNow`. Its remarks say that timers past the new time "will immediately trigger". The
  page documents v11.0.0, not the pinned version.
- **No shell.**
  - I built, ran, diffed and mutated nothing.
  - The commit, blobs, file list, diff stat and diff are the caller's, taken as given.
  - Every runtime claim below is UNVERIFIED and names what settles it.
- **Not opened:** anything under TestResults/, including TestResults/feat-pr7-session-security/mutations/M7.txt.
- **Out of scope and unchanged.**
  - No cookie value, connection string, password, password hash or security stamp is quoted here.
  - No finding loosens #16 or any other deploy gate.
  - The NuGet advisories are out of scope.

### Summary

- **The production code** implements B1-B12 and the planned Signatures (F10).
  - It departs from the plan in one place. It parses the principal inside the lock, after the clock read; B2 parses it
    before the lock (F2).
  - That changes no decision and breaks none of B11's prohibitions. So it is a decision for the human (D1), not a
    finding.
- **The tests.**
  - The class has 39 methods (48 cases), and CircuitStateWriteTests has 8 (9 cases). Every planned name exists.
  - One case breaks Y1: ProviderLogs' set at :1628 starts a run that the case cannot capture (F1, R1, low).
- **Points B-H.**
  - The narrowed Error check is sound (F3).
  - Every other discarded set is safe (F4).
  - Both 3202 choices fit the plan (F5).
  - Every old assertion is still checked (F6).
  - The coder's added checks change nothing (F7).
  - No B1-B12 guarantee depends on the synchronization context (F8).
  - Program.cs, the lock and the seam are as planned. The 3204 and 3205 texts carry a prefix that the plan's quotes
    lack (F9, D2).
- **Validation.** The coder's account matches the plan's arithmetic, but it is UNVERIFIED until the tester's /gate
  record (F11).

### F1 - CircuitSessionRevalidationTests.cs:1628 - a set that starts a run it cannot capture (Y1) - low, required (R1)

- **The construction.**
  - The principal is due at the set: both its times are `now - Interval` (:1621).
  - The stamp is changed before the set (:1626).
  - The reader is left in Pass.
- **What happens at the set.**
  - The local check passes, because the latest verdict moment is `now + δ`. So the set publishes the principal and
    starts a run (provider :268-271, :291-296).
  - The run runs inline (:310). Its due-time wait is a completed task (:504), so it goes straight into `CheckAsync`.
  - `CheckAsync`'s read goes to the real store, which is asynchronous I/O. The run returns to the set at that point.
  - The set stores the run's task (:314), delivers and returns. `Circuit.Set` then reads `CurrentRun` (:2001).
  - When the read completes, `CheckAsync` returns `StampChanged`. The run's own sign-out write then stores a completed
    task at :314 (the store rule, plan:2106-2108).
  - If that store lands between the set's store and :2001, `Circuit.Set` captures the completed task, not the run.
    `EndAsync` (:2056-2068) then never awaits the run.
- **The rule.**
  - Y1 (plan:1503-1504): "A set after whose store another write's store may still land cannot capture its run that way
    (B11's limit), so such a set uses a state that starts no run."
  - B11's read rule (plan:2116-2120) says the same.
  - Y1 binds every case in this class (plan:1528-1530).
  - Y1 leaves one question UNVERIFIED (plan:1514-1517): can the read's continuation run on another thread while the
    test thread is between :314 and :2001? Y1 does not let a case rely on the answer.
- **The effect is benign today, hence low.**
  - The case awaits 3202 (:1631). The sign-out write logs that record in its `finally` (:337-340).
  - After that, only three steps can still run: the return from `Write`, :466-468, and the run's `finally` (:483-493),
    which disposes the run's own source and completes its handle. None reads the clock, reads the store or logs.
  - So nothing reaches a later case through per-user records, unfiltered counts or `AdvanceOnNextRead`.
  - Even so, the case can silently await the wrong task, and a later change to the run's tail would turn this into a
    leak.
  - The window, a store round trip against a delivery, makes this rare but not impossible.
- Every other discarded set is safe (F4).

### F2 - Point A: B2's principal is parsed inside the lock, after the clock read - no decision changes - decision for the human (D1)

- **The plan** (B2, plan:1960-1962): "The principal is parsed before the lock (`SessionPrincipal.TryRead`, pure).
  Inside the lock, one clock read, then the decision and the write together".
- **The code.** Inside the lock it runs:
  - the disposed-flag read (:239);
  - the one clock read (:240);
  - then `_verdicts.CheckLocally(set.Principal!, now, out session)` (:260). This parses the principal through
    `SessionPrincipal.TryRead`, with the configured claim types (SessionVerdictService.cs:44, :64).

**A.1 - Can the order change a decision at a time boundary? No.** High confidence, by reading.

- **The decision is a pure function** of the principal, `now` and the options.
  - CheckLocally (SessionVerdictService.cs:58-72) reads no clock. Neither do SessionTimes' `EndsAt` and
    `LatestVerdictAt`.
  - `now` is the single in-lock read (:240). In both orders it is the first operation after the disposed-flag read.
- **With a real TimeProvider,** the only thing the order moves is the parse's duration.
  - In the plan's order the parse falls before the read. In the code's order it falls between the read and the publish.
  - Both orders already have a gap between the read and the publish, filled by the decision and the field writes. The
    parse widens it by microseconds.
  - So the code's `now` is at most that much earlier in real time.
  - **Cap or latest verdict moment crossed in that gap.** The principal is published as Valid and its run starts. The
    plan's order does the same when the crossing falls during the decision. The run then closes the gap:
    - `WaitUntilAsync` re-reads the clock (:502).
    - `CheckAsync`'s first read returns without a store read once `ApplyBefore` has passed (SessionVerdictService.cs:113-122).
    - B4's in-lock read refuses a late Valid (:213, :219-225).
    - A run whose due time is at or past the cap waits for the cap (:443-450).
    - So no state outlives `a + I + δ` or the cap.
  - **Session time later than now.** Take a principal stamped by the same clock before the set. Its floored
    `ValidatedAt` is at or before the set's start, so at or before `now` in both orders.
- **With SessionTimeProvider,** every trigger applies per `GetUtcNow` call. The Under triggers apply only while the
  reading thread holds the lock. The set makes exactly one in-lock read in both orders, and the parse makes none.
  - AdvanceOnNextReadUnder: :767 and :816 arm it after the set, and B4's read takes it. At a set, both orders hand it
    the same read.
  - BlockNextReadUnder: only late-invalid's use (:975) blocks a set's read.
    - In the code's order the parse runs after the release.
    - The principal is fixed by the task read once before the lock (:188), and no case mutates it.
    - The other uses (:263, :325, :362, :418, :668; CircuitStateWriteTests.cs:215) block B4's read, which the parse
      does not touch.
  - RecordReadsUnder (:974; CircuitStateWriteTests.cs:76, :139, :214, :299, :595): the same count and the same order.
  - AdvanceOnNextRead: the set's in-lock read is still the first read the set makes.
- **No other rule reads `now`.**
  - The run is anchored at `ValidatedAt` (:295, :434), not at `now`.
  - Nothing else in the section reads it.
  - The overflow guard holds: `EndsAt` and `LatestVerdictAt` are computed only after the later-than-now check
    (SessionVerdictService.cs:64-71; provider :262-263).

**A.2 - What the section holds.**

- One clock read (:240), no await (CS1996 under `lock`) and no I/O.
- Beyond B11's list for a state set (plan:2087-2090: the disposed-flag read, the clock read and the field writes) and
  B2's "decision", it holds:
  - the parse: claim lookups, Guid and long parsing, and the roles list, through CheckLocally;
  - the later-than-now, cap and latest-verdict compares (:262-266);
  - the anonymous state's allocation (:248, :254, :274);
  - the `RunHandle`, a CTS and a TCS (B8 puts this inside the lock, plan:2032-2034);
  - the `Run` and its `EndsAt` (:293-295);
  - the virtual members of `ClaimsPrincipal` and `ClaimsIdentity`, which are now called under the lock.
- Nothing on B11's prohibited list (plan:2098: no event, no cancellation, no disposal, no run start, no logging) runs
  inside. All of these follow the lock:
  - cancel and attach (:303-307);
  - the run start (:310);
  - the store (:314);
  - the delivery (:321);
  - the logs (:326-348).
- A throw from the parse comes before every field write (the first is :287), so nothing is left half-written.

**A.3 - The branches (:245-284), their records and the precedence.**

| Set | Published | Run | Record after the lock |
|---|---|---|---|
| Pending task | anonymous | none | 3202 `PrincipalUnreadable`, user id null |
| Faulted or cancelled task | anonymous | none | 3201 (`StateTaskFaulted`/`StateTaskCanceled`), user id null; no 3202 |
| Unauthenticated | as given | none | none |
| Authenticated, unreadable | anonymous | none | 3202 `PrincipalUnreadable`, user id null |
| Authenticated, a session time later than now | anonymous | none | 3202 `PrincipalUnreadable`, with the user id |
| Authenticated, at or past the cap | anonymous | none | 3202 `LifetimeExceeded`, with the user id |
| Authenticated, at or past the latest verdict moment | anonymous | none | 3202 `DeadlineExceeded`, with the user id |
| Authenticated, valid | as given | starts, unless disposed | none |

The precedence runs in this order:

1. unreadable, or later than now;
2. the cap;
3. the latest verdict moment.

CheckLocally decides the first two, and :262-266 the third.

**A.4 - Options within the seven Files that keep the plan's order without changing the constructor.** These are options
only; I do not choose.

- **(a) Keep the code.** The planner then amends:
  - B2's first sentence (plan:1960-1962);
  - B11's list of a state set's section (plan:2087-2090), so that the parse and the decision come after the clock
    read.
- **(b) Parse before the lock through CheckLocally.**
  - The call is `_verdicts.CheckLocally(principal, DateTimeOffset.MaxValue, out session)`. It fills `session` from the
    configured claim types; SessionVerdictService.cs:57 documents its out value.
  - Inside the lock, the code then compares `now` with `session.Times`.
  - Costs:
    - It re-implements C3's later-than-now and cap compares in the provider.
    - With `MaxValue` as `now`, the later-than-now guard no longer protects `EndsAt` from overflow when `StartedAt` lies
      within L of `DateTimeOffset.MaxValue`. A cookie this host issued cannot reach that, but it is a new throw path.
- **(c) Parse before the lock through TryRead.**
  - The call is `SessionPrincipal.TryRead(principal, new ClaimsIdentityOptions(), out session)`, which parses with the
    default claim types.
  - Today these equal the configured ones: src configures no `ClaimsIdentity` claim type (grep `ClaimsIdentity\.` in
    src finds no match).
  - If one were configured later, the provider would diverge silently from SessionVerdictService.cs:44.
- **Outside the constraint:**
  - inject `IOptions<IdentityOptions>`, which changes the constructor (plan:1905-1909);
  - or add a parse member to SessionVerdictService, which is not among the Files (plan:1868-1897).

### F3 - Point B: the narrowed Error check (:1375-1383) - sound

- **Every Error record that the run, the provider or a service it calls can write:**
  - **Provider 3201 `StateTaskFaulted` or `StateTaskCanceled`.** Category: the provider. User id: null. Written only at a
    set whose task is faulted or cancelled (:342-345).
  - **Provider 3201 `SubscriberThrew`.** Category: the provider. Carries the user id. Written only after the run's own
    sign-out delivery (:478-481).
  - **Service 3002.** Category: SessionVerdictService. Carries the user id. Written only for a store fault that is
    neither the caller's cancellation nor the deadline (SessionVerdictService.cs:189-194).
  - The abandoned read's fault is observed without a log (SessionVerdictService.cs:233-238).
  - The hung reader throws before it reaches the store (SessionReaderControl.cs:291), so EF Core logs nothing.
- **None is reachable in this case.**
  - The superseding set is a completed anonymous task.
  - No sign-out happens.
  - With `Hang(observeToken: true)` the read ends cancelled through the run's token. C7's rule (1) rethrows it before
    any fault classification (SessionVerdictService.cs:165-174).
  - The run ends at :474-477.
- **Can the filter miss a record?** The filter takes both categories whatever the user id, plus any category whose
  message carries the user id. It misses only an Error from another category that does not carry the user id. None is
  reachable here.
- **Can the test pass while B5 is broken?** Each way B5 could break fails a check:
  - a run that faults fails :1373;
  - a run that logs 3201 or 3002 fails :1381-1383;
  - a sign-out fails :1384.
  - "No state change" is not asserted directly here. The disposal case asserts it (:1293-1294), and the supersede
    publishes its own state by design.
- **The check is not order-dependent.**
  - The logs are cleared per case (ResetAsync).
  - Under Y1 every earlier case's runs are awaited before that case ends.
  - The store-throws case writes 3002 before its run's sign-out, which that case awaits.
  - So no earlier record can arrive after this case's `Clear`.
- **Measured against B5 and the plan's text** (plan:2005-2006: "no state change, no Error log"), the check is not
  weakened. It is narrower only than a check on every Error record in the host, which would also catch unrelated
  categories.

### F4 - Point C: the `_ = circuit.Set(...)` sites

- **What is discarded.** It is the same task that `Circuit.Set` captured on the setting thread, right after the set
  (:1997-2005). `EndAsync` awaits it after disposing the scope (:2056-2068), so discarding it loses nothing.
- **A completed task, because no run starts:**
  - :904 and :1363 set an anonymous state;
  - :1517 sets a pending task.
- **A run that waits on the fake clock at the capture.** The principal is not yet due at the set, so no other write can
  store before :2001. The sites are :220, :259, :306, :416, :454, :493, :624, :665, :855, :932, :1237 and :1520.
  - At :416 the superseded first run ends through its token. So does run A at :1237, even after its held read returns
    Valid. Neither stores anything.
- **A run whose read is held,** because `Hang` or `SnapshotAndHold` is armed before the set. The sites are :528, :723,
  :763, :812, :1723, :1727 and :1739.
  - At :1727 and :1739 the superseded runs end through their tokens. C7's rule (1) rethrows, and they store nothing.
- **The exception is :1628 (F1).**
- **CircuitStateWriteTests** has no `_ =` site. Its runs are captured as the plan describes:
  - the sign-out setup holds the read before the set (:649-652);
  - the external-writer set uses an unauthenticated state (:206);
  - the nested-set subscriber reads `CurrentRun` after its own set (:149-153);
  - the delivery cases' sets use `NamedState` and start no run.

### F5 - Point D: Information 3202

**D.1 - The pending task's `PrincipalUnreadable` with a null user id (:247-250, :339).**

- **The plan names this record.** B2 names exactly this record (plan:1963-1964). A pending task carries no principal,
  so no user id can be read.
- **What the record holds.**
  - The structured `UserId` property holds null.
  - In the message, the null renders as "(null)" if the generator uses `LoggerMessage.Define`, which is my reading.
    Otherwise it renders as an empty value. UNVERIFIED: the generated source (not on disk under obj/) or one captured
    message settles it.
- **No plan rule or test names a user id for this record.**
  - :1418-1420 checks only the level and the verdict.
  - The local-check theory exempts its unreadable row (:595-598).
  - C10 (plan:1249) forbids anything but the user id. It does not require one.
- **Shared-host filters do not break.**
  - The per-user matches (`Carries` at :1660-1661, and the per-user waits) need the id in the message. So a null record
    can neither satisfy nor pollute them.
  - The unfiltered counts (:592, :1418) count records since this case's `Clear`, and Y1 keeps earlier cases' records
    out.
  - The same null convention already holds for 3201 at a set (:344) and for an unreadable principal (:158-159, :275),
    as the comment at :507-508 says.

**D.2 - `DeadlineExceeded` at a set at or past the latest verdict moment (:262-266).**

- **It fits the plan's vocabulary.** B4 maps a Valid read at or after `ApplyBefore` to `DeadlineExceeded` unless the cap
  has also passed (plan:2001-2002).
- **It matches CheckAsync.** For this principal at this instant, CheckAsync would return the same verdict without a
  store read (SessionVerdictService.cs:113-122).
- **It keeps B4's precedence.** The cap is tested first: CheckLocally's `LifetimeExceeded` comes before :262.
- **B2 names no verdict for this branch** (plan:1973-1976).
- **It is pinned** by the theory's `PastTheLatestVerdictMoment` row (:558, :571, :592-598).
- **One precedence is not pinned:** the case where both the cap and the latest verdict moment have passed. The
  `PastTheCap` row (:570) was validated one second ago, so only its cap has passed. This is an observation, not a
  finding.

### F6 - Point E: the moved cases - every old assertion is still checked

- **The provider-type test** is now :82-89. Its body is the same, and it resolves from the same
  `_fixture.WebApplicationFactory`.
- **`ValidateSecurityStampAsync_AfterTheUsersSecurityStampChanges_ShouldReturnFalse`** became the `StampChange` row of
  the revocation theory (:240-290):

  | Old assertion | Where it is checked now |
  |---|---|
  | The user exists and is found | :248, and :1914 inside `RevokeAsync`; SessionPrincipalFactory also throws for a missing user |
  | The provider's type | :1965-1966, for every circuit |
  | A principal from the claims factory | :251-253 |
  | The control that validation passes | :261-269; stronger, since the whole first check now runs through the provider |
  | `UpdateSecurityStampAsync(...).Succeeded` | :1848-1849 |
  | Validation then fails | :272-282: the circuit goes anonymous and 3202 carries `StampChanged`; also stronger |

- **The seam the old test called is gone.** `ValidateSecurityStampAsync` matches nothing in src or tests, as B12 asks
  (plan:2145-2146).

### F7 - Point F: the coder's added checks, and information for S3

**The token check in the valid-user case (:377-380).**

- **It changes no planned assertion.** It adds one assertion before :382.
- **The `Hang` at :369 only holds the second read,** so that its token can be observed.
  - :372 and :375 still pin the start of the second check.
  - :382-386 still pin the applied Valid's store rule and the state.
- **What it catches:** a second check whose latest verdict moment is anchored earlier than the floored check start. For
  example, take one anchored at the first check's due time:
  - its token would be cancelled 2 s before `anchor + I + δ - 1 s`;
  - the check would still start at `anchor + I`.
- **What it relies on:** the fake clock firing a due timer within the call that advances it. Learn's SetUtcNow remarks
  say such timers "will immediately trigger", but that page documents v11.0.0. The pinned package's source settles it.

**The overdue principals behind the pending tasks (:1402, :1509, :1547).**

- **They change no assertion.** They make a mutant that awaits the task read the store at once when the task completes.
- **The `CallCount.ShouldBe(0)` checks after completion are point-in-time** (:1424, :1457, :1491, :1525, :1563).
  - They catch a read that happens inside `SetResult`.
  - They may miss a read that is posted to a context.
- **The deterministic carriers of B2's pending rule** are the state, notification, `IsCompleted` and `CurrentRun`
  assertions (:1410-1416, :1452-1456, :1486-1490, :1523-1524, :1559-1562).

**For S3: mutants that could turn red more than their listed tests.** This is information by reading and UNVERIFIED;
S3's logs settle it.

- **M12.** The two listed cases may also fail in `EndAsync`.
  - The stale sign-out drops the newer run's handle (:229 assumes a current generation). `Dispose` then cannot cancel
    the newer run.
  - That run stays on the shared clock and can reach later cases' unfiltered checks. Which cases depends on test order.
- **M13.** Every case whose principal is due at the set and that waits for an immediate read times out:
  - :514, the cooperative repeated case (:649), :707, :749, :793, :954, :1018, :1102 and :1616;
  - the sign-out-setup cases in CircuitStateWriteTests (:654).
- **M14.** Also the cooperative repeated case (:649), which shares the helper.
- **M15.** It depends on how the mutant is written. If the set's clock read leaves the lock, two things change:
  - the in-lock read records (CircuitStateWriteTests.cs:82, :104, :170, :230, :342, :612);
  - late-invalid's armed block (:974-975).
- **M16.**
  - the nested-set case;
  - the exit race;
  - both rows of the throws-during-a-delivery theory;
  - possibly the external-writer race.
- **M17.** Also the deadline case (:793), as M10 did on the cookie side.
- **M24.**
  - both delivery cases;
  - the nested-set case;
  - both throws rows;
  - possibly the external-writer race.
- **M26.**
  - Deterministically: the pending cases past the latest verdict moment (:1453) and past the cap (:1487).
  - Possibly: the pending-superseded (:1525/:1531) and pending-disposed (:1562/:1563) cases. These are the only extra
    reds that come from the coder's additions.
- **M27.** If the mutant registers the provider as a separate service that does not forward to the scoped one,
  `StaticRender_ShouldWriteTheAuthenticationStateOnce` stays green. So it could turn red fewer tests than listed, not
  more.
- **M25, M29, M30 and M31.** No extra reds.
  - Under M31, late-invalid's capture can read the discard's store, but no assertion reads that capture.
- **The valid-user token check** adds a red to none of the listed mutants.

### F8 - Point G: no `ConfigureAwait(false)` - note only

- **Where a run's continuations go.** No await in src/Envanex.Web/Authentication uses `ConfigureAwait`. So a run's
  continuations go to the `SynchronizationContext` of the thread that made the set:
  - in this class, xUnit's;
  - on a `TestThread`, none;
  - in production, possibly the circuit's renderer context. UNVERIFIED: reading `CircuitHost.SetCircuitUser` and
    `EndpointHtmlRenderer` at the pinned versions settles it.
- **No B1-B12 guarantee depends on the context.**
  - The lock is entered and left synchronously and is never held across an await, so its thread affinity holds on any
    thread.
  - B4's checks, B5's filter, B8's ownership and B11's order do not depend on the thread.
  - B8's disposal is pinned to `TaskScheduler.Default` (:166-172).
  - B10's delivery runs synchronously on the writing thread.
- **What the context can change is timeliness.**
  - A busy context delays a due check. The latest verdict moment and B4's in-lock read then turn that delay into a
    sign-out, which fails closed.
  - The other effect is Y1's UNVERIFIED single-worker reading (plan:1517-1519).
- **The former base class** had the same pattern, by my reading of the framework source (UNVERIFIED).
- **`ConfigureAwait(false)`** in RunAsync and CheckAsync is an option for the planner, not a required change.

### F9 - Point H: confirmations

- **Program.cs.**
  - The diff changes only the comment at :52-53.
  - :55 is unchanged.
  - No `IHostEnvironmentAuthenticationStateProvider` registration exists in src; :91-106 checks this.
- **The lock.**
  - The provider has exactly one `System.Threading.Lock` field (:42).
  - It is entered only through `lock` (:112, :140, :197, :387). There is no `Enter`, `TryEnter` or `EnterScope` call.
  - The provider never subscribes to its own `AuthenticationStateChanged`; it only raises it, at :401.
- **No seam beyond `CurrentRun` (:104).**
  - The class is `internal sealed partial`.
  - Its non-private members are exactly the constructor, `GetAuthenticationStateAsync`, `SetAuthenticationState`,
    `CurrentRun` and `Dispose`, as the Signatures list them.
  - Every nested type is private (:69, :78, :87, :534, :559, :609, :636).
- **Events and levels match the plan:** 3201 is Error; 3202, 3204 and 3205 are Information (:509-531).
- **Messages.**
  - The plan quotes no text for 3201 or 3202.
  - For 3204 and 3205 the code adds the prefix "Circuit session " to the plan's quoted texts (plan:1996 and :1999,
    against :524 and :530).
  - No test reads these texts; the tests match on EventId and the user id.
  - This is a decision for the human (D2), not a finding.

### F10 - The production code against Files, Signatures and B1-B12

- **Files and Signatures.**
  - The rewrite matches the base class, the interfaces, the modifiers and the Signatures (plan:1870-1875,
    :1901-1927).
  - The lockout remark is gone, and so is the `ValidateSecurityStampAsync` seam.
- **B1.** There is one write point, `Write` (:185-352). It is reached from `SetAuthenticationState` (:129) and from the
  run (:466).
- **B2.** As planned, except for where the parse runs (F2).
- **B3.**
  - The cap branch is :443-450.
  - The due wait and `CheckAsync` with `LatestVerdictAt(anchor)` are :453-457.
  - The next anchor is `check.ValidatedAt` (:463, :471).
- **B4.**
  - Inside the lock, in order:
    1. the generation compare (:201);
    2. the disposed flag (:205);
    3. one clock read (:211);
    4. the `ApplyBefore` compare (:213);
    5. the mapping that tests the cap first (:222-223).
  - The discard records are written after the lock (:328-334).
  - No token is consulted between `CheckAsync`'s return and the lock (:459-466).
- **B5 and B6.** The run's two catch blocks are :474-481. 3201 at a set is :342-345.
- **B7.** :136-153.
- **B8.**
  - The source and handle are created inside the lock (:291-296).
  - Each owner takes the source out of the field:
    - a superseding write (:286-287, :303-307);
    - `Dispose` (:143-151);
    - the run's own sign-out (:229-230, :487-490).
  - The disposal is a continuation on `TaskScheduler.Default` (:166-172), attached to a handle created with
    `RunContinuationsAsynchronously` (:640).
- **B10.** `PublishUnderLock` (:359-371) and the deliverer loop (:379-420).
- **B11.**
  - The order after the lock (:302-349) is plan:2098-2101's order: cancel and attach, start, store, deliver, log.
  - Only `Published` and `SignedOut` store into `CurrentRun` (:312-315), as the store rule says.
- **B12.** `CurrentRun` is internal and read with `Volatile.Read` (:104).
- **Y1's second step remains,** as the plan records (plan:1520-1526). `WaitUntilAsync` checks no token when the instant
  has already passed (:504).

### F11 - Validation: the coder's account, UNVERIFIED

- **The coder reports:**
  - `dotnet build -warnaserror`: exit 0 ("Build succeeded. 0 Warning(s) 0 Error(s)");
  - Sessions: Passed 137 of 137;
  - Blazor: Passed 17;
  - `dotnet format --verify-no-changes`: exit 0;
  - `dotnet test`: Domain 155, Application 169, IntegrationTests 572;
  - an earlier full build that failed with CS4014.
- This matches the plan's arithmetic: Sessions 137, Blazor 17, and 155/169/572.
- It is a model's report, not evidence. None of it counts until the tester's /gate record shows it.
- The same holds for the framework claims that the plan settles by passing tests (plan:2157-2174). Among them are
  `WaitSleepJoin` on a contended `Lock`, and that static rendering writes the state once.

### Observations (no change required)

- **O1.** The pending-disposed case (:1541-1571) never asserts that the state it compares against is anonymous. :1413
  pins that for the same branch.
- **O2.** ProviderLogs' "never the email" check (:1644-1648) covers only the provider's and the service's categories.
  That is C10's scope.
- **O3.** At a set, the precedence between the cap and the latest verdict moment is not pinned (F5).

### UNVERIFIED claims and what settles each

- **The commit, the blobs and the diff:** the caller's output, taken as given.
- **The coder's build, format and test results, and the framework claims settled by passing tests:** the tester's
  /gate record.
- **Whether a run's continuation can run on another thread** while the test thread is between the set's store and its
  read (F1): reading xUnit 2.9.3's runner, or recording thread ids, as Y1 says (plan:1514-1517). R1 does not depend on
  the answer.
- **That the fake clock fires due timers within the call that advances it** (F7): the pinned FakeTimeProvider source.
  Learn's v11.0.0 page supports it.
- **How a null user id renders in the 3202 and 3201 messages:** the generated logging source, or one captured message.
- **Which synchronization context the hub's and static rendering's sets run under** (F8): `CircuitHost` and
  `EndpointHtmlRenderer` at the pinned versions.
- **F7's information for S3:** S3's logs.
- **The CS4014 build failure in the coder's account:** not in evidence.

## Required changes

**Code.** There is one change. It is low severity and touches a test only. A re-review needs to read only ProviderLogs
(:1615-1656).

- **R1 - CircuitSessionRevalidationTests.cs:1621-1631.** Make ProviderLogs' set one whose run cannot store into
  `CurrentRun` before `Circuit.Set` reads it, as Y1 requires (plan:1503-1504). Choose any one of these:
  - **(a) A principal validated now.**
    - Build it with `CreatePrincipalAsync(email, now, now)` and set it.
    - Then call `AdvanceTo(now + Interval)` before the waits at :1630-1631.
    - The run then waits on the fake clock at the capture, as at :487-497.
  - **(b) Keep the overdue principal and follow the sign-out setup** (CircuitStateWriteTests.cs:646-658):
    - before the set, add `var reads = _host.Reader.For(userId);` and `reads.Hang(observeToken: false);`;
    - after the set, add `await reads.WaitForCallAsync(1);`, then `await reads.ReleaseAsync();`;
    - in `finally`, add `await reads.ReleaseAsync();` before `circuit.EndAsync()`, as the evidence standard requires
      (plan:2389-2390).
  - **(c) Y1's literal remedy: a state that starts no run.**
    - For example, use a principal at its latest verdict moment. The set then writes 3202 `DeadlineExceeded` with the
      user id itself.
    - This removes the run's and the service's records from the case, so (a) or (b) keeps more of what the case
      checks.

**Decisions for the human.** These are not required changes, and I do not decide them.

- **D1 - Point A: where B2's principal is parsed.**
  - The options are F2's (a), (b) and (c), plus the two outside the constraint.
  - If the code stays, the planner amends plan:1960-1962 and plan:2087-2090.
- **D2 - Point H: the 3204 and 3205 texts.** Either the planner records the prefixed texts, or the coder drops the
  prefix "Circuit session " (:524, :530).
