Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..7e67ba77e3e9fc5277fda7ec2a878b6ca0856a2f
Head: 7e67ba77e3e9fc5277fda7ec2a878b6ca0856a2f

## Findings

`plan:N` is line N of the plan at `7e67ba7`. `r9:N` is line N of the ninth re-review. `I`, `δ`, `T` and `L` are
the plan's names for the interval, the deadline, the idle timeout and the absolute lifetime.

### What I read and what I could not do

I read:
- the whole plan and the ninth re-review;
- the sources OQ-3 cites for candidate (b):
  - T1, `thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md` (:180-259, :296-347);
  - its corrections file, `2026-11-03_pr7-hosting-and-deploy-corrections.md` (:200-259);
  - R2, `thoughts/shared/research/2026-11-05_pr7-security-architecture.md` (:240-349);
- `JwtAppSettingsTests.cs` and `DemoAppSettingsTests.cs`, the pattern the new case follows;
- `appsettings.json` and `appsettings.Development.json`;
- `Directory.Packages.props` and `Envanex.Infrastructure.csproj`, for the SqlClient version C6 names;
- these Learn pages:
  - Microsoft.Data.SqlClient `SqlCommand.ExecuteReaderAsync` (6.1);
  - Microsoft.Data.SqlClient `SqlConnection.OpenAsync(CancellationToken)`;
  - EF Core, "Asynchronous Programming";
  - SqlClient, "Asynchronous programming".

I have no shell, so I built, ran and diffed nothing. I took the advisor's hunk map as given. In particular, that
OQ-3's cookie clause, H17's record, H11 to H16, the mutation table and the rollback notes are unchanged since
`e45202c` is the advisor's diff, not mine.

H1 to H17 bind. Every claim of mine that no Learn page or record settles is marked UNVERIFIED, with what would
settle it.

### Required

**R1. OQ-3's restated circuit consequence drops the condition that its own cited source attaches.**
plan:2443-2445. The r9 R1 row repeats it (plan:313).

- **What the plan says.** "...a circuit's checks meet the 'never pauses' row's condition ... so on candidate (b)
  the database does not pause while a circuit is open, and it consumes its allowance at that row's rate". The
  sources cited for it include corrections C2.4-C2.5 (plan:2441).
- **What C2.4 says about this pattern.**
  - "The topic 1 file's pattern, a database query every 30 minutes for as long as a tab stays connected, holds
    only while every revalidation succeeds" (corrections :218-220).
  - Its corrected statement says the same of "each connected, authenticated circuit": "the every-30-minutes
    pattern lasts only while every revalidation succeeds" (corrections :242-246).
  - Nothing in this condition depends on the interval.
- **What the plan's own design adds for the new provider.**
  - Any non-`Valid` verdict signs the circuit out, and the run ends (B3, plan:1454-1456; G = 0, plan:472-474).
  - A run makes no check after its cap. It waits for the cap and applies `LifetimeExceeded` (B3,
    plan:1450-1452).
  - An anonymous state starts no run (B2, plan:1440).
  - A circuit that has flipped to anonymous stays open. The user sees the NotAuthorized template until a full
    navigation (R2:310).
- **So what follows.**
  - The sources and the design support this: the database does not pause while a signed-in circuit's checks
    keep succeeding, which lasts at most until that circuit's cap.
  - They do not support "while a circuit is open". A circuit that a failed check or its cap has signed out stays
    open and queries nothing more, so the database can then pause.
  - The plan states this case itself in the next sentence: "A circuit whose check does meet a paused database is
    still signed out" (plan:2447-2448).
  - H17 names its cause: "more occasions on which a transient database error ends a fail-closed session"
    (plan:270-271).
- **Where the wording came from.** r9's required change 1 proposed it: "So on candidate (b) the database does
  not pause while a circuit is open" (r9:257-259). The plan took the suggestion as offered, so the omission is
  r9's.
- **Why it matters.**
  - OQ-3 records this "as an input to the hosting decision", and OQ-4 points at it (plan:2459).
  - The human asked whether the consequence follows from the sources it cites. As written, it does not.
- **What it does not touch.** H17's "a check every 15 minutes per open circuit" (plan:270) is the human's
  statement of the cost, and it stays. This finding concerns only the consequence that the plan derives.

**R2. Two sentences attribute to H17 a rule that H17 does not state.** plan:849-850 and plan:306-307.

- **What the plan says.**
  - plan:849-850: "These are H17's values: a change to them is a human decision (H17), and it fails this test".
  - plan:306-307: "so that a change to them, a human decision under H17, fails a test".
- **What H17 says.** "Any later loosening of these values is a separate human decision based on measurement"
  (plan:279-280). It covers a loosening, says that decision rests on measurement, and says nothing of other
  changes.
- **The difference.**
  - Both sentences widen "loosening" to "a change" and drop "based on measurement", then cite H17 for the
    result.
  - ADR 0009's coverage list states H17's rule as recorded (plan:413-414), so the plan now states it two ways.
  - The wider rule, that a change to OQ-3's values is the human's to make, has support: H16, "The human decides
    OQ-3's values" (plan:139). But that is H16, not H17's text.
- **Why it matters.** H1 to H17 bind as the plan records them, and the human asked whether any sentence goes
  beyond one.

### Observations (no change required)

**O1. C6 cites one of the two Learn pages its "so" needs.** plan:802-805.
- "The reader gets the linked token, so the real store is asked to abandon its command" depends on two links:
  - EF Core hands the token to SqlClient. Learn's EF Core "Asynchronous Programming" page settles this, but the
    plan does not cite it: "EF Core passes cancellation tokens down to the underlying database provider in use
    (e.g. Microsoft.Data.SqlClient). These tokens may or may not be honored".
  - SqlClient treats the token as a request to abandon. The cited `ExecuteReaderAsync` page settles this.
- A read that is still opening its connection at `ApplyBefore` is cancelled in `OpenAsync`, not in a command.
  - Learn's `SqlConnection.OpenAsync(CancellationToken)` uses the same words: "request that the operation be
    abandoned before the connection timeout elapses".
  - "its operation" would cover both stages.
- Learn's SqlClient "Asynchronous programming" article supports C6's UNVERIFIED: "Cancellation is best effort.
  The operation might finish before cancellation takes effect".
- So C6 states only what Learn settles. Its citation is one page short.

**O2. OQ-3's cookie clause cites the wrong lines for the sign-in.** plan:2438.
- The clause cites R2:254 for "the user then signs in against the same resuming database".
- R2:254 covers the 40613 and the due request. The sign-in against the same database is at R2:263-264.
- The clause is unchanged, and r9 asked that it stay unchanged, so this is noted only.

**O3. G7's Governs cell still names only H16.** plan:176.
- Its reason now rests on H17.
- Elsewhere the Governs cell also names the later decision once a row comes to rest on one: row 1, "H1; the
  pending-task rule H11", and row 3, "H3; the serving-write direction H14".

**O4. The new case's scope.**
- It binds the shipped appsettings.json only, as JwtAppSettingsTests does (JwtAppSettingsTests.cs:19-34).
- It fails if a value there changes. It also fails if a key is removed while its initializer changes, because
  the binding then falls back to the initializer (UNVERIFIED for the missing-key case: binding a section without
  that key and asserting the property settles it).
- An override in an environment-specific file or in host settings does not fail it. None exists today:
  appsettings.Development.json's `Auth` holds only `Cookie`.
- So "it fails this test" holds exactly for a change to appsettings.json's values.

**O5. On candidate (b), F1's idle unload may end a lone circuit.**
- On F1, "the app unloads 20 minutes after its last request" (T1:315), and the unload ends in-process circuits
  (T1:181-182).
- The sources do not say whether an open circuit's WebSocket counts as a request. UNVERIFIED: observing the
  process on the real host with one circuit open and no other traffic settles it, within the measurement H17
  already requires.
- The plan's sentence stays true either way, since an unloaded circuit is not open. But how much of the
  allowance a lone circuit uses depends on the answer.

**O6. ADR 0009's coverage list names only part of H17.** plan:412-414.
- It names H17's values, their reason, their unmeasured cost and the loosening rule, as r9's O2 asked.
- H17 also says:
  - the values are not values for a pilot;
  - what ValidationDeadline is, and that it "is not lengthened to make up for weak infrastructure";
  - IdleTimeout "does not measure user inactivity and does not bound an open circuit".
- The human writes the ADR, so the list is only a prompt.

### Item 1. "Review response, re-review r9" (plan:300-314)

| # | Pointed text exists | Resolves as r9 stated, or taken where the section says | What remains |
|---|---|---|---|
| R1 | Yes: OQ-3, plan:2438-2451; row 21, plan:103 | r9's first form, point by point. The 30-minute derivation is named (plan:2438-2440). The scenario arithmetic, the allowance, AutoPause and G = 0 are stated (plan:2440-2447). The consequence is marked UNVERIFIED, with the measurement (plan:2448-2451). The cookie clause, "not a reason to loosen anything" and H17 are kept (advisor's diff). T1:194-199, :210-225 and C2.4-C2.5 are cited (plan:2441). OQ-4 is unchanged and still true (plan:2459) | R1 above: "while a circuit is open" drops C2.4's condition. The wording is r9's |
| R2 | Yes: C6, plan:801-811 | Yes. "stops its command" is gone. "asked to abandon" quotes Learn. Whether and when the command ends is UNVERIFIED, with both settlers: SqlClient at 6.1.6, and `sys.dm_exec_requests`. "Nothing in the design depends on it" rests on C7 and on the read owning its scope. 6.1.6 matches the repository's own record (Envanex.Infrastructure.csproj:17). B8 is unchanged (plan:1496-1497) | O1: one citation short |
| O1 | Yes: plan:846-850 | Taken: four literals, in the JwtAppSettingsTests pattern (JwtAppSettingsTests.cs:38-54 asserts the JWT lifetimes as literals) | R2 above: the attribution |
| O2 | Yes: plan:412-414 | Taken: the values as the starting configuration, their reason, their unmeasured cost and the loosening rule | O6: a prompt only |

- No mutation row changes, as the section says: M31 (plan:2394) is still the last ID.
- Rows 21 and G7 carry their r9 pointers (plan:103, :176).

### Item 2. H1 to H17

- R2: plan:306-307 and :849-850 go beyond H17's text.
- No other sentence goes beyond or against one:
  - The new OQ-3 text keeps H17's values and "not a reason to loosen anything".
  - "It is to be measured on the real host, as H17 requires" matches H17's "is to be measured on the real host"
    (plan:271-272). The allowance's consumption is part of the cost H17 names, "a check every 15 minutes per open
    circuit".
  - The ADR list states H17's loosening rule as recorded.
  - G7's "with the values decided (H17)" and row 21's pointer state no rule.
  - C6 touches no H-decision.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a
tolerance.
- A search for toleran, slack, grace, leeway, approximat, margin, skew, loosen, lengthen and extend finds:
  - the prohibitions r9 listed;
  - H17's "not lengthened" (plan:274);
  - r9's new matches, each a prohibition or a pointer to H17's rule (plan:308, :313, :414, :2434-2436).
- OQ-3's "about 19 minutes" and "about 40.7 hours" are scenario figures for the database. They are not about the
  bound.

### Item 4. The changed text

- **OQ-3 (plan:2431-2456).**
  - It follows from T1 and the corrections file for a circuit whose checks keep succeeding. The conclusion as
    written is R1.
  - Its arithmetic is marked UNVERIFIED, with the measurement that settles it (plan:2448-2451), and S's caveat
    is named (T1:212-213).
  - "No earlier than S + D, about 19 minutes" is T1's figures with P ≥ 0 (T1:196, :210-217).
  - 40.7 h is T1:225's 146,400 s.
- **C6 (plan:801-811).** It states only what Learn settles, and marks the rest UNVERIFIED (O1).
- **`AppSettings_SessionSection_ShouldShipTheDecidedValues` (plan:846-850).**
  - It fails if any of the four values in appsettings.json changes: it binds that file as JwtAppSettingsTests
    does and compares each value with a literal.
  - A removed section fails it if the coder keeps the pattern's `section.Exists()` assertion
    (JwtAppSettingsTests.cs:31-32). The plan names the pattern.
  - Scope: O4. Attribution: R2.
- **ADR 0009's coverage list (plan:410-420).** It names H17's four items (O6).
- **Rows 21 and G7.** Row 21 (plan:103) points at OQ-3 since r9. G7 (plan:176) points at the new case (O3).

### Item 5. Claims stated as fact

The human's three claims:
- **"Checks do not pile up": not stated.**
  - C6 now marks its premise UNVERIFIED.
  - B8 says that reads which ignore their token remain outstanding (plan:1496-1498).
  - H8's read guarantee says that N parallel due requests read N times (plan:1204).
- **"The chance of a failure exactly doubles": not stated.** "doubl" and "twice" match only state writes and
  raises (plan:92, :170, :1354). H17 says "more occasions" (plan:270-271).
- **"The effect on test time is negligible": not stated.** plan:289 and :1226-1227 say "not measured".
  plan:595's "likely to reach 1 m" is hedged and says the opposite of negligible.

Otherwise, the changed text holds R1 (an overstated conclusion, not an unmarked fact) and O1 (a missing
citation), and nothing else.

My own claims, UNVERIFIED: O4's missing-key case and O5's WebSocket question.

## Required changes

1. **R1: OQ-3 (plan:2443-2445) and the r9 R1 row's reason cell (plan:313).**
   - Qualify the circuit consequence with the condition C2.4 attaches and with the plan's own run rules.
   - For example, replace "so on candidate (b) the database does not pause while a circuit is open, and it
     consumes ..." with:

     > "so on candidate (b) the database does not pause while a signed-in circuit's checks keep succeeding
     > (corrections :218-220: the pattern 'holds only while every revalidation succeeds'), which lasts at most
     > until that circuit's cap (B3), and it consumes ... . A circuit signed out by a failed check or at its cap
     > checks no more (B2, B3) while it stays open (R2:310), so the database can then pause with it open."

   - Make the same change in the R1 row's reason cell.
   - Keep the rest of OQ-3, H17's values and text, and OQ-4 unchanged.
2. **R2: plan:849-850 and plan:306-307.**
   - State H17's rule as H17 records it. For example:
     - plan:849-850: "These are H17's values: any change to them in appsettings.json fails this test, and any
       later loosening of them is a separate human decision based on measurement (H17)";
     - plan:306-307: "so that any change to them fails a test; a later loosening is a separate human decision
       based on measurement (H17)".
   - If the wider rule is intended, cite H16 ("The human decides OQ-3's values") for it, not H17.

Each of O1 to O6 has a fix of a line or two, if the planner wants it.
