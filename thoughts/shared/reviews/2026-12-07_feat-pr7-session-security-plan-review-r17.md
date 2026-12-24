Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..f156b3be715f2c38f50d0b9241080d0965ce9fd4
Head: f156b3be715f2c38f50d0b9241080d0965ce9fd4

## Findings

### How this re-review was done

- **Citations.**
  - `plan:N` is line N of the plan at HEAD (blob 086a9b36, per the caller).
  - Every other file:line is that file at HEAD as I read it.
  - Nothing under src, tests, db or docs changed since 87cad93 (the caller's output). So code and test lines at HEAD
    are 87cad93's, and d2da0fb's.
- **The plan.**
  - The caller's diff HEAD~1..HEAD, `.git/r17-records-f156b3b/plan.diff`, read in full (137 lines). Its seven hunks
    are at new :563-578, :583-638, :785-792, :859-866, :1451-1459, :1837-1843 and :2908-2914.
  - The plan at :55-66, :364-650, :700-870, :967-999, :1024-1035, :1435-1474, :1533-1548, :1815-1848 and
    :2890-2937.
  - Grep for:
    - the section headings;
    - every citation into JwtAuthenticationExtensions.cs and EnvanexAuthenticationEvents.cs;
    - the numbers r16 lists as stale (:66-81, :38-39, :49-52, :10-17, :61-64, :70);
    - `ClockSkew` and "scheme selector";
    - H35, H36, H37 and "no other role writes it";
    - "Observed";
    - Files-list entries for Program.cs, appsettings.json, EnvanexWebApplicationFactory.cs and JwtOptionsGuard.cs.
- **Reviews.**
  - r16 in full.
  - Code re-review r1 at :1-30.
  - The phase 2 db-review at :488-499 and :555-568, and by Grep.
- **Records.**
  - gates.txt :400-417, and tester-verdict.md :210-229 and :255-324.
  - The `dotnet test` and summary lines of M8.txt (:17-22, :240-249), M9.txt (:21-26, :55-64), M10.txt (:17-22,
    :72-81), M11.txt (:16-21, :83-92) and S2-abort.txt (:25-30, :40-67).
  - `.git/planner-input-d2da0fb/M7-masked.txt` at :16-21 and :78-128.
- **M7.txt was not opened.** M7's part was checked against the masked copy only.
- **Code at HEAD.**
  - JwtAuthenticationExtensions.cs :60-129, EnvanexAuthenticationEvents.cs :54-85, CookieSessionRevalidationTests.cs
    :495-512 and JwtOptionsGuard.cs :24-35.
  - appsettings.json, EnvanexWebApplicationFactory.cs and Program.cs by Grep.
- **Why I read beyond the caller's list.**
  - The two re-pointed citations now carry "at `87cad93`". The other citations in the same sentences carry no commit,
    and Phase 1 modifies two of their files (plan:1036, :1041). So I checked them at HEAD (section 6).
  - The new O4 citation is r1's, read at r1's HEAD 63c1ac3, while the plan names d2da0fb. So I read the cited file at
    HEAD (section 2).
- **No shell.**
  - I built, ran, diffed and hashed nothing.
  - The commits, blobs, SHA-256s, diff and file lists are the caller's, taken as given.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.
- **Decisions and scope.**
  - H35 to H37 bind as recorded, and nothing here re-decides them.
  - H37 is checked only on the two points the caller names.
  - No cookie value, connection string, password, password hash or security stamp is quoted here.

### Summary

- **One finding (F1, see R1). It is text only, and the answer is the human's.**
  - Writing H35's words into M7's Observed cell in this revision departs from H21's timing clause, on the reading
    H37 itself takes.
  - No decision excepts that clause. H37 excepts only H21's author clause.
- **Everything else the caller asked about holds.**
  - r16's R1 and R2 are met as r16 asks. M7's cell changes only from "its" to "M7.txt's".
  - r16's O1, O2, O4 and O5 say what r16's observations say, and hold at the lines they cite.
  - H36's two citations are the scheme selector and `ClockSkew` at HEAD, and the Files lists keep their old numbers.
  - The section Review response, re-review r16 has the r13 section's form. Its preamble matches r16, H35 and H36.
  - H37 is stated once, and M7's is the only Observed cell the revision changes.
  - No changed line makes another statement false or inconsistent, and Phase 5 is unchanged.

### 1. r16's R1 and R2 (H35)

**R1, plan:586.**
- "(:499)" is now "(CookieSessionRevalidationTests.cs:499)". The rest of the sentence (plan:582-586) appears in the
  diff as unchanged context lines.
- CookieSessionRevalidationTests.cs:499 is `exception.ShouldNotBeNull(...)`, the null check. S2-abort.txt:48 puts the
  red at that line.
- Met.

**R2, plan:572-574.**
- **The new sentence:** "The `:N` citations in the six cells are CookieSessionRevalidationTests.cs's at `d2da0fb`;
  M7's cell also names a line of its log, M7.txt's line 83."
- **It is scoped to `:N`.**
  - It holds for every `:N` in the six Observed cells (plan:2911-2916), the list r16's F2 gives.
  - The other columns of those six rows hold no `:N`.
- **It names the log line.**
  - The masked copy's :83 is the auth cookie's `Set-Cookie` line, with its value masked.
  - Its :79-82 hold the assertion message that printed that line, and its :88 the frame at the test file's :117.
- **It quotes no cookie value.**
- Met.

**M7's Observed cell, plan:2911.**
- By reading, the old row (diff line 133) and the new row (diff line 134) differ only in "its line 83" becoming
  "M7.txt's line 83".
- The rest is as r16 checked it: the red count, the failure kind, the four tests and their order, and :117, :244,
  :541 and :685.
- A byte-level match is UNVERIFIED (see the list below).

### 2. r16's O1, O2, O4 and O5

**O1, the DB review block (plan:788-790).**
- After the colon, the text is r16's O1 wording, word for word.
- gates.txt:415 shows Envanex.IntegrationTests at 517 passed, with Failed 0 and Skipped 0.
- tester-verdict.md:305-313 maps each pinned count to its assertion and marks each green:
  - :121 (0);
  - :541 (1);
  - :570 and :583 (4);
  - :616 and :633 (2 each);
  - :289.
- That covers every count the db-review lists (its :493-494): zero, one, four, and two for each re-execution case.
  Its verdict rests on those counts (its :565).
- The block's header makes a bare `:N` the db-review's line (plan:771-772), and both new citations name their files.
- Holds.

**O2, plan:570-572.**
- **The filter.** Each log's `dotnet test` line carries
  `FullyQualifiedName~Envanex.IntegrationTests.Sessions.CookieSessionRevalidationTests`: M7-masked :19, M8 :20,
  M9 :24, M10 :20, M11 :19 and S2-abort :28.
- **The 27.** Each log's summary shows Total 27, Skipped 0: M7-masked :123, M8 :244, M9 :59, M10 :76, M11 :87 and
  S2-abort :62.
- **The attribution.** "(r15, O3)" still closes the sentence.
- Holds.

**O4, plan:565-568.**
- **The citation.** Code re-review r1:16-18 gives all four mappings, and nothing else: :55-59, :58, :82-83 and :83
  become :56-60, :59, :83-84 and :84.
- **The file at HEAD** has the four lines:
  - :56-60 is `Cookie`;
  - :59 is `OnValidatePrincipal = ValidateCookiePrincipalAsync`;
  - :83-84 is `ValidateCookiePrincipalAsync`;
  - :84 holds `context.HttpContext.RequestServices`.
- Holds. See O1 below on r1's commit.

**O5, plan:1840.**
- The text reads "ending in `gate-exit=0 failed=` (:417)".
- gates.txt:417 is that line, and the file's last. tester-verdict.md:218 quotes it as "exactly `gate-exit=0 failed=`".
- The bare ":417" follows "(gates.txt:388-389, :392)" in the same bullet, so it is a gates.txt line.
- Holds.

### 3. H36: the two re-pointed citations

- **The scheme selector, plan:1454-1455.**
  - At HEAD, JwtAuthenticationExtensions.cs:71-74 is `selector.ForwardDefaultSelector`.
  - A path whose first segment is `/api` goes to `JwtBearerDefaults.AuthenticationScheme`, and any other path goes
    to `EnvanexAuthenticationSchemes.Cookie`.
  - That is the selector the session-host request rule describes. Holds.
- **`ClockSkew`, plan:862.**
  - JwtAuthenticationExtensions.cs:121 is `ClockSkew = TimeSpan.Zero,`, inside the bearer's
    `TokenValidationParameters` (:109).
  - That is Session bound's "`ClockSkew` is zero". Holds.
- **"at `87cad93`".** The caller's `git diff --name-only 87cad93 HEAD -- src tests db docs` prints nothing. So the
  lines at 87cad93 are the lines I read at HEAD.
- **The Files lists are unchanged.** No hunk touches them:
  - Phase 1 Files keeps "(:38-39)" (plan:1030).
  - Phase 2 Files keeps "(:49-52)" and "(:10-17)" (plan:1538-1539), and "(:66-81)" and "(:70)" (plan:1542-1543).
- **No stale number remains outside them.**
  - Grep finds ":61-64" and "JwtAuthenticationExtensions.cs:100" only in H36's own text (plan:621-622).
  - The other citations into the two files are the H24 entry's (plan:1716, :1720, :1736, :1742). They are read at
    HEAD, and r16 confirmed them.
- **H36's account of r16's list holds.** Every stale citation r16 lists, apart from the two re-pointed ones, is in the
  Files lists of Phases 1 and 2.

### 4. The section Review response, re-review r16 (plan:588-635)

**Its form matches the r13 section's (plan:428-455).**
- **The preamble.**
  - It opens "Answers ... (NEEDS_REVISION on `81241a1`), with a row for each of its two required changes". That
    matches r16's header.
  - It says the previous revision's decisions "stay as recorded".
  - It gives each observation's disposition.
- **The decisions.** "The human's decisions of 2026-12-07, recorded here once and cited where they govern:", followed
  by H35 to H37.
- **The table.** It has the same seven columns, and one row each for r16's R1 and R2.
- **r16's optional O1** is not a required change, so it has no row. That is the r13 section's practice.

**The rows.**
- **R1's row** restates r16's R1. Its "Where in the plan" names the last bullet of "What changes" (plan:582-586).
- **R2's row** restates r16's F2 and R2, including the optional cell change. Its Reason cell, the adapted example
  wording, describes plan:572-574 exactly.

**The preamble's account of r16 matches r16, H35 and H36.**
- **Each of r16's eight observations** gets one disposition, and each disposition matches H35 or H36:
  - O1, O2, O4 and O5 are taken in the sections H35 names;
  - O3 is decided before step 8;
  - O6 and O7 take no change;
  - O8 is taken under H36.
- **The planner's three questions, as r16 section 8 reads them:**
  - Q1, the period and the parentheses, stay (H35);
  - Q2 is r16's R1;
  - Q3 is taken with O8 under H36.
- **r16's UNVERIFIED item on S2-abort's 26 passes** stays as Mutation proofs records it (plan:2916), as H35 says.
- **H35's description of the two punctuation choices** matches the limiter row (plan:62, "(R2:801-803)", closed by a
  period) and r16 section 8, item 2.

### 5. H35 to H37

**H37, on the two points the caller names.**
- **It is stated once.**
  - H37 is defined at plan:626-630.
  - "exception to H21" appears only at plan:629.
  - Grep finds no other mention of H37.
- **M7's is the only Observed cell changed.**
  - The last hunk's only removed and added lines are M7's row (diff lines 133-134).
  - Its M3-rerun, S1-fix-A, S1-fix-B, M8, M9 and M10 rows are context.
  - No other hunk falls in Mutation proofs.

**F1. plan:2911 against plan:402-404 and plan:629: writing H35's words into M7's Observed cell departs from H21's
timing clause, and no decision excepts that clause.**
- **The rule.** H21 (plan:402-404) reads: "'Observed' in Mutation proofs is written only by the planner, from the
  logs, in the first plan revision after the human has accepted a step's logs; no other role writes it, and until
  then it stays `pending`."
- **The timing.**
  - The human accepted S2's logs under H31 (plan:525-526).
  - The first plan revision after that, 81241a1, wrote M7's cell, and r16 reviewed it.
  - H35's words are written into the cell in f156b3b, a later revision.
- **The plan's own reading.**
  - H37 treats this edit as a write that H21 governs: it calls the edit "the one exception to H21's 'no other role
    writes it'" (plan:629).
  - On that reading, the same write also falls outside "in the first plan revision after the human has accepted a
    step's logs".
  - No decision excepts that clause.
- **The other readings, none of them recorded.**
  - **Only the first fill.** H21's timing clause may govern only the first fill from `pending`. The Mutation proofs
    header paraphrases H21 as "stays `pending` until the planner fills it" (plan:2897-2898).
  - **H35 as the exception.** H35, as a later and specific decision that orders this very edit, may itself be the
    exception.
  - The plan records neither reading. It records the author-clause exception explicitly (H37) and the timing one
    nowhere.
- **Origin.** r16 offered the cell change as optional (r16:463) without noting H21's timing clause. That omission is
  r16's.
- **Why it matters.** The plan records each departure from a stated rule as an exception, and H37 does exactly that.
  On H37's own reading, the edit departs from two clauses of H21, and the record names one.
- **The rule broken:** H21's "in the first plan revision after the human has accepted a step's logs".
- **Nothing else breaks a stated rule.**
  - H35's other parts touch no other rule.
  - H36's two citations carry their commit, so they do not contradict the header's "Code facts are read at HEAD
    `ece0277`" (plan:649). H36 cites that sentence for the rest.

### 6. The rest

**The other citations in the changed sentences hold at HEAD.**
- These sentences now hold citations tagged "at `87cad93`" next to citations that carry no commit, so I checked the
  untagged ones:
  - Program.cs:186 is `app.UseAuthentication();`, and :193 is `app.MapStaticAssets().AllowAnonymous();`;
  - appsettings.json:19 is `"AccessTokenMinutes": 15,`;
  - EnvanexWebApplicationFactory.cs:63 sets `Jwt:AccessTokenMinutes` to "15";
  - JwtOptionsGuard.cs:30 is `ThrowIfNotPositive(options.AccessTokenMinutes, "Jwt:AccessTokenMinutes");`.
- So tagging only the two re-pointed citations misleads no reader at HEAD.

**No changed line makes another statement false.**
- **The preamble of Revision after Phase 2** (plan:501-502) still holds. No Files list, signature or Validation
  command changed: the Phase 2 change is in the record bullet after the command block.
- **Its "What changes" bullets** on Validation (plan:543-544) and DB review (plan:552-554) still describe their
  sections.

**Phase 5 is unchanged.**
- At the old blob, Phase 5 is :2745-2841. That is the new :2795-2891, less the 50 lines the revision adds before it:
  49 in the r16 section and 1 in DB review.
- The hunks start at old :563, :583, :736, :809, :1401, :1787 and :2858. None falls in that range.
- :2858 is in Mutation proofs, which starts at old :2842.

**r16's O3, O6 and O7.**
- The revision bears on none of them except H35's deferral of O3 (see O2 below).
- r16's UNVERIFIED list stays as r16 left it.

### Observations (no change required)

**O1. plan:566 cites code re-review r1:16-18 for the mapping "at `d2da0fb`", but r1 states the mapping at its own
HEAD, 63c1ac3 ("here", r1:5 and r1:14-17).**
- The mapping holds at d2da0fb, because both of these show it:
  - the file at HEAD, whose code is d2da0fb's, has all four lines (section 2);
  - tester-verdict.md:263, read at d2da0fb, gives :56-60 and :83-84.
- So the citation supports the claim. A reader who follows it has to carry r1's commit forward.

**O2. Pipeline and order's step 8 (plan:978-982) cites H29 for the median, but not H35's deferral.**
- **H35's deferral:** "Where the three-run median's record goes (r16's O3) is decided before Pipeline and order's step
  8".
- **Where it is cited now.** Only in the r16 section (plan:602-603, :615-616).
- **Precedent.** The plan needs no pointer by precedent: r13's O5 was deferred the same way (plan:437-439).
- **What a pointer would add.** A pointer in step 8 would keep the deferral in front of whoever runs that step, for
  example "(where its record goes is decided before this step, H35)". That is r16's O3 concern: a tracked record made
  after the tester means running the tester again.

### UNVERIFIED claims and what settles each

- **That M7's row changed only from "its" to "M7.txt's", byte for byte.**
  - By reading, it did.
  - `git diff --word-diff=porcelain HEAD~1 HEAD -- thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md`
    settles it: M7's row should show one `-its` and one `+M7.txt's`, and nothing else.
- **That M7.txt's line 83 holds the cookie value, and that the masked copy differs from M7.txt only there.**
  - This rests on the caller's account of the masked copy.
  - Two checks settle it without printing the value:
    `diff <(sed 83d TestResults/feat-pr7-session-security/mutations/M7.txt) <(sed 83d .git/planner-input-d2da0fb/M7-masked.txt)`
    printing nothing, and `wc -l` giving 128 for both files.
- **That 87cad93 is "the last commit that changed code" (H36).**
  - `git log -1 --format=%h -- src tests db` settles it.
  - Nothing depends on it: either way, the lines at 87cad93 are the lines at HEAD.
- **The commits, blobs, SHA-256s, diff and file lists.** They are the caller's, taken as given. I recomputed no hash.
- **r16's UNVERIFIED items** stand as r16 left them (H35).

This verdict is on the plan's text. It approves no deploy, and no finding loosens #16 or any other deploy gate.

## Required changes

One change, text only. A re-review needs to read only the changed lines and the plan's raw diff.

- **R1. plan:626-630 (H37), or a decision recorded beside it: record how H21's timing clause applies to H35's words
  in M7's Observed cell (F1).**
  - The human chooses one of these. Each is a decision, so it is the human's:
    - (a) H37's exception also covers H21's "in the first plan revision after the human has accepted a step's logs"
      (plan:402-403), for H35's words in M7's Observed cell only. H37's sentence then names both clauses;
    - (b) that clause governs only the first fill from `pending`, so a later wording change the human decides for a
      filled cell is not a departure from it.
  - The planner records the answer once.
  - Nothing else changes: not H21's text, not H35, and not M7's cell.
