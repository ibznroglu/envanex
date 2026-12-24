Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..e45202c19d43dd1471c2d607311d1c6e31d7f494
Head: e45202c19d43dd1471c2d607311d1c6e31d7f494

## Findings

`plan:N` is line N of the plan at `e45202c`. `I`, `δ`, `T` and `L` are the plan's names for the
interval, the deadline, the idle timeout and the absolute lifetime (plan:409, :1184).

### What I read and what I could not do

I read:
- the whole plan and the eighth re-review;
- the sources that OQ-3 cites for candidate (b), the pausing free database:
  - T1, `thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md` (:188-254, :308-321);
  - its corrections file, `2026-11-03_pr7-hosting-and-deploy-corrections.md` (:210-243);
  - R2, `thoughts/shared/research/2026-11-05_pr7-security-architecture.md` (:246-259, :334-347);
  - the first plan review's F10, which asked for this consequence (review:327-329);
- the files that H17's values reach or that pin them:
  - `appsettings.json` and `appsettings.Development.json`;
  - `EnvanexWebApplicationFactory.cs` (:39-83) and the two rate-limited factories (:49, :48). These are the
    only `WebApplicationFactory<Program>` subclasses under `tests/`;
  - `JwtAuthenticationExtensions.cs` (:30-100);
  - `JwtAppSettingsTests.cs`;
  - the current provider's interval (RevalidatingIdentityAuthenticationStateProvider.cs:35);
  - the test project's namespaces. They follow the folders, so the Validation filters match;
- one Learn page: Microsoft.Data.SqlClient `SqlCommand.ExecuteReaderAsync(CancellationToken)`.

I have no shell, so I built, ran and diffed nothing. I took the advisor's hunk map as given and read every
place it names.
- The r8 section runs from plan:259 to plan:298. plan:300-312 is the separator and the plan's header.
- The previous values were `I` = 30 min, `δ` = 15 s, `T` = 8 h and `L` = 12 h (r4:144). H17 changes only the
  interval.

H1 to H17 bind. I did not review H17's wording. Any claim of mine that no Learn page or record settles is
marked UNVERIFIED, with what would settle it.

### Required

**R1. OQ-3's consequence for circuits on candidate (b) still rests on a 30-minute interval.** plan:2404-2409.
OQ-4 (plan:2417) points at it.

- **What the plan says.** "...so with fail-closed an idle circuit is signed out at its next check once the
  database has paused...", citing corrections :217-228, R2:254 and R2:342.
- **What the cited sources derive, and from what.**
  - Corrections C2.4 (:217-225) derives "with no other traffic a circuit's next revalidation can find the
    database already paused" from "the interval is 30 minutes (RevalidatingIdentityAuthenticationStateProvider.cs:35)".
    It adds that "a 30-minute revalidation alone does not meet the 'never pauses' row's condition of 'a session
    or query at least every 15 min' (topic 1 file:225)".
  - R2:341-343 repeats it: "a lone circuit with no other traffic can find the database paused at its next
    tick (C2.4)".
  - The first review's F10 asked for this consequence, with these citations, under the 30-minute interval.
- **What the same sources give for H17's interval.**
  - A run checks again at the floored start of its last check plus `I` (B3, plan:1420-1424). So with
    `I` = 15 min, an open circuit queries the database about every 15 minutes.
  - That meets T1:225's "never pauses" condition, "a session or query at least every 15 min".
  - By T1:210-217's scenario figures, the database pauses no earlier than S + D, about 19 minutes, after its
    last query. S is 4-8 min and D is 15 min, fixed; T1:217 puts the pause at 20-33 min once P is added.
  - So, by those figures, the database on candidate (b) does not pause while a circuit is open, and a
    circuit's own checks never meet a paused database.
  - Instead, the figures give the opposite consequence:
    - the allowance is consumed at the "never pauses" rate (T1:225: gone after about 40.7 hours online at
      minimum billing);
    - under AutoPause, exhaustion leaves the database inaccessible until the next month (T1:199);
    - with G = 0, every due cookie (R2:254) and every circuit check then fails closed.
- **Why it matters.**
  - OQ-3 records candidate (b) "as an input to the hosting decision". OQ-4 says "Candidate (b)'s consequence
    is the one OQ-3 states".
  - The circuit consequence recorded there rests on arithmetic for a value that H17 replaced. By the plan's
    own sources, it describes a case that the decided interval prevents for a lone circuit, and it leaves out
    the case that this interval creates.
  - The sentence's conditional is still true: a circuit does sign out once the database has paused
    (C2.4's first sentence). Only its premise no longer follows.
- **My own claims, UNVERIFIED.**
  - That a 15-minute check keeps the free database online rests on T1's inputs, which T1:229-237 lists as
    UNVERIFIED. S in particular is "implementation behaviour, not a guarantee" (T1:212-213).
  - Corrections C2.5 calls the figures scenarios.
  - Observing `app_cpu_billed` and the pause events on the target with one circuit open settles it. That is
    the measurement on the real host that H17 already requires.

**R2. C6 states as fact the premise of "checks do not pile up".** plan:784-785.

- **What the plan says.** "The reader gets the linked token, so the real store stops its command at
  `ApplyBefore`."
- **What settles what.**
  - Learn's page for Microsoft.Data.SqlClient `SqlCommand.ExecuteReaderAsync(CancellationToken)` says: "The
    cancellation token can be used to request that the operation be abandoned before the command timeout
    elapses. Exceptions will be reported via the returned Task object."
  - That settles a request to abandon the operation. It does not settle that the command ends at that
    instant, or at all.
  - No advisor record or research file under `thoughts/shared/` settles it. A search for abandon, attention,
    "stops its command" and `ExecuteReaderAsync` finds nothing.
  - No planned test settles it:
    - `ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException` uses an already-cancelled token;
    - `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded` uses the fake reader;
    - `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline` observes the token, not the command.
- **Why it matters.**
  - The human asked that "checks do not pile up" not be recorded as established. The plan never states that
    sentence.
  - B8 (plan:1466-1468) says that reads pile up when a read ignores its token: "a read that does not keeps
    its own scope until it ends", and "Three state sets during one hung check therefore leave three reads".
  - C6 then states that the real store is not such a read. Together, the two sentences record as
    established that real-store reads never outlive their `ApplyBefore`.
  - No earlier review raised this. The human's request is new input for this round.
  - The design does not depend on the claim: the check stops waiting at `ApplyBefore` (C7), and an
    abandoned read owns its scope (C6). So a wording change is enough.
- **My own claim, UNVERIFIED.** I do not know whether the command ends promptly after the request, for
  example when the server cannot be reached. Either of these settles it:
  - reading Microsoft.Data.SqlClient's cancellation path at the resolved version (T1:234 names 6.1.6);
  - observing on the target a real-store read that is blocked past its deadline (`sys.dm_exec_requests`).

### Observations (no change required)

**O1. No test pins H17's values as literals.** plan:819-826.
- `AppSettings_SessionSection_ShouldBindToTheCodeDefaults` compares appsettings.json with the initializers.
  `TestHost_SessionOptions_ShouldEqualTheShippedValues` compares the test host with appsettings.json.
- So the three places that carry the literals (plan:619, :672-675, :881-884) check one another, and a change
  made to all three together passes the suite.
- `JwtAppSettingsTests`, the pattern that plan:820 names, asserts the shipped JWT lifetimes as literals
  (JwtAppSettingsTests.cs:38-54), so that such a change fails a test.
- G7 (plan:176) kept literals out while the values were unapproved (H16). H17 removes that reason and makes
  any later loosening a separate human decision.
- One line would close it: the binding test, or a sibling, also asserts that the four shipped values equal
  H17's.

**O2. The ADR's coverage list does not name H17.** plan:394-402.
- The list names decision 4's bound and G = 0. It does not name:
  - the four values as the starting configuration of PR 7's demo;
  - their reason and their unmeasured cost;
  - the rule that any later loosening is a separate human decision based on measurement.
- The human writes ADR 0009, so this is only a prompt for the list.

### Item 1. "Review response, re-review r8" (plan:259-298)

| # | Pointed text exists | Taken as the section says | What remains |
|---|---|---|---|
| O1 | Yes, plan:992-993 and :1053-1056 | Taken in r8's words: "never runs the code under test inside the release call", and the continuation "need not run inside the test's own call ... so this step can run after the disposal". The "since" clause keeps "the real store's I/O is asynchronous" as a premise, which r8's ellipsis allowed. The conclusion is now a possibility, which the first premise settles for released reads (Learn, `RunContinuationsAsynchronously`) | — |
| O2 | Yes, plan:1743-1745 | Taken: the case fails "for any value such a discard stores other than run B's own task", with the reason that a store of run B's task loses nothing | — |
| O3 | Yes, plan:1573-1576 and the R1 row, plan:243 (both its Tests cell and its reason) | Taken: "one of B2's no-run branches", "enough because every branch shares the one after-lock store". The case itself (plan:1662-1665) and the r7 section (plan:250-251) already said "one of" | — |
| O4 | Yes, plan:2352 | Taken: M12's row lists the late-invalid case and the holder case | — |

H17's record:
- It sits at plan:265-280, in the section Review response, re-review r8. That is where the legend
  (plan:77-79) says it is.
- The section says this revision adds no table row and no mutation ID. Both hold: the section has no table,
  and M31 (plan:2364) is still the last ID.
- The section's list of places that follow H17 (plan:282-289) matches the text at each place (Item 4).

### Item 2. H1 to H17

No sentence treats OQ-3's values as undecided, and none states other values.
- A search for `30 min`, `00:30`, `FromMinutes(30)`, `FromSeconds(30)`, unapproved, undecided, "not
  approved" and proposed finds only:
  - H17's own "instead of every 30" (plan:270);
  - the keep-alive comparison "where an interval of 30 minutes gave 23, 22 and 22" (plan:1196). This is r4's
    arithmetic (r4:152-160);
  - H16 (plan:139), which the r8 section keeps as recorded;
  - rows G7, J6 and J7 (plan:176, :193-194). They name H16, and the r8 section keeps them as records of how
    earlier findings were met. None of them states a value.
- These places all say the values are decided and carry H17's values:
  - Pipeline step 2 (plan:554-555);
  - the Files entries (plan:594-595, :618-620);
  - the initializers' comment (plan:670);
  - the guard test (plan:823);
  - the pins' comment (plan:879);
  - OQ-3 (plan:2401-2403).

No sentence goes against H17 or beyond it.
- The Session policy (plan:463-465) and OQ-8 (plan:2431-2432) call "the idle timeout does not bound an open
  circuit" an assumption. H17 now states the same property, so they do not conflict.
- No sentence says IdleTimeout measures user inactivity. plan:462 speaks of an unused cookie and its last
  request.
- R1 is not against H17. It concerns a recorded input to the hosting decision, which H17 does not govern,
  and that input is stale.
- H1 to H16: the r8 hunks touch none of them, apart from H16, whose open question H17 answers.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a
tolerance.
- A search for tolerance, slack, grace, leeway, approximate, margin, skew and loosen finds:
  - prohibitions, at plan:84, :132, :328, :340, :347, :428, :456, :513, :524, :1459 and :2416-2417;
  - the existing `ClockSkew` fact, at plan:446.
- r8's new matches are prohibitions as well:
  - "Any later loosening of these values is a separate human decision" (plan:279-280);
  - OQ-3's "not a reason to loosen anything" (plan:2404-2406).

H17's bound statements match Session bound for these values:
- "signed out by 15 min 15 s after a revocation" is `R + I + δ` (plan:438-439);
- "no cookie request that starts 15 min or more after it is served with the revoked principal" is `R + I`
  (plan:433-434);
- "an issued access token stays valid until its own expiry" is "Not covered" (plan:445-448);
- "counted as Session bound fixes it on each path" points to `ApplyBefore` (plan:417-419). "When none has
  been applied within it, the session ends" matches plan:420-421 and C4 (plan:776-777).

### Item 4. H17's values in the plan

`I` = 900 s, `δ` = 15 s, `T` = 28800 s and `L` = 43200 s. Each is a whole number of seconds (X1).

| Place | Text | Check |
|---|---|---|
| Pipeline step 2 (plan:554-555) | Decided by H17; Phase 1 ships them | Yes |
| appsettings.json (plan:619-620) | `"00:15:00"`, `"00:00:15"`, `"08:00:00"`, `"12:00:00"` | Yes. appsettings.json has no `Auth` key today, so the new object adds no duplicate key. `Auth:Cookie` is in appsettings.Development.json, a separate file |
| Initializers (plan:670-675) | `FromMinutes(15)`, `FromSeconds(15)`, `FromHours(8)`, `FromHours(12)` | Yes |
| Guard (plan:680-682) | Positive; `δ < I`; `I ≤ T`; `T ≤ L` | Yes: 15 s < 15 min ≤ 8 h ≤ 12 h |
| Guard test (plan:821-824) | Overrides the deadline with the pinned interval | Yes: the deadline is then not shorter than the interval, whatever the values |
| Pins (plan:879-884) | The same four strings | Yes |
| At-cap test (plan:1216-1218) | `D = L - I + 1 s`; 47 requests; 46 gaps of 15 min and one of 15 min 1 s; the last at `S + 705 min 1 s` | Yes: `D` = 42301 s; `n` = ⌊42301/900⌋ = 47; 46 × 900 + 901 = 42301; 705 min 1 s = `cap - I + 1 s` |
| Span and at-cap `Valid` tests (plan:1257-1260, :1265-1266) | `k` = 5 s; 46 requests; gaps of 15 min 19 s or 15 min 20 s; the last at `S + 704 min 55 s` | Yes: `D` = 42295 s; `n` = 46, since 46 × 900 ≤ 42295 < 47 × 900; 42295 = 21 × 920 + 25 × 919; 704 min 55 s = `cap - k - I` |
| Keep-alive counts (plan:1195-1196) | 47, 46, 46; and 23, 22, 22 at 30 min | Yes, the latter as r4:152-160 found |
| OQ-3 (plan:2401-2414) | The values, the conditions and candidate (b) | The values and conditions, yes. The circuit consequence for candidate (b), no (R1) |

Every condition the plan sets on the values holds:
- the keep-alive's: `T > 2I` (8 h > 30 min); `D ≥ I` for each `D`; `⌈D/n⌉ ≤ T - 1 s` (901 s and 920 s are
  within 28799 s);
- each cap test's: `L ≥ 2I + δ` (720 min ≥ 30 min 15 s); `δ ≥ 2 s`; and `I ≥ 3 s`, so `cap - 1 s` falls after
  the last renewal at `cap - 899 s`;
- `k`'s: 0 < 5 s < 15 s, so `ApplyBefore = min(cap - k + δ, cap)` is the cap and the request at `cap - k` is
  due exactly;
- OQ-3's: the conditions above.

Literals in other cases that depend on `I` hold too:
- the new-circuit case (plan:1677-1679) needs a whole-second `I/3` (300 s) and `I - 1 min` (14 min) after it.
  It is anonymous by `T0 + 15 min`, before `R + I + δ` = `T0 + 20 min 15 s`;
- the reconnect case (plan:1674-1675) needs `I > 1 min`;
- the stamp cases (plan:1251-1256, :1695-1698) need `I > δ`.

The literals that depend on `δ` are unchanged, because H17 keeps `δ`: `δ/3` = 5 s (plan:1690) and the 10-s
advance (plan:848).

### Item 5. Claims stated as fact without a record, a Learn page or UNVERIFIED

The human's three:
- "Checks do not pile up": not stated. C6 states its premise as fact (R2).
- "The chance of a failure exactly doubles": not stated. A search for "doubl" and "twice" finds only state
  writes and raises (plan:92, :170, :1324). H17 says "more occasions".
- "The effect on test time is negligible": not stated. plan:289 and :1196-1197 say "not measured".
  plan:576-577's "The median is likely to reach 1 m" predates r8, is hedged and does not say the effect is
  negligible.

New in r8:
- the circuit consequence for candidate (b): R1;
- the keep-alive examples and the "23, 22 and 22" comparison: arithmetic, checked in Item 4;
- the release sentence (plan:992-993): settled by Learn's `TaskCreationOptions.RunContinuationsAsynchronously`
  ("Forces continuations added to the current task to be executed asynchronously"), as r8 found.

My own claims, UNVERIFIED: those stated under R1 and R2. I also took as given the advisor's hunk map and that
only the plan changed since `d46ef0e`.

## Required changes

1. **R1, OQ-3 (plan:2404-2409).** Restate candidate (b)'s consequence for circuits at H17's interval:
   - say that the sources' "a lone circuit ... can find the database paused at its next check"
     (corrections :217-225, R2:341-342) was derived for a 30-minute interval;
   - say that, by T1:210-217 and :225's scenario figures, a circuit that checks every 15 minutes meets the
     "never pauses" condition. So on candidate (b) the database does not pause while a circuit is open, and
     it consumes its allowance at that row's rate. Under AutoPause, exhaustion leaves the database
     inaccessible until the next month (T1:199), and with G = 0 every due cookie and every circuit check then
     fails closed;
   - mark this as scenario arithmetic, UNVERIFIED on the target (T1:229-237, corrections C2.5), to be
     measured on the real host as H17 requires;
   - keep, unchanged:
     - the cookie clause;
     - "not a reason to loosen anything";
     - H17's values and text;
   - cite T1:194-199 and :210-225 and corrections C2.4-C2.5 for the new sentence.

   Alternatively, mark the circuit consequence at a 15-minute interval as not derived by the research and
   UNVERIFIED, with the same measurement as what settles it. OQ-4 (plan:2417) needs no edit once OQ-3 is
   corrected. Neither form changes a value or reopens H17.
2. **R2, C6 (plan:784-785).** Replace "so the real store stops its command at `ApplyBefore`" with what Learn
   settles, and mark the rest UNVERIFIED. For example:

   > "so the real store is asked to abandon its command at `ApplyBefore` (Learn,
   > `SqlCommand.ExecuteReaderAsync(CancellationToken)`: 'request that the operation be abandoned'). Whether
   > and when the command ends is UNVERIFIED. Reading Microsoft.Data.SqlClient's cancellation path at the
   > resolved version, or observing on the target a real-store read blocked past its deadline, settles it.
   > Nothing here depends on it: the check stops waiting at `ApplyBefore` (C7), and the abandoned read owns
   > its scope."

   B8's "a read that honours it ends there" (plan:1466-1467) can stay. It defines honouring and does not say
   the real store does.

O1 and O2 each give a one-line fix, in case the planner wants them.
