Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..143f0d1497aae416afada4d24546122506cf3b8e
Head: 143f0d1497aae416afada4d24546122506cf3b8e

## Findings

`plan:N` is line N of the plan at `143f0d1`.

### What I read and what I could not do

I read:
- the whole plan, the sixth re-review, and the third re-review's J3, where the read rule comes from;
- these source files:
  - RevalidatingIdentityAuthenticationStateProvider.cs, Envanex.Web.csproj and SecurityStampRevalidationTests.cs, which r7's new text cites;
  - Program.cs, JwtAuthenticationExtensions.cs, CookieSignInService.cs and EnvanexAuthenticationEvents.cs;
  - IdentityService.cs, IdentityInfrastructureExtensions.cs, DemoAccountSeeder.cs, RefreshTokenService.cs (:40-179, :315-342) and appsettings.json;
- these test and build files:
  - EnvanexWebApplicationFactory.cs, SqlServerFixture.cs and Envanex.IntegrationTests.csproj;
  - Directory.Packages.props, .editorconfig and .github/workflows/ci.yml;
- one Learn page: "async (C# reference)".

I have no shell, so I built, ran and diffed nothing. I took the advisor's hunk map as given and read every section it names.

The code anchors in r7's new text match the files:
- Envanex.Web.csproj:4 is `<InternalsVisibleTo Include="Envanex.IntegrationTests" />`;
- SecurityStampRevalidationTests.cs:57 calls `provider.ValidateSecurityStampAsync`;
- the provider's :16-18, :55-80, :65 and :77 hold what the plan says.

The older anchors I spot-checked also match:
- IdentityService.cs:50, :75, :82, :90 and :96;
- IdentityInfrastructureExtensions.cs:57 and :59;
- CookieSignInService.cs:58-80;
- EnvanexAuthenticationEvents.cs:10-17 and :49-52;
- DemoAccountSeeder.cs:61-63, :70-71, :113-116 and :135-166;
- RefreshTokenService.cs:50-68, :84-91, :157-170 and :164-167. `IsLostRotationRace` (:321-323) catches the concurrency failure and 2601/2627, not 547, as the refresh row of Deletion while serving assumes;
- appsettings.json:19 and :25;
- EnvanexWebApplicationFactory.cs:63 and :78-82;
- SqlServerFixture.cs:50 and :228-236.

H1 to H16 bind. Any claim of mine that no Learn page or advisor record settles is marked UNVERIFIED, with what would settle it.

### Required

**S1. The one part of the store rule left to code review can be observed without a seam, using the holder technique the plan already uses. The plan's reason for leaving it to code review does not hold, so the plan's own standard requires a test.**
plan:1508-1515, :1573-1577, :242 (the R1 row's last two sentences).

- **What the plan says.**
  - B11 checks each part of the store rule "by a test that observes it without a seam where one can" (plan:1508).
  - It leaves one part to code review: "That a verdict discarded as superseded stores nothing" (plan:1514-1515).
  - The reason it gives (plan:1574-1576, and the same in the R1 row): "no seam-free test can place a store of run A's after the setter's, because run A's discard and the setter's after-lock steps run at the same time".
- **Why the reason does not hold.**
  - It is true of the late-invalid case's construction, where the setter's set leaves the lock before its after-lock steps.
  - It is not true of every construction. The plan already has a holder thread that keeps the provider's lock while it makes a write re-entrantly:
    - the disposal-discard holder disposes the scope while it holds the lock (plan:1663-1667);
    - the exit-race holder sets S2 while it holds the lock (plan:1765-1770).
  - The same technique places run A's discard after the newer set's store, every time:
    1. A holder thread enters the provider's lock before read A is released, as in the disposal-discard case.
    2. Read A is released. The test awaits 3003 for the user. By C11 and B4's no-token rule, run A goes to B4's lock and waits for the holder.
    3. Still holding the lock, the holder sets a newer principal whose run waits for its due time. All of that set's after-lock steps run on the holder thread before the holder releases the lock: cancel run A's source and attach its disposal, start run B, store run B's task, deliver, log.
    4. The holder reads `CurrentRun` (B11's first way) and records it. That read trivially meets the read rule, because run A cannot enter the lock yet.
    5. The holder releases the lock. Only now can run A enter. It compares, discards and writes 3204.
    6. The test awaits 3204, run A's task and the holder's `Completion`. It then reads `CurrentRun` (B11's second way).
  - With the store rule kept, that read returns the holder's recorded task.
  - If a superseded discard stored a completed task, that store could only land after the holder's store. The read would then return a completed task, and the check would fail every time.
- **What the construction needs.**
  - No seam: `FindLock` and `StartThread` are already planned.
  - No `...Under` trigger armed. Run B's first clock read happens on the holder thread while it holds the lock, so such a trigger would take that read (plan:862-863).
  - Care with subscribers. The set delivers while the lock is held, so a subscriber the case attaches runs under the lock and must record nothing that depends on that.
  - The case also reaches B4's compare, so M12 would fail it too.
  - It should not replace the late-invalid case. That case's setter `Completion` keeps the role the code-review list gives it: it reports an `ObjectDisposedException` when the ownership interleaving happens (plan:1571-1573). A holder cannot produce that interleaving, because run A is blocked while the holder cancels.
- **Why it matters.**
  - The run-await rule depends on the late-invalid setter's capture (plan:987-989, :1649-1654), and that capture rests on this part alone.
  - Suppose a coder lets a superseded discard store a completed task. Then:
    - every planned test still passes;
    - the setter can capture a task that another code path wrote;
    - the comment's invariant (plan:1293-1296) is false after such a discard.
  - This is the gap r6 R1 named: such a coder "passes every test and leaves the comment's invariant false". r7 states the rule but leaves that part untested on a reason that does not hold.
  - H15 makes "argued" the last resort for B4's superseded branch, and this is a property of that branch. I do not count the code-review item as going against H15, though: H15's text is about reaching the compare, and the late-invalid case reaches it.
- **Severity.**
  - In effect, low. As r6 found, run B has no late step, so even a wrong capture leaks nothing into a later test. This is my reading of B3 and B5, not a runtime observation.
  - In the plan, it is a defect: a false claim, and a standard the plan sets for itself and does not meet.

### Observations (no change required)

- **O1. Change 10's check that a set stores its run's task (plan:1736-1738).**
  - The text says the task "is the same task, a run that waits for its due time, so the set stored its run's task before it delivered".
  - The "same task" comparison catches a store after the delivery.
  - It does not catch a set that always stores a completed task: the subscriber and the test would both see that completed task, unless the test asserts that it has not completed.
  - Change 10's first read would usually catch that defect too, but only by accident of the implementation's initial value.
  - The nested-set case already writes the assertion out: "has not completed, and no read beyond the setup's has happened" (plan:1744-1745). The same words in change 10 make its check deterministic.
- **O2. The no-run store is checked for one of its two kinds.**
  - The store rule names two kinds of set that start no run: B2's no-run branches, and every set after `Dispose` (plan:1480-1481).
  - `Provider_AfterDispose_ShouldStoreAndDeliverANewStateButStartNoRun` observes only the second.
  - The pending-task case's "`CurrentRun` is completed" (plan:1686-1687) runs on a fresh provider. There the initial value cannot tell a store from no store.
  - So the R1 row's "Each part of the store rule is checked ... except one" (plan:242) is slightly wide.
  - A cheap check of the first kind:
    1. Set an authenticated principal and capture its run.
    2. Set an anonymous or unreadable state.
    3. Check that `CurrentRun` is a completed task and not the captured one.
- **O3. "On a pool thread" (plan:997-999, :1727) is a runtime claim stated as fact.**
  - A run started inline on the test thread resumes through whatever context the test thread carries:
    - xUnit 2.9.3 (Directory.Packages.props:46) runs test methods under a `SynchronizationContext` of its own (my reading, UNVERIFIED);
    - the repository uses no `ConfigureAwait` and switches CA2007 off (.editorconfig:15).
  - Whether that context runs the continuation on a pool thread depends on whether the runner also installs its max-concurrency context (UNVERIFIED).
  - The rule's conclusions do not depend on this. They need only that the step can run after the disposal, which holds on any thread. "On another thread", or the mark UNVERIFIED, would make the two sentences exact.
  - Reading xUnit 2.9.3's test invoker and assembly runner, or recording `Thread.CurrentThread.IsThreadPoolThread` in the sign-out setup's first run, would settle it.
  - One consequence, if that context has a single worker: a run blocked at B4's lock or in a blocked subscriber would also hold up the test's own continuations, so the 10 s bounds could not fire. That is my reading, UNVERIFIED, and it needs a one-processor machine.

### Item 1. "Review response, re-review r6"

| # | Pointed text exists | Taken or resolved as the section says | What remains |
|---|---|---|---|
| R1 | Yes:<br>• the comment, plan:1293-1296;<br>• B11's after-lock order, plan:1472-1477;<br>• the store rule and B11's limit, plan:1479-1488;<br>• the read rule and the one set, plan:1490-1506;<br>• the checks, plan:1508-1515;<br>• B12, plan:1516-1522;<br>• the code-review item, plan:1573-1577;<br>• the late-invalid capture, plan:1649-1654;<br>• the observations in change 10 (plan:1733-1738), the nested-set case (:1742-1746), the disposal-discard case (:1670-1672), `Provider_AfterDispose_...` (:1680-1683) and `Provider_ForAValidUser_...` (:1603-1605);<br>• the run-await rule, plan:987-990;<br>• rows 10 (:91), J3 (:189) and Y1 (:228) | Yes, as r6 stated it:<br>• which writes store, what each stores and where: r6's example, word for word;<br>• the capture of run B named in the late-invalid case;<br>• the read rule restated as r6's second option ("no other write's store can land between the store it relies on and the read"), which also covers the nested-set read;<br>• the reason the capture is safe: a superseded discard stores nothing;<br>• "the one such set" kept true (Item 4) | S1: the new paragraph on how each part is checked, and the code-review item, say the superseded-discard part cannot be observed without a seam. It can. O1 and O2 refine the check list |
| O1 | Yes, plan:211-215 | Taken. Wording the human approved; not re-reviewed | — |
| O2 | Yes, plan:1210-1212 | Taken. The sentence now says "could not make the case pass without the branch under test", and both clauses support it: an advance taken before the release fires the deadline and logs 3001; one taken after it still shows the cap to the validator | — |
| O3 | Yes, plan:1000-1006 and the Y1 row, plan:228 | Taken. The second late step is marked UNVERIFIED, with what settles it, and the rule rests on the first step | O3 above concerns the first step's "pool thread" wording, not the step |
| O4 | Yes, plan:91 | Taken. Row 10 points at the external-writer race's change | — |

"No mutation row changes" holds: the table at plan:2246-2277 has r6's rows.

### Item 2. H1 to H16

No sentence goes against a decision, and none goes beyond one.

- **H1, H9.** Not touched. See Item 3.
- **H2.**
  - No seam is added. `CurrentRun` stays the one test-facing member (plan:817-818, :1516-1522).
  - A sign-out write now stores into it. That changes no production behaviour, because nothing in production reads it.
  - S1's construction adds no seam either.
- **H15.**
  - The late-invalid and disposal-discard cases keep their sequences of observed facts. The setter's capture is an addition to them.
  - The code-review item is discussed under S1. I do not count it as going against H15.
- **H11, H16.** Not touched.
- **H3 to H8, H10, H12 to H14.** Not touched by r7.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.

- A search for tolerance, slack, grace, leeway, approximate, margin and skew finds two kinds of match:
  - prohibitions: plan:83, :272, :291, :372, :400 and :2322-2323;
  - the existing `ClockSkew` fact, plan:390.
- These are r6's matches at shifted lines. r7 adds none.
- The store rule and the captures are test-facing and move no instant.

### Item 4. `CurrentRun`

**The comment, the after-lock order, the store rule and B12 agree.**

- The comment (plan:1293-1296) and the store rule (plan:1479-1486) name the same stores:
  - a state set stores its run's task, or a completed task when it started none;
  - a run's own sign-out write stores a completed task;
  - nothing else stores.
- Both place the stores after the lock and before the delivery. The after-lock order (plan:1472-1475) places them after the new run starts.
- The comment's invariant is qualified by B11's limit (plan:1487-1488).
- B3's "writes only its discard record" (plan:1362-1364) now agrees with the store rule.
- B12 defers to B11 (plan:1521-1522).
- "It runs inline to its first await" (plan:1474) is settled by Learn (Item 5).

**Does every `CurrentRun` read the plan names meet the read rule?** Yes. One read rests on the part S1 concerns.

| Read | Way | What else may be writing | Meets the rule |
|---|---|---|---|
| Run A's capture right after the overdue set: late-invalid (plan:1643-1644), disposal-discard (:1662-1663), change 10 (:1734); the run-await rule also binds the other sign-out-setup cases | First, test thread | Nothing | Yes |
| The late-invalid setter (plan:1649-1654) | First, on a `TestThread` | Run A's superseded discard; run B is waiting for its due time | Yes, by the superseded-discard part, which only code review checks today (S1) |
| Disposal-discard, final (plan:1670-1672) | Second, after run A's task and the holder's `Completion` | Nothing | Yes |
| `Provider_AfterDispose_...` (plan:1681-1683) | First, test thread | The pre-`Dispose` run, which ends through its token or by a discard; neither stores | Yes |
| `Provider_ForAValidUser_...` (plan:1603-1605) | Test thread, after `WaitForCallAsync(2)` | Nothing. On the run's own path, the applied `Valid` came before the second read started, so a store from it would already show | Yes |
| The pending-task case (plan:1686-1687) | First | Nothing | Yes |
| Change 10, first read (plan:1733-1735) | Second, after run A's task | Nothing | Yes |
| Change 10, subscriber and test read (plan:1736-1738) | The subscriber reads during the set's own delivery on the test thread; the test then reads the first way | Nothing; run A has ended | Yes |
| The nested-set subscriber (plan:1742-1743) | First, on run A's thread during run A's delivery | Run A's sign-out write, which stored before it delivered | Yes |
| Nested-set, final (plan:1745-1746) | Second, after run A's task | Nothing; the nested set returned inside run A's delivery | Yes |
| `CircuitSessionRevalidationTests` captures (plan:1585-1586) | First, test thread | At most a superseded run that waits or reads, which stores nothing | Yes |

**Does every case under the run-await rule capture each run it starts?** Yes.

- The rule binds every case in `CircuitSessionRevalidationTests` and `CircuitStateWriteTests`, and `DemoDisable_ShouldSignTheDemoCircuitOutAtItsNextCheck` (plan:1008-1010).
- So the sign-out setup's run A is captured right after its set in every case that uses the setup.
- Change 10's later run is captured on the test thread (plan:1737).
- The nested-set run is captured by the subscriber (plan:1742-1743).
- Run B in the late-invalid case is captured by the setter (plan:1649-1651). That closes the gap r6 named, subject to S1.
- These sets start no run, so they have nothing to capture:
  - the external-writer race's newer state (plan:1750-1752);
  - the states in the delivery cases (plan:1727-1728).

**Is each part of the store rule checked where the plan says, and would each check fail if its part were broken?**

| Part | Where the plan checks it | Fails if broken |
|---|---|---|
| A set stores its run's task | Change 10's later set | Yes, against a store after the delivery. Against "always a completed task", only when "has not completed" is asserted (O1) |
| ... before it delivers | Change 10: the subscriber's read equals the test's | Yes. A store after the delivery shows the subscriber the earlier completed task |
| A set that starts no run stores a completed task | `Provider_AfterDispose_...` | Yes, for sets after `Dispose` ("not the captured one"). B2's no-run branches are not observed (O2) |
| A run's sign-out write stores a completed task | Change 10's first read | Yes: "not run A's task" |
| ... before it delivers | The nested-set case's final read | Yes. A store after the delivery would leave a completed task in place of the recorded run |
| `Dispose` stores nothing | The disposal-discard case's final read | Yes |
| A discard for a disposed provider stores nothing | The same read | Yes |
| An applied `Valid` stores nothing | `Provider_ForAValidUser_...` | Yes |
| A superseded discard stores nothing | Code review (plan:1573-1577) | Observable without a seam (S1) |

**Is "the one such set that would start a run" (plan:228) true under the store rule?** Yes.

These are the sets the plan names, other than the external-writer race's newer set:
- **The late-invalid newer set.** The only write overlapping it is run A's superseded discard, which stores nothing.
- **The nested-set subscriber's set, and the newer sets in the notification-order and two-states cases.** They are made during run A's delivery, after run A's store.
- **S2 in the exit-race and exception-path cases.** It is made during S1's delivery, after S1's store.
- **The later sets in change 10 and `Provider_AfterDispose_...`.** They come after every other write has ended, or after `Dispose`, which stores nothing.
- **The repeated, reconnect and supersede sets in `CircuitSessionRevalidationTests`.** The superseded run is waiting or reading.

So the external-writer race's newer set is the only one after whose store another write's store, run A's sign-out store, may land (plan:1502-1505). The claim rests on the superseded-discard part, which S1 concerns, and on placing the store before the delivery.

### Item 5. Claims stated as fact without a record, a Learn page or UNVERIFIED

- **Settled by Learn:**
  - "it runs inline to its first await" (plan:1474). Learn, "async (C# reference)": "An async method runs synchronously until it reaches its first `await` expression."
  - Lock re-entry (plan:1666-1667, :1766), as in earlier rounds.
- **Stated as fact, not marked:** "on a pool thread" (plan:997-999, :1727). See O3. The plan's conclusions do not rest on it.
- **Not a framework claim, but false by the plan's own technique:** "no seam-free test can place a store of run A's after the setter's" (plan:1575-1576). See S1.
- **My own claims, UNVERIFIED:**
  - S1's construction behaves as described. The case's first run would settle it.
  - O3's reading of xUnit 2.9.3's synchronization context.

## Required changes

1. **S1. The superseded-discard part of the store rule** (plan:1508-1515, :1573-1577, the R1 row at :242). Do one of the following:
   - Name a case that observes it with a holder thread. For example, add a holder variant beside the late-invalid case:
     - the holder enters the provider's lock before read A is released;
     - after the test observes 3003, the holder sets a newer principal whose run waits for its due time, records `CurrentRun`, and releases the lock;
     - after 3204, run A's task and the holder's `Completion`, the test asserts that `CurrentRun` is still the recorded task;
     - no `...Under` trigger is armed in it.

     Then:
     - list the case in B11's "How the store rule is checked";
     - remove the part from "Unreached or argued";
     - correct the R1 row's reason.

     Keep the late-invalid case as it is, for its J1 role. Optionally bind a mutation row to the new case: "B4's superseded discard stores a completed task into `CurrentRun`".
   - Or keep the part a code-review item. In that case, replace the reason at plan:1574-1576 and in the R1 row with one that is true, and reconcile it with B11's "where one can" (plan:1508).

O1 to O3 ask for no change. Each one states a one-line fix, in case the planner takes it in the same revision.
