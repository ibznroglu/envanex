Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..81241a188a28334863735ee1a7ee58dc2713bac4
Head: 81241a188a28334863735ee1a7ee58dc2713bac4

## Findings

### How this re-review was done

- **Citations.**
  - `plan:N` is line N of the plan at HEAD (blob 3c58f2ae, per the caller).
  - Every other file:line is that file at HEAD as I read it.
  - Nothing under src, tests, db or docs changed since 87cad93 (the caller's output), so code and test lines at HEAD
    are the lines at d2da0fb.
- **The plan.**
  - The caller's diff HEAD~1..HEAD, `.git/r16-records-81241a1/plan.diff`, read in full (295 lines).
  - The plan at :1-140, :364-603, :643-762, :800-815, :917-951, :975-1010, :1044-1052, :1395-1424, :1483-1800 and
    :2842-2887.
  - Grep for H28 to H34; for "inherit", "median", ":207" and "limiter"; for every citation into
    JwtAuthenticationExtensions.cs and EnvanexAuthenticationEvents.cs; and for `EnvanexSessionOptionsGuard`.
- **Reviews.**
  - Read in full: r15, code re-review r1, code re-review r2 and the phase 2 db-review.
  - The first Phase 2 code review's O4, by Grep.
- **Records.**
  - tester-verdict.md :1-30 and :200-329; gates.txt :360-417; the filter record in full.
  - M8.txt, M9.txt, M10.txt, M11.txt and S2-abort.txt, all in full.
  - `.git/planner-input-d2da0fb/M7-masked.txt` in full, 128 lines.
  - process-2/facts.txt :238-257; plan-1.sqlplan by Grep (`NodeId`, `PhysicalOp`, `ActualRows`, `ActualExecutions`,
    `Index`).
  - tester.md step 7 (Grep), docs/roadmap.md :198-211 and .gitignore (Grep).
- **M7.txt was not opened.** M7's cell was checked against the masked copy only.
- **Code at HEAD.**
  - CookieSessionRevalidationTests.cs :50-293, :362-546, :598-702, :745-924 and :1095-1143.
  - SessionVerdictServiceTests.cs :795-819.
  - SessionSettingPins.cs, EnvanexAuthenticationEvents.cs and JwtAuthenticationExtensions.cs, in full.
  - SessionCookieValidator.cs :45-124, and SessionReaderControl.cs by Grep.
- **No shell.**
  - I built, ran, mutated, diffed and hashed nothing.
  - The commits, blobs, SHA-256s, diff and file lists are the caller's, taken as given.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.
- **Decisions and scope.**
  - H28 to H34 bind as recorded, and nothing here re-decides them.
  - Nothing here approves a deploy or loosens #16 or any other deploy gate.
  - No cookie value, connection string, password, password hash or security stamp is quoted here.

### Summary

- **Two citation defects (F1, F2; R1, R2).**
  - Both are in the section Revision after Phase 2, and both are text-only.
  - They are the two the human named in item 4.
- **Everything else holds.** Every other statement the revision makes matches the records and the code at the lines
  it cites.
- **H28 to H34.**
  - Each is recorded once and applied where "What changes" says.
  - Applying them breaks no rule the plan states.
- **The six S2 cells** give what H21 lists, and only what their logs show.
- **:797 and :856** are each the closing brace of a `finally`, so the plan's description holds.
- **The phase 2 db-review's effects.**
  - The DB review block, the Read guarantee, the limiter row and the Slicing rationale paragraph match the db-review
    and the plan's rules.
  - R2's three inputs and H14's sentence are kept word for word.
- **The H24 entry.** Its H34 text, its condition I < L and its re-pointed citations hold at HEAD.
- **Phase 5** is unchanged.

### 1. H28 to H34: recorded once, applied where stated

**Recorded once.**
- They are defined at plan:514 (H28), :518 (H29), :522 (H30), :525 (H31), :527 (H32), :531 (H33) and :536 (H34).
- Grep finds no second definition.

**Applied where "What changes" (plan:541-586) says.**
- **H28:** the Validation record (plan:1780, :1785) and the Read guarantee (:1573).
- **H29:** step 8 (:930), the paragraph after it (:944-946), and the Validation record (:1780, :1795-1796).
- **H30:** the DB review block (:729, :737, :738) and the Read guarantee (:1578).
- **H31:** the six cells, through "What changes" (:570).
- **H32:** M7's cell (:2861) and "What changes" (:574).
- **H33:** the Slicing rationale (:47), the limiter row (:62) and the DB review block (:741).
- **H34:** the H24 entry (:1682).

**The citations inside the decisions hold.**
- **H28.**
  - tester-verdict.md:224 records the grep narrowing.
  - tester.md:58-59, step 7, reads "each exactly as the plan writes it", so the narrowing deviates from that step.
- **H29.**
  - gates.txt:415 shows `Duration: 1 m 11 s`.
  - roadmap :207's follow-up reads "when a `/gate` record shows the integration suite at `1 m` or more, repeat the
    three-run median". Its further steps are "approved separately".
- **H32.**
  - CookieSessionRevalidationTests.cs:117 is `GetAuthCookieHeaders(response).ShouldBeEmpty(...)`.
  - When it fails, Shouldly prints the header (M7-masked.txt:79-83).
- **H33.** The db-review's :437-468 is DBR-4.
- **H34.** The code matches it:
  - :484 keeps `context.Principal` right after the constructor at :479-483;
  - :505 checks for null;
  - :506 is `ShouldBeSameAs(builtWith)`;
  - :507 checks that `ShouldRenew` is false.

**No rule the plan states is broken.**
- H29 adds a step between the tester and `/gate`, and the plan states no rule against that.
- O3 notes where the median's record would go.

### 2. Phase 2, Validation, and Pipeline and order (H28, H29)

**The record at plan:1780-1796 states what the records show.**
- **The tester's verdict.**
  - tester-verdict.md:1-2 read `Verdict: READY_TO_PUSH` and `Head: d2da0fb…`.
  - :224 holds the grep narrowing.
  - The SHA-256 equals the caller's.
- **gates.txt (417 lines).**
  - :388-389 hold `0 Warning(s)` and `0 Error(s)`.
  - :392 is `exit=0 step=build`, and :373 is `exit=0 step=format`.
  - :407, :410 and :415 hold 155, 169 and 517, each with Failed 0 and Skipped 0.
  - :417 is the last line. See O5.
- **The filter record.**
  - :1 records `head=d2da0fb…`.
  - :14-15, :28-29, :42-43 and :56-57 hold 80, 19, 14 and 7, each followed by `exit=0`.
  - The output is in full, not narrowed with grep, as H28 says.

**Step 8 and the paragraph after it change only as H29 says.**
- **Step 8 (plan:928-932).** The diff inserts only "the three-run median of roadmap :207 (H29);" between "tester;"
  and "`/gate`;", and rewraps the lines.
- **The paragraph (plan:941-946).** Only "That step is not part of this plan." is replaced. The new sentence states
  three things:
  - H29's placement;
  - that the median is not measured before then. This follows from H29's "at the end of PR 7a … right before /gate"
    and "not … now";
  - that further work needs its own approval.
- **Nothing else in the section changes.** The diff's only hunks there are @@ -805 and @@ -818.

### 3. Mutation proofs, the six S2 rows (H21, H31, H32)

**The filter.** Each log's `dotnet test` line has the filter
`FullyQualifiedName~Envanex.IntegrationTests.Sessions.CookieSessionRevalidationTests`. That is M7-masked :19, M8
:20, M9 :24, M10 :20, M11 :19 and S2-abort :28. Each summary gives a total of 27.

| Row | Log summary | Reds as the log gives them | Kind | As applied (the log's diff) | Cell |
|---|---|---|---|---|---|
| M7 | masked :123, 4 failed, 23 passed, 27 total | Named test :117 (masked :88); in log order :244 (:43), :541 (:65), :685 (:111) | All `ShouldAssertException` | :14 removes `return;` only. The empty block and its comment stay, which matches the row's wording | Holds. Line 83 of the log holds the auth cookie's `Set-Cookie` header, value included; the copy masks it at its :83 |
| M8 | :244, 10 failed, 17 passed, 27 total | Theory's four cases :169 (:91, :110, :129, :148); in log order, the hub's two cases :878 (:44, :66), :379 (:167), :896 (:189), :913 (:210), :695 (:232) | All Shouldly | :14-15 drop only `check.Verdict == SessionVerdict.Valid &&`. At HEAD :85 is the renewal branch and :94-101 the rejection, so any verdict applied before `ApplyBefore` renews, and the clock comparison stays | Holds, including the as-applied note |
| M9 | :59, 1 failed, 26 passed, 27 total | Named test :251 (:47) | Shouldly | :14-18 remove the reject block (:65-69 at HEAD). See O7 | Holds |
| M10 | :76, 2 failed, 25 passed, 27 total | Named test :780 (:62), second frame :797 (:64); the deadline case :838 (:40), second frame :856 (:42) | Shouldly | :14-15 drop only `&& appliedAt < check.ApplyBefore`. See O7 | Holds. Section 5 covers the frames |
| M11 | :87, 3 failed, 24 passed, 27 total | Named test :97 (:62); in log order :287 (:39), :148 (:75) | Shouldly | :14 adds the line in the `AddCookie` callback, which matches the wording | Holds |
| S2-abort | :62, 1 failed, 26 passed, 0 skipped, 27 total | Named test only, null check :499 (:42-43, :48); second frame :512 (:50) | Shouldly | :14-23 wrap `CheckAsync` in `catch (OperationCanceledException) when (…RequestAborted.IsCancellationRequested) { return; }`, the request's OCE, which matches the wording | Holds |

**What each cell gives, against H21's list.**
- Each cell gives the red count over 27, the red tests with their lines, and the log's file name.
- No red is other than a Shouldly assertion, so no H19 question arises.
- Each cell names the one material as-applied difference, M8's.
- **The cells' additions are shown by the log, and by the test file at the cited lines:**
  - M8's as-applied note;
  - the frame notes in M10 and S2-abort;
  - M7's line 83 (H32).
- **S2-abort's cell says that the HTTP case's green rests on the summary.** That holds:
  - the log names failing tests only;
  - its summary is Failed 1, Passed 26, Skipped 0, Total 27.
  - That the 27 include the HTTP case is listed under UNVERIFIED.

### 4. Which file each citation names

**F1. plan:585-586: "(:499)" names no file and, by the plan's own convention, reads as gates.txt:499.**
- **The text:** "it is green on Phase 2's code (gates.txt:415) and red at its null check under S2-abort (:499)".
- **The convention.** In the same revision, a bare `:N` continues the file last named. At plan:1789-1790, "(:373)",
  "(:407, :410, :415)" and "(:417)" are all gates.txt's lines, after "(gates.txt:388-389, :392)".
- **Read that way, the line does not exist.**
  - "(:499)" is then gates.txt:499, but gates.txt has 417 lines.
  - Read as S2-abort.txt's, it fails too: that file has 67.
- **The line meant** is CookieSessionRevalidationTests.cs:499, the null check, which S2-abort.txt:48 shows.
- **Why it matters.** It is the one place where the revision records that r15's UNVERIFIED item is settled. That
  record points at a line that does not exist. See R1.

**F2. plan:572-573 is false for one number, M7's "line 83".**
- **The sentence:** "The line numbers in the six cells are CookieSessionRevalidationTests.cs's at `d2da0fb`."
- **It holds for every `:N` in the six cells:**
  - :117, :244, :541, :685;
  - :169, :878, :379, :896, :913, :695;
  - :251;
  - :780, :838, :797, :856;
  - :97, :287, :148;
  - :499, :512.
- **The exception.** M7's cell (plan:2861) also gives "its line 83". That is a line of M7.txt, the log, as the masked
  copy's :83 shows.
  - The test file's :83 is `public Task DisposeAsync() => Task.CompletedTask;`.
  - Inside the cell, "its" follows "`M7.txt`;", so the cell alone names the log.
  - The sentence at :572-573 contradicts the cell, and is false for that number.
- **Why it matters.** The human asked that a test-file line and a log line be told apart. As written, the plan states
  the opposite for the one log line it cites. See R2.

**Every other new citation names its file unambiguously.**
- tester-verdict.md:224, :263 and :305-313.
- gates.txt:415 (H29 and the Validation record). The Validation record's bare `:N` are gates.txt's, and "its
  :14-15 …" are the filter record's.
- CookieSessionRevalidationTests.cs:117 (H32), :491, :1127, :616 and :633.
- SessionVerdictServiceTests.cs:806, and SessionSettingPins.cs:17 and :23.
- EnvanexAuthenticationEvents.cs:56-60 and :59, then "(:83-84)", and EnvanexAuthenticationEvents.cs:84.
- **The DB review block.** Its header says the line numbers are the db-review's (plan:721-723). Its two other files
  are named outright: process-2/facts.txt:249-251 and tester-verdict.md:305-313.
- **The limiter row:** "phase 2 db-review :88-103, :346-357 and DBR-4 :437-468".
- **The Read guarantee:** "its :348-349 and :498", where "its" is the db-review's.
- **M10 and S2-abort:** each says "in the test file".
- **One attribution question, not an ambiguity,** is at plan:739-740. See O1.

### 5. The second stack frames in M10's cell

**What :797 and :856 hold.**
- **:797.** :793-797 is
  `finally { _host.TimeProvider.Disarm(); await reads.ReleaseAsync(); }`, and :797 is its closing brace.
- **:856.** :852-856 is the same block in the deadline case, and :856 is its closing brace.

**The plan's description holds.**
- "the closing brace of each case's `finally`" is exact.
- The coder's "that case's finally, with await reads.ReleaseAsync()" names the block and one of its two statements.
  The line is the brace, and each `finally` calls `Disarm()` first.

**"Is the same failure" holds on the log.**
- Each red has one error message, raised at its first frame (:780; :838).
- The brace frame lies in the same stack trace (M10.txt:62-64 and :40-42).
- That the brace is where the compiler rethrows after an awaited `finally` is a reading, UNVERIFIED. Nothing depends
  on it.

### 6. The phase 2 db-review's effects (H30, H33)

**The DB review block (plan:721-742).**
- **The header.** It matches the db-review's own: `DB_APPROVED`, Head `8f79e2a` (db-review :1-5).
- **The seeks.** plan-1.sqlplan records three Clustered Index Seeks:
  - NodeId 2: `[PK_AspNetUsers]`, ActualRows 1, ActualExecutions 1;
  - NodeId 6: `[PK_AspNetUserRoles]`, 2 rows, 1 execution;
  - NodeId 7: `[PK_AspNetRoles]`, 2 rows, 2 executions.
  - process-2/facts.txt:249-251 gives ActualRows 1, 2 and 2 "over 1 thread(s)", and no executions.
  - So :328's "three single-row seeks" does not hold for the user-roles seek.
  - The verdict rests on the counts (:565), so it does not depend on :328.
- **The overlap.**
  - The db-review's sequential reading is at :358-359 and :388.
  - :300-303 has abandoned reads running past their deadline (C6).
  - :352-357 has an anonymous-open path re-executed after a rejection.
  - So the plan's condition follows: the first read must have returned before the re-execution starts. So does its
    UNVERIFIED: how many connections are held, and for how long.
  - :511-515 is where the review says when an abandoned read ends.
- **What the re-execution cases show.** The block points to the Read guarantee.
- **The re-run rule.** :565-566 is not triggered. See O1 on the attribution.
- **DBR-4.** :437-468 is routed to the limiter row.

**The Read guarantee (plan:1565-1578).**
- **"settle the two-read counts."** This is the db-review's own correction (:375-377).
- **"green."** gates.txt:415 shows 517 of 517, with Failed 0 and Skipped 0, and tester-verdict.md:312 reads "Both
  green".
- **"read counts only (:616, :633)."** Those are the cases' only count assertions. :614-615 and :631-632 assert the
  status and the body.
- **The mechanism.**
  - It stays UNVERIFIED, and the framework source settles it (:498).
  - tester-verdict.md:318 lists it as UNVERIFIED too.
- **Three reads.** They stay UNVERIFIED (:374-377, :499-503).
- **The db-review's wider reading.** :348-349 and :498 read the green cases as settling the mechanism, as the plan
  says.
- **No rule broken.** Nothing in the new text records an outcome before it exists.

**The limiter row (plan:62).**
- **R2's three inputs.** They are word for word as before, closed by a period, and the row is still one line.
- **Each added sentence matches the db-review:**
  - "one session read per authentication pass": :88-92, and DBR-4 :443;
  - "Re-execution can add another pass": :346-357;
  - the window's end: DBR-4 :446-449, and H33;
  - "makes none" when the deadline or the cap comes first: :91-92;
  - the limiter at HEAD: :188-193, and DBR-4 :455-458;
  - the rate bound: DBR-4 :459-461 says "nothing else caps this rate". The row's "the session check itself supplies
    no rate bound" claims less;
  - "7c's to decide": H33.

**The Slicing rationale (plan:45-49).**
- H14's sentence is kept word for word, from "its verification" to "the seeding-boot row)".
- H33's input agrees with the limiter row.

### 7. The H24 entry (plan:1648-1693)

**H34.**
- The entry's text (plan:1679-1682) states H34 (plan:536-539).
- The code is :484 and :505-507.

**The condition I < L.**
- **Why the case needs it.**
  - The case sets `StartedAt = ValidatedAt = Floor(now - I)` (:455-457).
  - The local check passes only before the cap, `now - I + L`.
- **The guard allows I = T = L.** It forbids only I > T and T > L (plan:1048-1050).
- **The pins meet it.** They give I = `00:15:00` (SessionSettingPins.cs:17) and L = `12:00:00` (:23), so the cap
  falls at now + 11 h 45 min.
- **A violation fails the case and cannot pass it.**
  - It rejects locally with no read (SessionCookieValidator.cs:63-69).
  - :491's `WaitForCallAsync(1)` then fails after its 10 s bound (SessionReaderControl.cs:71, :174-179).
- **"neither r15 nor the first code review (its O4) asks one."** That matches r15 O5 (r15:373-376) and the first
  Phase 2 code review's O4 (its :289-294).

**The citations.**
- **The scope.** CookieSessionRevalidationTests.cs:1127 and SessionVerdictServiceTests.cs:806 are both
  `using var scope = _host.Factory.Services.CreateScope();`.
- **:491** is `var read = await reads.WaitForCallAsync(1);`. That matches r1's :490 and r2's note on the shift
  (r2:19).
- **EnvanexAuthenticationEvents.cs.**
  - :56-60 is `Cookie`.
  - :59 is `OnValidatePrincipal = ValidateCookiePrincipalAsync`.
  - :83-84 is the method that resolves `SessionCookieValidator` from `RequestServices`.
  - :84 holds `context.HttpContext.RequestServices`.
- **The entry's other citations hold at HEAD.**
  - They are SessionCookieValidator.cs:53, :79, :83-101 and :107-116, and JwtAuthenticationExtensions.cs:49, :76,
    :101 and :76-102.
  - Between 9537076 and HEAD, the caller's name-status lists no change to those files.

### 8. The planner's additions, and its three questions

**The additions it listed.** Each holds, and none changes a meaning.
1. **A period closing R2's text.**
   - It separates the added sentences from the row's last cell.
   - R2's three inputs are unchanged.
2. **Parentheses around the O5 text.**
   - They are balanced: one pair wraps the aside, and five nested pairs are citations.
   - They mark the condition as an aside on the principal's construction, and leave the entry's semicolon list intact.
3. **"(r15, O6)".** This is an attribution only (r15:378-380).
4. **"at `exit=0`" on the format step.** gates.txt:373 shows it.
5. **The filter record's own line numbers.** They are exact, as section 2 shows.
6. **The preamble's no-deploy sentence.**
   - It restates the plan's standing position, H14's "No deploy gate is loosened".
   - It changes no plan text.

**The additions it did not list.**
- **The sentence on the cells' line numbers (plan:572-573).**
  - It holds for every `:N`.
  - It is false for M7's "line 83", so it changes that number's meaning (F2).
- **The frame descriptions (plan:2864, :2866).**
  - They hold (section 5; S2-abort's :512 was confirmed before).
  - They add only what the log and the test file show.
  - They keep a reader from counting the second frame as a second red.

**My reading of its three questions.** The decisions are the human's.
- **Q1 (the period and the parentheses).** Accept both, for the reasons in items 1 and 2.
- **Q2 ("(:499)").** Yes, it should name the test file (F1, R1).
- **Q3 (re-pointing citations that do not hold at HEAD).**
  - **Where they stand at HEAD.**
    - EnvanexAuthenticationEvents.cs:49-52: `Cookie` is now :56-60.
    - :10-17 does hold at HEAD in substance. :10-13 is the summary, which names "the cookie's per-request session
      check" (:11), and :14-17 is the remark that also names it. tester-verdict.md:263 reads it the same way.
    - JwtAuthenticationExtensions.cs:66-81: the callback is now :76-102.
    - :70: `SlidingExpiration` is now :91.
    - :38-39: the `Resolve` call is now :39-40.
    - :61-64: the selector is now :71-74.
    - Not in the planner's list: plan:812 cites JwtAuthenticationExtensions.cs:100 for `ClockSkew`, which is now
      :121 (O8).
  - **Why they differ.** plan:600 reads every code fact at `ece0277`, and these citations describe the code before
    Phases 1 and 2 changed it. The H24 entry's citations are re-pointed because that entry says "read at HEAD".
  - **The Files-list citations (plan:980, :1488-1493).** Both phases are done and approved, so these are history.
    Re-pointing would make them describe the result rather than what was changed. Tagging them "at `ece0277`
    (plan:600)" is cheaper, and it is true.
  - **The standing premises.** The session-host request rule (plan:1404) still binds Phases 3 and 4, and Session
    bound (plan:812) is read by later reviews. For these two, re-pointing or tagging would prevent a misreading at
    HEAD.
  - **If the human re-points,** the scope should be every such citation, not five.
  - **Not checked.** Whether they hold at `ece0277` is UNVERIFIED (see the list below).

### 9. The rest

**The preamble's claims hold (plan:493-504).**
- No Files list, signature or Validation command changes.
- No test, phase, file or mutation row is added.
- The one step added is the median.

**Phase 5 is unchanged.**
- The diff has no hunk in the old file's :2589-2685.
- Its last hunk starts at old :2702, inside Mutation proofs.

**Statements that predate the revision stay true.**
- The P1 row (plan:486) and H25 (plan:474-476) say "pending until the human accepts S2's logs". H31 is that
  acceptance, so both stay true.

**r15's UNVERIFIED list.**
- **Settled now, as the revision records:**
  - the new case is green, and red at its null check under S2-abort;
  - the HTTP case stays green under S2-abort.
- **The rest stand.** These are the handler side, LIFO for a linked source, and the assets behind H27's command. The
  revision claims none of them.

**No statement in phases 1 to 5 is made false.** O6 notes one UNVERIFIED that is now evidenced.

### Observations (no change required)

**O1. plan:739-740 credits the counts to "Phase 2's /gate record" but cites tester-verdict.md:305-313.**
- The plan's /gate record is gates.txt (plan:1787). It shows 517 of 517, not per-case counts.
- tester-verdict.md:305-313 maps each pinned count to its green assertion.
- The claim holds by inference.
- One exact wording: "Phase 2's /gate run passed every case (gates.txt:415), and the tester's verdict maps each
  count the review's cases pin to its green assertion (tester-verdict.md:305-313)." The planner could take it
  together with R1 and R2.

**O2. plan:570-572: "27 cases, as each log's `dotnet test` line shows".**
- That line shows the filter.
- The 27 comes from each summary: M7-masked :123, M8 :244, M9 :59, M10 :76, M11 :87 and S2-abort :62.

**O3. Where the median's record goes (plan:930).**
- **CLAUDE.md's PR-end rule:** "Evidence, doc, journal and ADR commits land before (1); a commit after (4) means
  re-running the tester."
- **Step 8 puts the median after the tester.**
- **If the result is kept under `TestResults/`** (gitignored, .gitignore:31) or in the session, no commit is needed.
- **If it is recorded in a tracked file at that point,** the tester must run again. An example is roadmap :207,
  which holds the last median.
- **No rule is broken.** H29 asks for no commit, and the plan states no rule against one.
- The human may want to say where the record goes.

**O4. plan:565-567 cites tester-verdict.md:263 for "one line lower".**
- **What that line gives.**
  - It gives two of the four new numbers.
  - It also lists :49-52 as now :56-60, which the same bullet chooses to keep.
- **Where the full mapping is.** Code re-review r1:16-18 gives the exact four-number mapping.

**O5. plan:1790: "ending in `gate-exit=0` (:417)".**
- The line is `gate-exit=0 failed=`, as tester-verdict.md:218 quotes it whole.
- The empty `failed=` changes no meaning.

**O6. The HTTP case's UNVERIFIED on TestServer is now evidenced (plan:1638).**
- **What the plan still marks UNVERIFIED:** "That TestServer raises `RequestAborted` on a client cancellation".
- **By reading, the green /gate run now evidences it:**
  - the case's read hangs on its token (:409);
  - only the `finally`'s release (:443) or that token can end it;
  - nothing moves the clock after :408, so the deadline cannot fire;
  - so :428-430 pass only if the client's cancellation reached `RequestAborted`.
- A later revision may record this. Nothing depends on it now.

**O7. M9 and M10 as applied keep a clock read and a call that the rest of the method uses.**
- **M9** keeps the `CheckLocally` call (SessionCookieValidator.cs:63), whose `session` feeds :71.
- **M10** keeps the read at :83, which feeds the switch at :96.
- Each row's wording describes the effect that was removed, so no as-applied note is needed.

**O8. Question 3's list omits one citation.** plan:812's JwtAuthenticationExtensions.cs:100 (`ClockSkew`) is at
:121 at HEAD.

### UNVERIFIED claims and what settles each

- **That the stale-at-HEAD citations of section 8 hold at `ece0277`.** These commands settle it:
  - `git show ece0277:src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs`;
  - `git show ece0277:src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs`.
- **That S2-abort's 26 passes include the HTTP case.**
  - It rests on the summary (S2-abort.txt:62).
  - It also rests on the class's 27 cases: 21 facts plus theories of 4 and 2 cases (tester-verdict.md:280-302).
  - `dotnet test tests/Envanex.IntegrationTests --filter "FullyQualifiedName~Envanex.IntegrationTests.Sessions.CookieSessionRevalidationTests" --list-tests`
    lists them.
- **That a frame at a `finally`'s closing brace is the rethrow after the finally's awaits.**
  - This is a reading of the compiler.
  - The PDB's sequence points settle it.
  - No conclusion depends on it.
- **O6's reading of the HTTP case.** TestHost's source at the resolved version settles the mechanism.
- **The commits, blobs, SHA-256s, diff and file lists.** They are the caller's, taken as given. I recomputed no hash.

This verdict is on the plan's text. It approves no deploy, and no finding loosens #16 or any other deploy gate.

## Required changes

Both changes are text-only, in the section Revision after Phase 2. A re-review needs to read only these lines and
the plan's raw diff.

- **R1. plan:586.**
  - Replace "(:499)" with "(CookieSessionRevalidationTests.cs:499)".
  - Leave the rest of the sentence as it is.
- **R2. plan:572-573.**
  - Scope the sentence to the `:N` citations, and name the one log line. One possible wording: "The `:N` citations
    in the six cells are CookieSessionRevalidationTests.cs's at `d2da0fb`; M7's 'line 83' is a line of its log,
    M7.txt."
  - Optionally, at plan:2861, write "M7.txt's line 83" instead of "its line 83".
  - Quote no cookie value.
- **Optional in the same pass: O1's wording at plan:739-740.**
