Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..28bd400dffea995d2cdeb9ea4ae63a682e71af16
Head: 28bd400dffea995d2cdeb9ea4ae63a682e71af16

## Findings

### How this re-review was done

- `plan:N` is line N of the plan in the working tree. The caller says the tree is clean at 28bd400, where the
  plan blob is 4583ace (the caller's `git rev-parse`).
- **The plan, as read:**
  - the caller's raw diff 27c0088..HEAD;
  - lines :1-680, :678-1136, :1290-1489, :1487-1700, :1840-1880, :2084-2163 and :2401-2669;
  - Grep for every statement of the bound, every "Observed", B9, and every mention of `SessionStateReader`
    and of packages.
- **Records read in full:**
  - the phase 1 db-review and code review r2;
  - `.claude/skills/mutate/SKILL.md`;
  - the nine mutation logs;
  - `process-1/facts.txt`, `process-2/facts.txt`, `setup.txt` and `plan-1.sqlplan`.
- **Read in part:**
  - `Dbr1Measurement.cs.txt` at :1-130, :337-349, :440-519 and :1440-1559, plus Grep;
  - `SessionVerdictService.cs:85-264`;
  - `SessionVerdictServiceTests.cs:37` and :380-512.
- **Also read:**
  - `TestResults/feat-pr7-session-security/tester-verdict.md` (27c0088);
  - `.claude/agents/coder.md` and `planner.md`;
  - `Directory.Packages.props`;
  - `SessionStateReader.cs`;
  - Grep of `DemoAccountSeeder.cs` and `EnvanexUser.cs`.
- **Learn:** SET TRANSACTION ISOLATION LEVEL, and the Transaction locking and row versioning guide, on READ
  COMMITTED with `READ_COMMITTED_SNAPSHOT` OFF and ON.
- **No shell.**
  - I built, ran and queried nothing.
  - The hashes, blob ids and numstats are the caller's command output, taken as given.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.

### 1. Session bound and H18

**F1 - plan:588-590 and :594-598, with :591-593 - the new exception is tied to the start of the read, but the
proof needs the moment the read observes the changed rows - change required.**

- **What the bullets say.**
  - The Lemma claims a Valid's validation instant is "at or before any revocation its read did not see,
    unless that revocation was undone before the read (H18)".
  - Its proof is "a read at or after a revocation's commit R, while R is still in the store, sees R".
  - The claim exempts only an undo committed before the read starts. The proof needs R to be in the store when
    the read observes the rows R changed.
  - The two come apart when the undo commits after the read has started and before it reads those rows.
- **That case exists under the plan's own isolation premise.**
  - The plan states that `READ_COMMITTED_SNAPSHOT` is off, the SQL Server default, on the Testcontainers
    database (plan:641-642).
  - DBR-2 says one statement "can read the stamp before a concurrent change commits and read the role rows
    after it" (db-review:308-309).
  - Learn, SET TRANSACTION ISOLATION LEVEL, with it OFF: "The shared locks also block the statement from
    reading rows modified by other transactions until the other transaction is completed", and "Row locks are
    released before the next row is processed".
- **A counterexample.**
  1. A role removal R commits.
  2. A check starts at `t_c` after R, so `⌊t_c⌋` can be later than R.
  3. Its statement reads the user row (plan-1.sqlplan, NodeId 2).
  4. A transaction re-adding the role holds the new `PK_AspNetUserRoles` key, so the seek (NodeId 6) waits.
  5. That transaction commits, and the seek reads the re-added row.
  - The read did not see R, and R was not undone before the read began. The verdict is Valid, and
    `V = ⌊t_c⌋ > R`, so the Lemma as written fails.
  - The Circuit bullet fails the same way: "Unless R is undone before that read, the circuit is anonymous by
    `R + I + δ`". That check's Valid gives the chain an anchor later than R.
  - The Cookie bullet's "while R is still in the store" does not say at which moment.
- **Where the gap comes from.**
  - With `READ_COMMITTED_SNAPSHOT` ON, a statement reads a snapshot taken at its start (Learn, locking and row
    versioning guide). So the gap belongs to locking reads. The target's setting stays UNVERIFIED (DBR-2,
    plan:539-540).
  - Before this revision there was no exception. A read that started at or after R saw R, because R stayed in
    the store. The gap comes with the new exception's wording.
- **Why it matters.**
  - Session bound is "Binding for Phases 1 to 3" (plan:564).
  - ADR 0009 must carry the bound "with its exact wording (section Session bound)" (plan:553).
  - The code's behaviour is unchanged. The statement of it is wrong for this one case.
- **UNVERIFIED (runtime): that this statement's role-row seek waits on an uncommitted INSERT and then returns
  the row.** A two-session run settles it, on the Testcontainers SQL Server 2022 with
  `READ_COMMITTED_SNAPSHOT` OFF:
  1. Commit a DELETE of one user-role row.
  2. In session A, `BEGIN TRAN` and INSERT the same row.
  3. In session B, run the captured statement (process-2/facts.txt:106-118).
  4. COMMIT in session A.
  5. Session B returns the role.
- **H18 itself needs no change.** Its text (plan:376, "undone before a check's read") is the human's. It says
  only that an undo before the read is not seen, and claims nothing about an undo during the read. Its first
  sentence, that the check compares the role set it reads (plan:374), settles the during-the-read case.

**F2 - plan:2460 (Phase 5, roadmap row :175) - a statement of the bound left unconditional, against H18 - change
required.**

- **The row's two statements.**
  - "A deletion, stamp change, role change or demo disable reaches every cookie request within
    `RevalidationInterval + ValidationDeadline`".
  - The circuit provider "signs the circuit out within the same bound".
- Under H18 (plan:376), a role change undone before the check's read is never seen, so it reaches no request
  and signs out no circuit.
- **Why the revision's reasoning does not cover it.**
  - The revision conditioned Session bound for exactly this case.
  - It relies on the Goal and B9 because they refer to Session bound (plan:408-409).
  - This row refers to no section, and Phase 5 writes it verbatim into `docs/roadmap.md`.
  - The "What changes" list (plan:405-417) does not mention it.
- The sentence is not a gate sentence: plan:459-461 keeps only the gate sentences verbatim. So the planner
  may change it.

**Every other statement of the bound, checked:**

- **plan:445-449, the Goal: no change.** It says "as section Session bound defines it", so the condition
  comes in by reference.
- **plan:1676-1680, B9: no change.** It opens with "As section Session bound" and speaks of "any revocation R
  it has to catch". An undone revocation is not one the circuit has to catch.
- **plan:599-606, the Cap and "Not covered" bullets: no change.** Neither is about revocations.
- **The bound tests: no change.**
  - The tests are plan:1393-1395 (cookie), plan:1850-1851 and :1860-1862 (circuit), and 7b's names at
    plan:35-40.
  - In each, every revocation (a stamp change, a role removal, a role addition, a deletion, a demo disable)
    is applied from the original state and left in the store. Nothing undoes it, so each case holds under H18.
- **plan:29-30, the Slicing rationale: no change.** It is a requirement on 7b's tests, whose revocations stay.
- **plan:2454, roadmap row :174: no change.**
  - A demo disable deletes the account. An enabled boot later creates a new one (DemoAccountSeeder.cs:102
    sets no Id), so the old principal's user stays missing.
  - This is by reading. That EF Core generates a new key is UNVERIFIED. A test that re-enables after a
    disable and sends the old cookie settles it.
- **plan:277-279, H17's consequence sentence: no planner change.** It is the human's text and stays as
  recorded (r10 R2). See O1.

### 2. H18 to H21: recorded once, cited where they govern

- **H18** is recorded at plan:374-386 and cited at :556, :589, :616-617 and :2635-2636. Its rule matches:
  - C7 (4) (plan:968-970);
  - Phase 2's behaviours 2 to 4 (plan:1336-1345);
  - B3 and B4 (plan:1603-1625), including the order: generation, then disposed flag, then one clock read
    inside the lock.
- **H19** is recorded at plan:387-389 and cited in the M2 and M6 cells (plan:2526, :2530).
- **H20** is recorded at plan:390-398 and cited at :530 and :535.
- **H21** is recorded at plan:399-403 and cited at :2520-2521.
- Each is recorded once.
- **No other text says who writes Observed.**
  - In the plan, the word appears only in H19, H21, the preamble and the table (Grep).
  - Grep finds "Observed" nowhere under `.claude/`. SKILL.md's Report section (:37-40) and coder.md (:35-40)
    describe the log, not the plan's column. planner.md says nothing about it.
- **No unchanged text contradicts H19, H20 or H21.** For H18, see F2 and O1. On how H19 reads SKILL.md:33,
  see O5.

### 3. Mutation proofs: every Observed cell checked against its log

H21 lists what a cell must give. Each cell checked below gives the count, the red tests, the failure kind of
every red that is not a Shouldly assertion, the as-applied difference and the log name. In every log, both
clean checks exit 0.

- **M1 (M1.txt) - correct.**
  - The count is :72: Failed 2, Passed 24, Total 26.
  - Both named tests fail Shouldly on `check.Verdict`: role added at :31-38, role removed at :51-58.
  - As applied (:14-15), the role comparison is replaced by `return SessionVerdict.Valid;`. That is the row's
    wording.
- **M2 (M2.txt) - correct.**
  - The count is :83: 5 of 26.
  - The named test, clock-in-call, fails with a `TimeoutException` (:57-63).
  - Anchored (:39-44) and spans (:65-71) also fail with `TimeoutException`.
  - Logs (:47-55) and store-throws (:73-80) fail with `ObjectDisposedException`, thrown from `CancelAfter`
    at SessionVerdictService.cs:152 under the mutation.
  - As applied (:14-15, :23): `Timeout.InfiniteTimeSpan` at creation, then
    `deadlineSource.CancelAfter(_options.ValidationDeadline)` after the reader is invoked. That is the noted
    difference.
  - The named test's :432 is acead7b's line. At f20b8c1 it is SessionVerdictServiceTests.cs:435-436,
    `.WaitAsync(RealTimeBound)`, with `RealTimeBound` = 10 s (:37). So this is the failure kind H19 names.
- **M3 (M3.txt) - correct.**
  - The count is :65: 2 of 26.
  - The cooperative case fails with a `TimeoutException` at :408 after 10 s (:31-37).
  - The token case fails Shouldly on `read.Token.CanBeCanceled` (:39-49).
  - As applied (:14-15), the reader gets `cancellationToken`. That is the row's wording.
  - The abandoned-read case is not in the failures, so it passed.
- **M4 (M4.txt) - correct.**
  - The count is :217: 8 of 26.
  - Excluding the named test, the eight `[FAIL]` lines (:40-41, :84-87, :172-173) come in the cell's order.
  - Every one is a Shouldly failure with "but was StoreFailed". The spans case expected `LifetimeExceeded`
    (:176-180); the rest expected `DeadlineExceeded`.
  - As applied (:14-23), clause 2 is removed rather than swapped. That is the noted difference.
- **M5 (M5.txt) - correct.**
  - The count is :53: 1 of 26.
  - The one failure is Shouldly on `check.ValidatedAt` (:30-37).
  - As applied (:14), the clock is read after the wait. That is the row's wording.
- **M6 (M6.txt) - correct.**
  - The count is :60: 2 of 26.
  - The named test fails with a `TimeoutException` (:31-36). Its :500 is acead7b's line; at f20b8c1 it is
    :503, `WaitAsync(RealTimeBound)`.
  - The already-passed case fails Shouldly, with Valid where `DeadlineExceeded` was expected (:39-46).
  - As applied (:14-15), `latestVerdictAt` is dropped. That is the row's wording.
- **M3-rerun (M3-rerun.txt) - correct.**
  - The count is :87: Failed 3, Passed 23, Total 26.
  - The failures are :656 (Shouldly, `outcome` null, :31-40), :408 (`TimeoutException` after 10 s, :53-58) and
    :461 (Shouldly, :61-73).
  - As applied, the mutation is the hunk at :151 (:10-15).
  - The Mutation and Expected red cells match F7 (code review r2:253-266), including "not :645, :647, :654 or
    :658" (r2:263).
- **S1-fix-A (S1-fix-A.txt) - correct.**
  - The filter covers both classes (:20).
  - The count is :73: Failed 2, Passed 29, Total 31.
  - The failures are :92 (:31-37) and :656 (:50-59), both Shouldly.
  - As applied, `FirstOrDefaultAsync(CancellationToken.None)` lands at :40 (hunk at :10-15).
  - The cells match F7 (r2:267-275): 4 + 25 tests green.
  - The Expected red cell names the abandoned-read case informally (O7).
- **S1-fix-B (S1-fix-B.txt) - correct.**
  - The count is :57: Failed 1, Passed 25, Total 26.
  - The one failure is :595, Shouldly (:37-43).
  - As applied (:10-21), old :165-174 become `if (...) { return new SessionCheck(SessionVerdict.StoreFailed,
    validatedAt, applyBefore); }`. That is F7's text (r2:276-279), and it neither throws nor logs. The current
    file's :165-174 are the replaced block (SessionVerdictService.cs:165-174).
- **IDs and step.**
  - The IDs are the logs' names, so the `<ID>.txt` rule holds (plan:2519; SKILL.md:12).
  - Step S1 fits: these proofs are for Phase 1's code.
- **"Run on 27c0088" and "their line numbers are f20b8c1's".**
  - The logs record no HEAD.
  - The `SessionVerdictService.cs` blob in M3-rerun and S1-fix-B (08d6e4d, :7) is acead7b's (M1.txt:7).
  - The test lines :595 and :656 exist only from f20b8c1 on (code review r2 F1).
  - By the caller's numstat, f20b8c1..27c0088 changes only a review file, so the code is f20b8c1's either way.
  - Glob's modification order puts the three logs after the 27c0088 tester verdict, which is consistent with
    "run on 27c0088".

### 4. The DB review block, checked against its records

Every statement holds:

- **plan:510-513.**
  - DBR-1 is db-review:286-301, items 1 and 2, before Phase 2's db-review.
  - setup.txt:1 shows head 27c0088.
  - There was one call (process-1/facts.txt:64-72), captured with Extended Events (:91-108).
- **plan:515-518, process-1.**
  - process-1 is INVALID, and its only unmet condition is the command-plan match (process-1/facts.txt:158-164).
  - The plan file has "1 StmtSimple element(s), 0 with a StatementText attribute" (:136-142).
  - The original match needs a plan StatementText (Dbr1Measurement.cs.txt:1473, :1530-1533).
  - plan-1.sqlplan's `StmtSimple` carries none.
- **plan:519-522, process-2.**
  - Section D writes the criterion out (process-2/facts.txt:195-205).
  - Section D's result is VALID with one counted command (:275, :278).
  - Section C recomputes the original evaluation and quotes process-1's result as equal (:145-193).
  - Section F records both results (:290-291).
- **plan:523-529, the command and the plan.**
  - One `sp_executesql` command declares `@userId uniqueidentifier` (process-2/facts.txt:118, :121-125, :241).
  - In plan-1.sqlplan:
    - NodeId 2, 6 and 7 are Clustered Index Seeks on `PK_AspNetUsers`, `PK_AspNetUserRoles` and
      `PK_AspNetRoles`;
    - NodeId 0 and 4 are Nested Loops;
    - there is no Key Lookup and no Warnings element;
    - `ParameterDataType` is uniqueidentifier.
  - process-2's own observations agree (:246-254).
- **plan:530-534, the measurement's scope.**
  - The reader's blob 1c35124 matches the caller's `rev-parse` of HEAD. HEAD changes only the plan since
    27c0088, and S1-fix-A.txt:7 shows `index 1c35124` at 27c0088.
  - The measurement used the production class with the production options (Dbr1Measurement.cs.txt:341-348,
    :494).
  - The SQL Server version and compatibility level are setup.txt:3-4. plan-1.sqlplan agrees: Build
    16.0.4265.3, CardinalityEstimationModelVersion 160.
  - EF Core 10.0.11: see O4.
- **H20's counts and statistics (plan:390-392).**
  - The counts are setup.txt:5-13.
  - FULLSCAN is shown by Dbr1Measurement.cs.txt:114-120 and by plan-1.sqlplan's `SamplingPercent="100"`.
  - setup.txt lists the statistics but not their sampling. The block's "the statistics recorded in that
    attempt's `setup.txt`" is still accurate.
- **plan:535-536** cite db-review:218-219 and :353-354 correctly. One command triggers no `-r1`.
- **plan:537-538** take the three files at their hashes, as H20 (plan:394-395) requires.
- **plan:539-540** cite DBR-2 at db-review:303-314. setup.txt records no `is_read_committed_snapshot_on`.
- **plan:541-542** cite route (a) at db-review:299-300 correctly.
- **The hashes.**
  - plan:517, :521 and :526 equal the caller's `sha256sum -c` lines.
  - process-2/facts.txt:16, :20 and :23 record the same values for plan-1.sqlplan and process-1.
  - process-2/facts.txt:8 records setup.txt's hash, which also equals the caller's.

### 5. H20's scope within this plan

- **No later phase changes the reader or the EF Core version.**
  - Only Phase 1 creates SessionStateReader.cs (plan:747-750).
  - The Files lists of Phases 2 to 4 (plan:1276-1300, :1489-1518, :2086-2114) touch neither it, the
    context's options nor Directory.Packages.props.
  - plan:472 adds no package.
  - So H20's version rule never applies inside this plan.
- **No later db-review relies on DBR-1 beyond the block.**
  - Phase 2's db-review takes the files as H20 says (plan:491, :537-538).
  - Phase 3's row (plan:492) and Phase 4's row (plan:493) do not cite DBR-1.
  - See O3 for Phase 3.

### 6. The revision's own claim (plan:369-370)

- **It holds.**
  - The diff changes no phase's Files, Signatures, Tests to add or Validation.
  - It touches the preamble sections, the ADR coverage list, Session bound, Session policy, DB review,
    Mutation proofs and OQ-5.
  - The three new rows record proofs already run, inside step S1. No step and no test is added.
- **The added work is disclosed.**
  - Phase 2's db-reviewer reads three more files (plan:537-538). That is disclosed at plan:416-417 and
    decided by H20.
  - Under H21, the planner, and no one else, fills Observed after S2 to S4. That is disclosed at plan:415.
  - Neither is a phase file, signature, test, validation or mutation step.
- If required change 2 edits Phase 5's text, plan:369-370 must say so.

### Observations (no change required)

- **O1 - plan:277-279, H17's consequence sentence.**
  - It is unconditional ("a circuit is signed out by 15 min 15 s after a revocation ..."). H18, the later
    decision, makes the bound conditional.
  - The planner may not reword H17.
  - ADR 0009 takes H17 "in full as recorded" (plan:553-554) beside "as H18 states it" (plan:556).
  - Optional: the "What changes" bullet (plan:407-409) could say that this sentence is a statement of the
    bound, which Session bound now gives under H18's condition. That sentence would be Session bound's
    reading, not H17's. Otherwise the human reconciles the two in ADR 0009.
- **O2 - plan:589 extends H18's undo exception to every kind of revocation.**
  - H18 speaks of role changes and says a stamp rotation is seen "whatever follows" (plan:376-377).
  - The extension is true of the check.
  - Undoing a stamp change means writing the old stamp back, and undoing a deletion means re-creating the
    same Id with the same stamp and roles. No code path does either.
- **O3 - Phase 3's db-review.**
  - DBR-1 says Phase 3's db-review "will hit the same gap" (db-review:295-296). H20 and plan:537-538 name
    Phase 2's only.
  - Phase 3 runs the same unchanged reader, so H20's closure covers its query.
  - Whether Phase 3's db-review also takes the three files is the human's call.
- **O4 - plan:532, "EF Core 10.0.11, as `Directory.Packages.props` pins it".**
  - The file pins `Microsoft.EntityFrameworkCore.SqlServer` and `.Design` at 10.0.11
    (Directory.Packages.props:17-18). `Microsoft.EntityFrameworkCore` itself resolves transitively.
  - UNVERIFIED: `dotnet list tests/Envanex.IntegrationTests package --include-transitive` shows the resolved
    version.
- **O5 - H19 covers M2 and M6 only.**
  - SKILL.md:33 counts a red "only when the test's own assertion fails".
  - S2 to S4 also wait under real-time bounds (`WaitForCallAsync`, plan:1136; Phase 3's `TestThread`
    bounds), so a `TimeoutException` red there needs the same reading.
  - The plan does not say whether H19 extends to them. That is a later human decision.
- **O6 - pre-existing since r12, outside this revision: one refusal label is untested.**
  - H18 restates the rule for both paths: a Valid whose clock read is at or after `ApplyBefore`, before the
    cap, becomes `DeadlineExceeded` (plan:380-385; behaviour 4, plan:1343-1345; B4, plan:1622-1623).
  - Only the cap variants are tested (plan:1448, :1885; M10, plan:2537; M17, plan:2544).
  - A mutation that always labels the refusal `LifetimeExceeded` would survive. The refusal itself is tested;
    the label is not.
- **O7 - plan:2532 names one test informally.** S1-fix-A's Expected red calls one test "the abandoned-read
  case" where the other rows give full names. The file and line make it unambiguous.
- **O8 - H21's precondition is not dated.**
  - H21 lets the planner write Observed after the human has accepted a step's logs.
  - The plan records no date on which the human accepted S1's logs or the logs of the f20b8c1 proofs.
  - H19 (2026-11-18) shows the human read M2's and M6's.

### UNVERIFIED claims and what settles each

- **That a locking read observes an undo committed after it starts (F1):** the two-session run under F1.
- **The resolved EF Core version:** `dotnet list tests/Envanex.IntegrationTests package --include-transitive`.
- **That a re-enabled demo account gets a new Id (row :174):** a test that re-enables after a disable and sends
  the old cookie.
- **That the three new rows ran on 27c0088:** the coder turn's record. The code is the same at f20b8c1 and
  27c0088, per the caller's numstat.
- **The hashes, blobs and numstats:** the caller's command output, taken as given.

## Required changes

1. **plan:588-598, the Lemma, Cookie and Circuit bullets, and plan:407-409, the "What changes" bullet.** State
   H18's exception at the moment the read observes the rows that the revocation changed, not at the start of
   the read.
   - One wording that works:
     - Lemma: "unless that revocation was undone before the read observed the rows it changed (H18) ... and a
       read that observes those rows at or after R's commit, while R is still in the store, sees R and cannot
       be Valid".
     - Cookie: "while R is still in the store when the due request's read observes it".
     - Circuit: "Unless R is undone before that read observes it".
   - Add one sentence of reason. Under locking READ COMMITTED (plan:641-642), one statement reads its rows at
     different moments, and it waits for an uncommitted write before reading it (db-review:308-309; Learn, SET
     TRANSACTION ISOLATION LEVEL). So an undo that commits after the read starts can be what the read
     observes.
   - Leave H18's text as recorded.
   - If the planner reads the new wording as going beyond H18, route the wording to the human instead.
2. **plan:2460, Phase 5's text for roadmap row :175.** The row says "A deletion, stamp change, role change or
   demo disable reaches every cookie request within ..." and "within the same bound". Do one of these:
   - qualify both for a role change undone before the check's read, for example "... still in the store when
     the check reads it ...", with a pointer to ADR 0009;
   - or record beside plan:407-409 why the roadmap row may stay unconditional.

   If Phase 5's text changes, update plan:369-370. Leave row :174 (plan:2454) as it is.
