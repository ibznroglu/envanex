Verdict: APPROVED
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 3
Range: 4bc52490f27596246b1c2e7ee3ae311572e712e3..2271cd4ddda2fb61981dedf366001f9e557915b7
Head: 2271cd4ddda2fb61981dedf366001f9e557915b7

## Findings

### What I read

- **The changed code.**
  - The diff (.git/p3-r1/fix.diff) and SessionTimeProvider.cs in full.
  - In CircuitSessionRevalidationTests.cs: the three cases (:245-295, :349-405, :663-718), ProviderLogs (:1629-1675),
    the helpers (:1714-1719, :1833-1936, :1973-2087), and every advance (grep, plus the unclear cases read).
- **Around it.**
  - CircuitStateWriteTests.cs, by grep. The provider (blob 96a4197, unchanged) at :96-180, :185-505 and :638-640.
  - SessionVerdictService.cs:80-262, SessionStateReader.cs and SessionReaderControl.cs:160-320.
  - SessionTimes.cs:80-111, SessionTestHost.cs:14-29, :70 and :114-125, and SessionSettingPins.cs (I = 15 min,
    δ = 15 s, L = 12 h).
- **The plan** at :741-751, :800-816, :850-864, :1841-1869, :2294-2299, :2728-2741 and :2768-2855.
- **Not read.** Nothing under TestResults/ except the two clock-gap logs, and not mutations/M7.txt.
- **No shell.** I ran nothing. The commit, the blobs and the diff are the caller's.
- **References.** `:N` is CircuitSessionRevalidationTests.cs at HEAD, `STP:N` is SessionTimeProvider.cs, and
  `provider:N` is the provider. The first review stands for everything it settled and is not repeated here.

### F1 - Point 1, R1 - met - high confidence, by reading

- **It is option (a), as plan:2728-2737 words it.**
  - :1638 builds the principal with `CreatePrincipalAsync(email, now, now)`, before the stamp change (:1643).
  - The set follows (:1645). `AdvanceTo(now + Interval)` (:1647) comes before both waits (:1649-1650).
- **The capture is the set's own run.**
  - The principal passes its local check, so the set starts a run (provider:262-271, :291-296). The run goes inline
    to `WaitUntilAsync(now + I)` (provider:441-453), where `Task.Delay` stays pending.
  - The set stores the run (provider:310, :314) before `Circuit.Set` reads it (:2018-2020).
  - The only other store is that run's verdict write, which needs the timer. Only :1647 can fire it, after the
    capture.
  - No trigger is armed: the case arms none, and `ResetAsync` (:77) disarmed all earlier ones.
- **The checks are unchanged.** The diff touches :1635-1647 only, :1649-1674 are the old lines, and the records are
  still 3003 and 3202 with `StampChanged`.

### F2 - Point 2, ObserveTimerDueAt - matches plan:2294-2299 and :2768-2786 - high confidence, by reading

- **After the timer exists.** `Clock.CreateTimer` returns (STP:105) before the check and the completion (STP:107-112).
- **The due instant.** Only one-shot timers count (STP:107). The due instant is `Clock.GetUtcNow() + dueTime`, read
  after the creation (STP:111).
  - That read bypasses STP:55-95, so it takes no trigger.
  - No test sets `AutoAdvanceAmount` (grep), so the read cannot move time.
- **Outside `_gate`.** The read is evaluated before `CompleteTheObservation` locks, and `TrySetResult` follows the lock
  (STP:256). `IsObservingATimer` locks only to read one field (STP:233-236).
- **Completes once, on the first match.** A mismatch leaves it armed; a match takes and clears it (STP:249-253).
  Continuations run asynchronously (STP:128).
- **Replaced, or cleared without completing.**
  - A later arming replaces it and leaves the old task incomplete (STP:130-133, as :120-121 say).
  - `Disarm` clears it without completing it (STP:222). `ResetAsync` runs `Disarm` first (SessionTestHost.cs:122), and
    each case runs it in `finally` (:292, :400, :714).
- **With nothing armed, unchanged.** `Clock.CreateTimer` gets the same call and the same return.
  - A one-shot timer also takes `_gate` once.
  - No `_gate` holder calls out (STP:60-85, :130-133, :208-223, :247-254), and `Lock` is reentrant, so nothing
    blocks.
- **UNVERIFIED: what the match needs from `Task.Delay`.** It needs an infinite period, and a `dueTime` that gives the
  instant back.
  - As I read the runtime, `Task.Delay` passes whole milliseconds. Then `remaining` must be whole too, and here it is
    (900 s, 899.5 s, 886 s).
  - Task.cs v10.0.16 (`DelayPromise`) settles it. The 6 green cases after the fix are consistent with it.

### F3 - Point 3, the three cases - in order, at B3's instants - high confidence, by reading

| Case | Call recorded | Arm | Release steps | Await | First advance | Armed instant |
|---|---|---|---|---|---|---|
| Revocation (:245) | :265 | :269 | :270 | :276 | :277 | validatedAt + 2I |
| Valid user (:349) | :369 | :373 | :374 | :379 | :380 | anchor + I (floored at :360) |
| Stamp after read (:663) | :680 | :689 | :690, :691 | :696 | :697 | checkStart + I |

- **Between the release and the await**, only `RevokeAsync` (:275, :1862-1897), `reads.Hang` (:378) and `reads.Pass`
  (:695) run. None advances the clock or releases the verdict. :683 and :685 come before the write, while the read is
  held (plan:2796-2800).
- **Why the instants are B3's.**
  - Each check starts at the instant the case advanced to. That instant is `CheckAsync`'s first read
    (SessionVerdictService.cs:97). The case awaits the reader's call, which follows that read, before it advances
    again. For the valid-user case, :382 already pins this.
  - The next anchor is the floored start (SessionVerdictService.cs:98, provider:463). `DueAt` adds I
    (SessionTimes.cs:89-94), and no instant reaches the cap (provider:443).
  - The revocation and stamp instants are B3's only because `validatedAt` is a whole second (SessionTestHost.cs:70,
    :22-24). See O1.
- **No other case in the two circuit classes needs the rule.** Grouped by what each advance does:
  - first waits registered inside the case's own set: :223/:228, :331, :368, :429, :466/:469, :505, :636/:639, :679,
    :872, :911, :949, :1202, :1244, :1266, :1297, :1372, :1541, :1647;
  - deadline timers registered before an awaited call: :388, :542/:547, :683/:685, :742/:745, :875/:879, :1205, :1247,
    :1745-1774;
  - no run after the set, or no applied Valid: :497/:500, :1345, :1463, :1497, :1262 (run A has ended), :781/:830
    (B4 refuses the Valid);
  - the reconnect case's :435 stops one minute short and checks that nothing fell due, so it is outside the rule
    (plan:2803-2808);
  - CircuitStateWriteTests only reads the clock (:65, :127, :198, :458, :567).
  - `ObserveTimerDueAt` is called only at :269, :373 and :689.

### F4 - Point 4, the logs - as H48 expects - high confidence in what they show

- **The same setup in both logs.**
  - One diff (`index 96a4197..e5e87a1`): one `Thread.Sleep(2000);` between provider:502 and :504.
  - `git diff --exit-code` exits 0 before and after each run, against HEAD and `--cached`, so the provider was
    restored. The filter names exactly the three methods, which is 6 cases.
- **Before the fix: 6 failed, 0 passed, exit=1.** Each failure is a 10 s TimeoutException at the case's own await,
  right after the advance meant to bring the next wait due:
  - "No anonymous notification within 10 s.", at old :274 (4 rows) and old :690;
  - "Read call 2 did not arrive within 10 s; 1 arrived.", at old :375 (SessionReaderControl.cs:174-180).
  - The old line numbers are the fixed file's minus the hunk offsets (:279, :385, :704 and :2064/:2068, less 5, 10,
    14 and 19), so this run used the pre-fix file.
  - Each case took 12 s: the set's 2 s sleep plus the bound. No EndAsync error replaced the first one.
- **After the fix: 6 passed, 0 failed, exit=0, in 28 s.** That fits two 2 s sleeps per case.
- **Limits.**
  - Neither log records HEAD or the test files' blobs. That the fixed file ran is shown only indirectly: green under
    the same gap, and the run time.
  - The open points at plan:2852-2855 stay open.

### F5 - Point 5, a throwing callback on a run's token - none reachable at HEAD - observation, no change

- **The consequence would be wider than a state with no run.** A throw at provider:305 skips :306, :310, :314, :321
  and the logging `finally` (:317-349). That loses three things:
  - the run itself, and the disposal of the superseded source;
  - delivery: if the write held the role (:289, :369), `_delivering` stays true, so every later `PublishUnderLock`
    returns false (:364-367) and no later state change is raised;
  - `Dispose` (:150-151) would also throw, without handing off the disposal.
- **Where the token goes.** It is taken once (:430; the source is created at :638), and passed only to
  `WaitUntilAsync` (:446, :453) and `CheckAsync` (:457). From there:
  - `Task.Delay` (provider:504);
  - the linked source (SessionVerdictService.cs:139), whose token reaches `read.WaitAsync` (:157) and the reader
    (:255). The reader is SessionStateReader.cs:40, whose `FirstOrDefaultAsync(ct)` calls into EF Core and SqlClient;
  - in tests, SessionReaderControl.cs:291 (`WaitAsync(ct)`) and `readStore(ct)` (:270, :298); SnapshotAndHold uses
    `CancellationToken.None` (:311).
- **Who registers on it.**
  - src has no `Register` or `UnsafeRegister` call, no EF Core interceptor and no retrying strategy (grep).
  - So the callbacks belong to the runtime, to SqlClient (the caller's readings), and to EF Core 10.0.16, which those
    readings do not cover. UNVERIFIED: grep `Register(` in EF Core's src/EFCore and src/EFCore.Relational to settle
    it.
- **Inline continuations cannot throw into `Cancel`.** An async MoveNext or a `ContinueWith` delegate keeps its
  exception in its own task (my reading of the TPL; UNVERIFIED). RunAsync catches its cancellation (:474-477), and its
  `finally` completes a handle created with `RunContinuationsAsynchronously` (:640).

### Checklist (one line per item with nothing to report)

- Not touched: money math, Result<T>, setters, invariants and the dependency rule. The round changes tests only.
- Async: every new await is bounded by RealTimeBound on the system clock, and none is sync-over-async.
- Tests: the new awaits synchronize; they assert nothing. The member's branches are checked by reading, as
  plan:2850-2852 assigns. Every changed line belongs to R1(a), the member or the three cases.

### Observations (no change required)

- **O1 - :269, :689 - low.** These instants rely on the host's whole-second rule.
  - If an earlier failed case broke that rule, this case would fail at its bound. It would not advance early.
  - `SessionTimes.DueAt(SessionTimes.FloorToSecond(...), _host.Options)` would compute B3's instant directly, as :360
    does.
- **O2 - :276, :379, :696 - low.** A mismatch ends in a bare "The operation has timed out.". Neighbouring waits wrap
  theirs with context (:2066-2069, SessionReaderControl.cs:176-181).
- **O3 - provider:303-310.** A registration added later that can throw would also leave the delivery role stuck (F5).
- **O4 - STP:107.** A timer created while an arming overlaps it can count as "after arming". This is not reachable in
  the three cases: their matching timer exists only after the release, which follows the arm.

### UNVERIFIED, and what settles each

- The commit, blobs and diff: the caller's output.
- How `Task.Delay` creates its timer: Task.cs v10.0.16.
- Whether FakeTimeProvider 10.10.0's `GetUtcNow` runs due callbacks (STP:109-110): its source.
- EF Core's registrations, and the TPL's handling of exceptions in inline continuations: the EF Core source and the
  runtime source.
- That the cases are green at HEAD without the forced gap: the tester's /gate.

## Required changes

None. O1-O4 are optional; whether to take any of them is not the reviewer's call.
