Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..07d661fcb605bbabc48b94e65ee60444b09e0142
Head: 07d661fcb605bbabc48b94e65ee60444b09e0142

## Findings

`plan:N` is line N of the plan at `07d661f`.

### What I read and what I could not do

I read:
- the whole plan and the second re-review;
- the source and test files that the revision's new text and Phases 1 to 4 cite:
  - the circuit provider, Program.cs, CookieSignInService.cs, EnvanexAuthenticationEvents.cs and JwtAuthenticationExtensions.cs;
  - IdentityService.cs, IdentityInfrastructureExtensions.cs, DemoAccountSeeder.cs and RefreshTokenService.cs;
  - EnvanexWebApplicationFactory.cs, SqlServerFixture.cs, CookieAuthHelper.cs and CountingUserManager.cs;
  - IdentityServiceTimingOrderTests.cs:170-198 and DemoAccountSeederTests.cs:150-298;
  - SecurityStampRevalidationTests.cs, DependencyInjectionTests.cs:50-94 and IdentitySeedingScopeTests.cs;
  - docs/roadmap.md:50-81 and :168-215.
- these Learn pages:
  - `CancellationTokenSource`: the class page's Thread Safety section, and `Cancel`;
  - the `UserStore` pages for v10.0.0.

I have no shell, so nothing was built, run or queried.

The commits after `e476486` change only the plan and the r2 review, so the code anchors that r2 checked still hold. I re-checked the anchors cited by the revision's new text, and all of them match.

H1 to H16 bind. Any runtime or framework claim that no advisor record or Learn page settles is marked UNVERIFIED, with what settles it.

### Blocking

**J1. A run's cancellation source has two owners. The run disposes it, and a writer or `Dispose` that took it cancels it later. G1's design keeps this pattern and adds a second path to it.**
plan:1225-1226, :1212-1214, :1262, :1265, :1272-1274, :1186-1188, :1190, :1325-1326.

- **What the plan says about ownership.**
  - B8 (plan:1225-1226): "Each run owns its cancellation source and disposes it when it ends; a write only cancels the superseded run's source, after the lock".
  - B7 (plan:1212-1214): `Dispose` takes the current run's source under the lock and cancels it after the lock.
  - B11 (plan:1262, :1272-1273): a write replaces the current run's source inside its lock. After its lock, the first thing it does is cancel the superseded run's source.
- **Since r2, a run can end without its token.**
  - A verdict that B4 discards, whether superseded or disposed, "ends the run" (plan:1186-1188).
  - From the check's return to B4's lock, the run consults no token (plan:1190).
- **The interleaving.** The plan's own rules allow the following sequence, and the late-invalid test sets it up (plan:1390-1401):
  1. The newer set takes run A's source inside its lock.
  2. The newer set releases the lock.
  3. Run A is waiting at B4's lock. It enters, finds its generation superseded, writes 3204, ends, and disposes its source.
  4. After its lock, the newer set calls `Cancel()` on that source.
- **What Learn says.**
  - `CancellationTokenSource.Cancel` throws `ObjectDisposedException` when "This CancellationTokenSource has been disposed."
  - The `CancellationTokenSource` class page, Thread Safety section: every member is thread-safe "with the exception of Dispose(), which must only be used when all other operations on the CancellationTokenSource object have completed."
- **Consequences.**
  - `SetAuthenticationState` can throw `ObjectDisposedException` on the hub's reconnect path.
  - `Dispose` can throw the same exception on a circuit's teardown. The steps are the same, with a disposal discard (3205) in step 3.
  - A run whose wait is ended by the cancel can also dispose its source inside the canceller's `Cancel` call. The Thread Safety note excludes that as well.
  - The plan sanctions none of these outcomes.
  - Whether a given run hits the interleaving depends on timing. Learn settles that the documented contract is broken.
- **No test catches it.**
  - The late-invalid test allows the interleaving but does not force it. It also does not assert its setter thread's `Completion` (J5), so a throw would pass unseen.
  - The disposal test cannot produce it, because its holder keeps the lock while `Dispose` cancels.
  - A deterministic test would need a seam between a write's lock exit and its cancel. The rule therefore has to be stated in the plan and checked at code review, like the other after-lock rules (plan:1325-1326).

### Required, not blocking

**J2. Advisor point c is confirmed: the absence assertions after 3204 and 3205 race with run A's remaining code.**
plan:1396-1398, :1407-1410, :1194-1197, :1186-1188, :1334-1335, :1436-1455.

- **Why seeing the record proves nothing about completion.**
  - 3204 and 3205 are written after the lock (plan:1194-1197).
  - The run ends only after that (plan:1186-1188).
  - So when the test sees the record, it does not know whether run A has finished.
- **How a defect slips through.** Take a defect that also publishes after a discard, which is the shape G8 describes.
  - It writes its 3202 and raises its notification after the record, on run A's pool thread.
  - The test thread checks for "no 3202 after that 3204" (plan:1397-1398), and for "no 3204 and no 3202 … no notification … the state … still the principal" (plan:1408-1410).
  - These checks run at the same time as the defect's writes, so the defect is caught only when it wins the race.
- **The class preamble would close the window, but the two tests do not carry it.**
  - The `CircuitSessionRevalidationTests` preamble says: "'nothing applied' is asserted after awaiting the generation's `CurrentRun`, captured right after its set" (plan:1334-1335). Both tests are in that class.
  - Both tests list their awaits step by step, and this await is not among them.
  - The evidence standard that governs both tests (plan:1436-1455) does not mention it.
  - A coder who follows either test literally gets the window.
- **The bound mutations are unaffected.** M12, M29 and M30 each fail on the awaited 3204 or 3205 record itself, within its 10 s bound. That failure is deterministic.

**J3. Advisor point b is confirmed: B11's rule for reading `CurrentRun` does not cover a read that follows another thread's write.**
plan:1270-1272, :1463-1466, :1467-1471, :1457-1458, :1120-1121.

- **What B11's rule covers.** Only a read made on the thread that made the set, right after the set returns (plan:1270-1272).
- **Change 10's read.**
  - "The current `CurrentRun`" (plan:1465) is read after the sign-out setup. In that setup, run A made the last write, on a pool thread (plan:1457-1458).
  - The test lists "the generation's `CurrentRun` completes" before that read. Awaiting run A's task orders run A's store before the read, so in fact the read is covered.
  - No rule says this. Read in the other order, the test could see run A's own task before run A stores the value that replaces it.
- **The nested-set test.** "The new state's run is waiting" (plan:1471) follows a write that a subscriber made on run A's thread. Reading it from the test thread needs the same rule. Alternatively, the subscriber records `CurrentRun` right after its own set.
- **Stale value with interleaved writes.** A writer stores its run after its lock. Suppose W1 writes first, then W2 writes and stores its run, then W1 stores its run late. `CurrentRun` then points at W1's run. So "the run task of the current generation" (plan:1120-1121) holds only while no other write is in progress. No planned read happens during concurrent writes, so one sentence fixes this.

**J4. Advisor point a is confirmed: the serving-write theory's name claims a rollback that its own text says it does not exercise.**
plan:1752, :1763-1765, :1316-1320; references at plan:84, :102, :150, :171, :391.

- **The name and the text disagree.**
  - The name ends in `...ShouldFailRollBackAndConvergeOnTheNextBoot`.
  - The test's own text says: "these rows do not exercise the rollback, and M21 is not bound to them" (plan:1764-1765).
- **The assertion cannot show the rollback.** "The boot committed nothing, so the account is as the serving write left it" holds with or without the transaction.
- **The plan applies this standard elsewhere.** It renamed the Valid variant to the path that variant actually takes (plan:1316-1320, H15).
- **Renaming does not go against H14.**
  - H14 asks for a test and a record, and states the behaviour.
  - The behaviour is shown by the M21-bound theories on the same failure path (plan:1986).

**J5. A writer or holder thread's unexpected exception is swallowed into its `Completion`, which no rule requires a test to check.**
plan:1128, :1136-1137, :1452, :1392-1393, :1403-1407, :1488-1492, :1476, :1481, :1496-1497.

- **The current rule.** The evidence standard asserts only "a thread's expected exception" (plan:1452).
- **Threads whose `Completion` is never mentioned.** Three tests start threads and say nothing about their `Completion`:
  - the late-invalid setter;
  - the disposal holder;
  - the exit-race holder.
- **Ambiguous wording.** Three other tests say "`Completion` ends" (plan:1476, :1481, :1496-1497). That reads equally as success or as a fault.
- **What can pass unseen.** A `SetAuthenticationState` or `Dispose` that throws after doing its work would pass every assertion. The `ObjectDisposedException` in J1 is one example, and so is any throw from the scope's disposal on the holder.

**J6. The guard test reads a value that `SessionSettingPins` does not expose.**
plan:699-701, :755-759.

- `Host_WithAnInvalidSessionSetting_ShouldNotStart` overrides the deadline with "the pinned `Auth:Session:RevalidationInterval`, read from `SessionSettingPins`".
- The signature block declares only `Apply(IWebHostBuilder)`.

**J7. The cookie keep-alive rule cannot be met for some values H16 may fix.**
plan:1001-1005, :1030-1034; H16 at plan:138 and :432-433.

- **The rule.** "A request every `RevalidationInterval + 1 min` … until the last renewal falls less than one interval before the cap".
- **Values that break it.** With `I` = 15 min and `L` = 12 h:
  - requests fall at 16, 32, … 704 min;
  - 704 is 16 min before the cap, so the rule asks for one more request;
  - that request falls at 720, which is the cap. It is rejected without a read, and the keep-alive breaks.
- **Other values with the same problem.** The same happens whenever a request lands at or after the cap, for example `I` = 29 or 59 min with `L` = 12 h, or `I` = 15 min with `L` = 8 h.
- **Why it matters.** The shipped values work (r2 checked them). H16 leaves the values to the human, so Phase 2's coder would have to invent a schedule.

### Observations (no change required)

- **O1. B7's "Later writes are stored and delivered but start no run" (plan:1216-1217).**
  - An authenticated state set on a provider that has already been disposed is never revalidated and never capped.
  - By the plan's reading of the framework, no production writer or reader reaches a disposed provider (UNVERIFIED; 7b's live tests observe the hub).
  - So this does not loosen the bound for a live circuit (item 3). Stating that argument, or publishing anonymous after `Dispose`, would make it explicit.
- **O2. The late-invalid test's 3202 assertion could be stronger.**
  - Once run A's completion is awaited (J2), the test can assert "no 3202 for the user" outright.
  - No 3202 for that user is legitimate anywhere in the test (plan:1390-1401).
- **O3. Which key the guard names for a cross-property failure.**
  - For "naming that key" (plan:701) to hold, the guard's message for `ValidationDeadline >= RevalidationInterval` must name `Auth:Session:ValidationDeadline`.
  - The guard's comment (plan:558-560) does not say which key a cross-property violation names.
  - The coder writes both, so they will align.
- **O4. The disposal test disposes its scope twice.**
  - The holder disposes the scope, and then the test's `using var scope` disposes it again.
  - By reading of Microsoft.Extensions.DependencyInjection, a second dispose of a scope is a no-op (UNVERIFIED). The test's first run settles it, and a throw would fail the test visibly.

### Item 1. "Review response, re-review r2", row by row

| # | Pointed text exists | Resolves r2's finding as stated | What remains |
|---|---|---|---|
| G1 | yes: plan:1180-1202, :1212-1219, :1232-1275, :1321-1324, :1402-1412, :1981-1982 | Yes, on every point r2 raised:<br>• the generation moves only on writes (plan:1235), and `Dispose` raises nothing (plan:1213);<br>• B4 compares the generation, then reads the disposed flag (plan:1191-1197);<br>• a state set reads the flag and starts no run (plan:1216-1217, :1260-1261);<br>• B11 lists four critical sections and notes that `CurrentRun` takes no lock (plan:1258-1272);<br>• 3205 marks a disposal discard;<br>• the disposal branch is tested without a seam, with M29 and M30 | J1: who disposes the source that `Dispose` and a write cancel.<br>J2, J3: what the tests do with `CurrentRun`. |
| G2 | yes: plan:1617, :1623-1626, :1831-1835 | Yes. `Armed` has a setter. The test reproduces the refusal on its own user and host: one wrong password, so the reset has a count to reset, then the right password, which answers 401. It then disarms and gets 200 on the same host | — |
| G3 | yes: plan:1646, :1651-1654, :1752-1765, :1986 | Yes. Row 5 and Order fix the sequence: lockout off, then `Viewer`. Each row's setup makes the failing step the first write on that account's row, with the reason given. M21 is unbound from the theory, and the reason is stated | J4: the theory's name |
| G4 | yes: plan:1205-1211 | Yes. The scope is stated, and so is what holds otherwise | — |
| G5 | yes: plan:1766-1776 | Yes.<br>• Learn confirms the four → nine → ten-parameter inheritance chain.<br>• Learn confirms `public TContext Context { get; }` on the ten-parameter `UserStore`.<br>• The cast's type-argument order matches Learn's.<br>• Which type is registered stays UNVERIFIED, with a stop-and-report | — |
| G6 | yes: plan:360-375, :390 | Yes. The assumption is stated, the RCSI case is marked by reading and UNVERIFIED, and Learn is cited for both defaults and for the exclusive-lock rule | — |
| G7 | yes: plan:472-473, :548, :699-702, :1357-1359 | Yes, for the two literals r2 named | J6: the pins' readable member.<br>J7: the keep-alive rule. |
| G8 | yes: plan:1186-1188, :1397-1398 | B3: yes. The test's assertion is present, but as sequenced it is not deterministic | J2 |

### Item 2. H1 to H16

No sentence goes against a decision, and none goes beyond one in a way that matters.

- **H1, H9.** Unchanged. J1 to J3 are about ownership and test sequencing, not about the bound (item 3).
- **H2.**
  - The disposal test adds no seam.
  - `CurrentRun` stays the one test-facing member (plan:751-752, :1276-1281).
  - Re-entry is cited to Learn (plan:1406-1407).
- **H3.** The lifecycle order is now fixed (plan:1646, :1651-1654).
- **H11, H13.** Unchanged in r3.
- **H12.** The follow-up test reproduces the refusal and keeps H12's limit (plan:1834-1835).
- **H14.** Kept: a test and a record, and "No deploy gate is loosened" (plan:391). The theory's name overclaims what its rows show (J4). That is a naming defect, not a departure from H14.
- **H15.** The disposal discard is tested without a seam. The verdict that is both superseded and disposed is listed with its reason, and the order behind M30's red is listed as a code-review item (plan:1321-1324), as H15 asks for a branch left untested.
- **H16.** G7's two literals are now relative to the pinned values. J6 and J7 remain.
- **H4 to H8 and H10.** Not touched by r3.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime for a cookie request or a live circuit, and none adds a tolerance.

- A search for tolerance, grace, slack, leeway and approximation finds only prohibitions: plan:206, :225, :306, :334, :2029-2030.
- What r3's new text does:
  - B4's disposed check only discards. It never applies a verdict (plan:1196-1197).
  - G6's paragraph says which rows apply on which isolation setting (plan:360-375).
  - G7 moves instants only (plan:699-702, :1357-1359).
- The one sentence that leaves a state unrevalidated applies only to a provider that has already been disposed (O1).

### Item 4. G1's design and the disposal-discard test

The test shows that run A's verdict reaches B4's disposed check, and both M29 and M30 turn it red.

**How the test reaches the branch.**
- **The verdict is fixed.** 3003 fixes run A's outcome (C11, plan:676-678). Up to B4's lock, run A consults no token (plan:1190), so the cancel that `Dispose` makes after its lock (plan:1214) cannot divert it.
- **Run A must wait for the holder.** The holder holds the lock from before read A is released until after `Dispose` (plan:1404-1407). So run A can enter only after the holder exits.
- **What `Dispose` leaves behind.** It sets the flag under the lock and leaves the generation alone (plan:1212-1213). The holder makes no write.
- **What run A then sees.** When it enters, its compare finds the generation current and its flag read finds the provider disposed. It discards and writes 3205, whose only writer is plan:1196-1197.
- **Why 3205 is evidence.** Seeing 3205 for the user therefore shows that the branch ran. "Where it must wait for the holder" (plan:1405-1406) is an inference, not an observation, but the conclusion does not depend on it.
- **The cancel under the outer lock is harmless.** Because of re-entrancy, `Dispose`'s after-lock cancel runs while the holder still holds the outer lock. Nothing on run A's token takes the provider's lock at that point.

**Why M29 and M30 turn it red.**
- **M29.** Run A's anonymous is written: the generation is current and the flag is ignored. It is delivered, 3202 is logged, and no 3205 is written. The await for 3205 fails.
- **M30.** The compare fails first, so the discard writes 3204 instead of 3205. The 3205 await fails, and so does "no 3204".
- **Both are deterministic.** Each red comes from an awaited record that never appears, not from an absence assertion (see J2).

**Consistency of B3, B4, B7, B10 and B11.**
- The sections agree with one another on:
  - the write-only generation;
  - no re-raise on `Dispose`;
  - B4's order and its two records;
  - no run after `Dispose`;
  - the four critical sections.
- B6's new scoping follows from them.
- The two gaps are J1 and J3.

### Item 5. Advisor points

- **a: confirmed.** See J4.
- **b: confirmed.**
  - Change 10's read is covered in fact by its listing order, because it awaits run A's task before reading.
  - No rule says so, and the nested-set test has the same need.
  - B11 should state the rule, together with its limit under concurrent writes. See J3.
- **c: confirmed** for the two tests' own sequences. The class preamble (plan:1334-1335) would close the window if a coder carried it into these tests, but nothing in either test or in the evidence standard says to. See J2.

### Item 6. Claims stated as fact without a record, a Learn page or UNVERIFIED

**Settled or marked.** r3's new framework claims are each either settled by Learn or marked UNVERIFIED:
- **Lock re-entry** (plan:1406-1407): settled by Learn, `Lock.Enter`.
- **The exclusive lock held until the transaction completes** (plan:368-369, :1758-1759): settled by Learn, SET TRANSACTION ISOLATION LEVEL.
- **`UserStore.Context`** (plan:1770-1771): settled by Learn, confirmed here.
- **The registered store's type** (plan:1772-1776): marked UNVERIFIED, with a stop-and-report.
- **The RCSI rows** (plan:360-372): marked by reading and UNVERIFIED.

**One unmarked premise.** B8 with B7 (plan:1225-1226, :1212-1214) implicitly assumes that a cancel made after the lock on a run-owned source is safe. Learn contradicts it (J1).

## Required changes

1. **J1. B7, B8, B11, and the code-review items.** Give each run's cancellation source exactly one disposer, so that no path calls `Cancel` on a disposed source and no path disposes a source that another thread may still cancel. One rule that meets this:
   - Whichever party removes the source from the provider's field under the lock cancels it if needed and then disposes it, after its lock. That party is a superseding write, `Dispose`, or the run's own sign-out write.
   - A run that ends by a discard or by its token disposes nothing it no longer holds.
   - State the chosen rule in B8.
   - Make B7's text and B11's after-lock order read "cancel, then dispose" for the party that took the source.
   - Add the rule to the code-review items at plan:1325-1326.
2. **J5. The evidence standard.**
   - Every `TestThread`'s `Completion` is awaited within the real-time bound and asserted to have run to completion, unless the case expects an exception.
   - Name this for the late-invalid setter thread, the disposal holder and the exit-race holder.
   - Change "`Completion` ends" to "completes successfully" where no exception is expected (plan:1476, :1481, :1496-1497).
3. **J2. The late-invalid test (plan:1390-1401) and the disposal-discard test (plan:1402-1412).**
   - Capture run A's `CurrentRun` on the test thread right after the overdue principal's set.
   - After observing 3204 or 3205, await that task within the real-time bound.
   - Only then assert the absence of 3202 and 3204, the absence of notifications, and the state.
   - Optionally, assert no 3202 for the user at all in the late-invalid test (O2).
4. **J3. B11, B12, and the two tests that read `CurrentRun`.**
   - Add to B11's rule: after a write that another thread made, a test reads `CurrentRun` only after awaiting the task of the run that made that write, captured under the first rule. Either way, the read happens only while no other write is in progress.
   - Qualify "the run task of the current generation" (plan:1120-1121) accordingly.
   - Make change 10 (plan:1463-1466) say that it awaits run A's task before reading the current `CurrentRun`.
   - Make the nested-set test (plan:1467-1471) say how it observes the new state's run.
5. **J4.** Rename `SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailRollBackAndConvergeOnTheNextBoot` to a name that claims what its rows show, for example `..._ShouldFailWithoutCommittingAndConvergeOnTheNextBoot`. Update every reference: plan:84, :102, :150, :171, :391, :1752.
6. **J6.** Give `SessionSettingPins`' signature (plan:755-759) the member through which the guard test reads the pinned `RevalidationInterval`, for example the pinned values as constants.
7. **J7. The two cookie cap tests (plan:1001-1005, :1030-1034).** Do one of the following:
   - State a keep-alive schedule that holds for any values the guard accepts. For example: a request every `I + 1 min` while the next one would still fall before `cap - I`, then one request at `max(previous + I, cap - I)`, which is due and falls before the cap.
   - Or state the condition the decided values must meet, with a stop-and-report when they do not.
