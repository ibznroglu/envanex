Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..2df8c04543b88d941cef5f0b45cccf9b4c75dbe2
Head: 2df8c04543b88d941cef5f0b45cccf9b4c75dbe2

## Findings

`plan:N` is line N of the plan at `2df8c04`. `r10:N` is line N of the tenth re-review. `I`, `δ` and `L` are the
plan's names for the interval, the deadline and the absolute lifetime.

### What I read and what I could not do

I read:
- the whole plan and the tenth re-review;
- the sources OQ-3 cites for candidate (b):
  - T1, `thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md` (:170-354);
  - its corrections file, `2026-11-03_pr7-hosting-and-deploy-corrections.md` (:190-269, C2.4 and C2.5 among them);
  - R2, `thoughts/shared/research/2026-11-05_pr7-security-architecture.md` (:240-354);
- the record behind AR-C6, `thoughts/shared/notes/2026-11-05_pr7-security-architecture-advisor-record.md` (:94-101);
- `JwtAppSettingsTests.cs` and `appsettings.json`;
- these Learn pages:
  - EF Core, "Asynchronous Programming";
  - Microsoft.Data.SqlClient `SqlConnection.OpenAsync`, in the default view (7.1) and the 6.1 view;
  - Microsoft.Data.SqlClient `SqlCommand.ExecuteReaderAsync`, in the default view (7.1) and the 6.1 view;
  - SqlClient, "Asynchronous programming".

I have no shell, so I built, ran and diffed nothing. The hunk map is the advisor's, not mine: in particular, that
H17's record, H11 to H16, the mutation table and the rollback notes are unchanged since `7e67ba7`.

H1 to H17 bind. Every claim of mine that no Learn page or record settles is marked UNVERIFIED, with what would
settle it.

### Required

**R1. OQ-3's new sentence says a signed-out circuit checks no more while it stays open. The plan's own B1 and B2
start a new run on that same open circuit when a reconnect sets an accepted principal.** plan:2475-2478. The r9 R1
row (plan:315) and the r10 R1 row (plan:334) repeat it.

- **What the plan says.** "A circuit that a failed check signs out, ... or that its cap signs out, checks no more,
  since its run has ended and an anonymous state starts none (B3, B2), while it stays open (R2:310), so the
  database can then pause with it open."
- **What the plan's own rules add.**
  - The hub sets the state on start, reconnect and resume (B1, plan:1451; Slicing rationale, plan:29-31; OQ-11,
    plan:2514). A reconnect is a second set on the same provider (plan:1707).
  - The record says the same: "`ConnectCircuit` calls `SetCircuitUser(Context.User)`" and "A reconnect re-attaches
    to the existing circuit ... and keeps its provider" (advisor record :97, :101).
  - B2 starts a run for a completed, authenticated, readable principal that is before its latest verdict moment
    and before its cap (plan:1473-1474).
  - The reconnecting request passes the cookie path first (plan:1476). If that cookie is not due, it is accepted
    without a read. If it is due, it is accepted once a read finds the user unchanged (Phase 2, behaviour 2-4,
    plan:1211-1220).
- **So what follows.**
  - Take a circuit signed out by a failed check, for example one whose check met a paused or briefly unreachable
    database. If its transport drops and reconnects with an accepted cookie, it starts checking again. The circuit
    stays open throughout.
  - After the cap, the session's cookie is rejected at every request (Session bound, Cap, plan:479). Only a new
    sign-in can then bring a principal that starts a run.
  - So "checks no more ... while it stays open" holds only until such a set. The conclusion, "the database can
    then pause with it open", stays true as a possibility.
- **Where the wording came from.** r10's required change 1 proposed it: "A circuit signed out by a failed check or
  at its cap checks no more (B2, B3) while it stays open (R2:310)" (r10:224-225). The plan took the suggestion as
  offered, so the omission is r10's.
- **Why it matters.**
  - The human asked whether this consequence follows from B2 and B3. B2 has a branch that starts a run, and B1
    names the writer that takes it on an open circuit.
  - OQ-3 records the consequence "as an input to the hosting decision" (plan:2462-2463), and OQ-4 points at it
    (plan:2491).
  - On candidate (b), a check that meets a paused database triggers the resume (R2:254). A reconnect after that
    can restart the checks and keep the database online again.
- **What is UNVERIFIED here.** The finding rests on the plan's own text, which states both premises.
  - That the hub sets the state on reconnect is the plan's AR-C6, advisor reading (OQ-11). 7b's
    `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` settles it.
  - That a signed-out circuit's dropped transport reconnects to the same circuit without a full navigation is
    framework runtime behaviour. Dropping and reconnecting the transport of a signed-out circuit in 7b's harness
    settles it, alongside `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`.

### Observations (no change required)

**O1. C6's quotations are verbatim, and one step rests on a reading.** plan:821-838.
- All four quotations match Learn word for word:
  - EF Core, "Asynchronous Programming": "EF Core passes cancellation tokens down to the underlying database
    provider in use (e.g. Microsoft.Data.SqlClient). These tokens may or may not be honored - consult your database
    provider's documentation."
  - `SqlConnection.OpenAsync(CancellationToken)` and `SqlCommand.ExecuteReaderAsync(CancellationToken)`: the two
    "request that the operation be abandoned before the connection/command timeout elapses" sentences. Both are
    the same in the default 7.1 view and in the 6.1 view. The 6.1 view lists package 6.1.3; the resolved version
    is 6.1.6 (T1:234).
  - SqlClient, "Asynchronous programming": "Cancellation is best effort. The operation might finish before
    cancellation takes effect, and the observed exception depends on where cancellation occurs."
- The EF Core sentence names no call. "Whether the read is still opening its connection" rests on reading it as
  covering the connection open.
  - That EF Core passes the query's token to `DbConnection.OpenAsync` is UNVERIFIED by Learn. EF Core's relational
    connection source at the pinned version settles it.
  - Nothing in the design depends on it (C6's last sentence), so no change is required.
- The 6.1 `ExecuteReaderAsync` page also notes, in its parameterless overload's remarks, "a known issue with
  canceling queries via a cancellation token". It could stand beside C6's UNVERIFIED if the planner wants it.

**O2. The r10 R1 row cites C2.4's words at two line ranges.** plan:334.
- It quotes "holds only while every revalidation succeeds" for ":218-220, :242-246".
- Those words are at corrections :219-220. :246 says "lasts only while every revalidation succeeds".
- OQ-3 itself is exact: "...; likewise :242-246" (plan:2473-2474).

**O3. The r10 R1 row says "The rest of OQ-3 ... unchanged".** plan:334.
- O2 changed OQ-3's cookie clause in the same revision (R2:263-264 added, plan:2466).
- The preamble records that change (plan:324-325), so nothing is hidden. "unchanged by R1" would be exact.

**O4. Two rows say only part of what changed in r10.**
- The r9 R2 row's r10 note (plan:316) names the "operation" wording, EF Core and `OpenAsync`. It does not name the
  "best effort" citation that the r10 preamble lists (plan:324). Its Tests-or-validation cell still says "whether
  and when the command ends", where C6 now says "operation".
- G7 (plan:176) carries no r10 marker for its new Governs cell. The r10 preamble records the change (plan:325-326).
- So the preamble's "point at the changed text and say so" (plan:329-330) holds:
  - in full for row 21, the r9 preamble and the r9 R1 row;
  - in part for the r9 R2 row and G7.

### Item 1. "Review response, re-review r10" (plan:318-335)

| # | Pointed text exists | Resolves as r10 stated, or taken where the section says | What remains |
|---|---|---|---|
| R1 | Yes: OQ-3, plan:2459-2488; the r9 R1 row, plan:315; row 21, plan:103 | As r10 stated it. C2.4's condition is quoted with its lines (plan:2472-2474). The cap bounds the succeeding checks (B3). A circuit signed out by a failed check or at its cap checks no more (B3, B2) while it stays open (R2:310). The former paused-database sentence is merged in. The UNVERIFIED marking and the measurement stay, and so does H17's "a check every 15 minutes per open circuit" (plan:270). OQ-4 is unchanged and still true (plan:2491) | R1 above: "checks no more" leaves out the reconnect set; the wording is r10's. O2, O3 |
| R2 | Yes: the test's entry, plan:873-878; the r9 preamble, plan:304-308 | Yes. Both say what the test does: any change to the four values in appsettings.json fails it. Both quote H17's rule verbatim (plan:279-280). The wider rule is not stated, so H16 is not needed | — |
| O1 | Yes: C6, plan:821-838 | Taken: EF Core's sentence, "operation", `OpenAsync`, and "Cancellation is best effort" beside the UNVERIFIED | O1 above |
| O2 | Yes: plan:2466 | Taken: "(R2:254, :263-264)". R2:263-264 is the fail-closed sign-in: "on the free offer that sign-in hits the same database" | — |
| O3 | Yes: plan:176 | Taken: "H16; the decided values H17" | O4 above |
| O4 | Yes: plan:876-877 | Answered. The wording scopes the test to the four values in appsettings.json, as r10's O4 concluded. A removed key with an unchanged initializer leaves the bound value unchanged, so the test passes and no value has changed. The missing-key binding stays r10's UNVERIFIED | — |
| O5 | — | Not taken, and the reason holds. H17 says the cost "is to be measured on the real host" (plan:271-272). How long a lone circuit stays open is part of that cost, and r10's O5 already placed it "within the measurement H17 already requires" (r10:130-132). OQ-3's measurement, with one circuit open, would observe it | — |
| O6 | Yes: plan:433-434 | Taken: the list points at H17 "in full as recorded" in the r8 section, which exists (plan:267-280) | — |

- No mutation row changes, as the section says: M31 (plan:2422) is still the last ID added.

### Item 2. H1 to H17

- Every statement of H17's rule on later changes quotes it as recorded:
  - plan:279-280 is the record itself;
  - plan:307-308, :335 and :877-878 quote it.
- Elsewhere the plan only points at the rule: plan:309-310, :433-434 and :2461-2462.
- "a change to them" and "a human decision under H17" no longer occur (Grep).
- No changed sentence goes against or beyond H1 to H17:
  - OQ-3 keeps H17's values and "not a reason to loosen anything".
  - OQ-3's "as H17 requires" matches H17's "is to be measured on the real host".
  - R1 concerns a derivation from B1 and B2, not a decision.
  - C6, the ADR list, row 21 and G7 state no rule.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.
- A search for toleran, slack, grace, leeway, approximat, margin, skew, loosen, lengthen and extend finds:
  - prohibitions;
  - H17's "not lengthened" (plan:274);
  - quotations of H17's loosening rule (plan:307, :335, :877);
  - the earlier matches that r10 listed.
- OQ-3's "about 19 minutes" and "about 40.7 hours" are figures for the database scenario, not for the bound.
- "which lasts at most until that circuit's cap" agrees with the cap (B3; Session bound, Cap).

### Item 4. The changed text

- **OQ-3 (plan:2459-2488).**
  - The cookie clause says what T1:197-198, R2:254 and R2:263-264 say.
  - "derived for a 30-minute interval": corrections :222 and R2:341-342.
  - "no earlier than S + D, about 19 minutes": T1's S of at least 240 s plus D of 900 s, with P ≥ 0 (T1:196,
    :210-217).
  - "does not pause while a signed-in circuit's checks keep succeeding": T1:195, :210-217 and :225, with C2.4's
    condition (corrections :219-220; likewise :246).
  - "which lasts at most until that circuit's cap": B3, plan:1478-1480.
  - "40.7 hours": T1:225.
  - "stays open": R2:310.
  - "checks no more ... while it stays open": R1.
  - The consequence is marked UNVERIFIED, with the measurement and S's caveat (T1:212-213).
- **C6 (plan:821-838).** The quotations are verbatim and support what C6 states, apart from the reading noted in
  O1. "Whether and when the operation then ends" stays UNVERIFIED, with two settlers.
- **The test's entry (plan:873-878).** It says what the test does and no more:
  - it binds the shipped appsettings.json and compares each value with a literal, as JwtAppSettingsTests.cs:38-54
    does (three facts: 15, 7 and 30);
  - so any change to the four values there fails it;
  - "These are H17's values" and the H17 quotation claim nothing about the test.
- **ADR 0009's list, rows 21 and G7, and the r9 rows.** All point at text that exists. O4 covers what two of them
  say.

### Item 5. Claims stated as fact

The human's three claims:
- **"Checks do not pile up": not stated.**
  - The r9 R2 row says no such statement is added (plan:316).
  - C6 keeps whether and when the operation ends UNVERIFIED.
  - B8 keeps the outstanding reads (plan:1522-1526).
- **"The chance of a failure exactly doubles": not stated.** "doubl" and "twice" match only state writes and raises
  (plan:92, :170, :1382). H17 says "more occasions" (plan:270-271).
- **"The effect on test time is negligible": not stated.** plan:289 and plan:1254-1255 say "not measured", and
  plan:614-615's "likely to reach 1 m" is hedged.

Otherwise the changed text holds R1, a derived claim that the plan's own rules contradict in one case, and O1, a
reading the design does not depend on. It holds no unmarked framework or runtime claim of consequence.

My own claims that are UNVERIFIED:
- R1's two runtime premises: 7b's harness settles them, as named in R1;
- O1's EF Core connection open: EF Core's source at the pinned version settles it.

## Required changes

1. **R1: OQ-3 (plan:2475-2478), the r9 R1 row's reason (plan:315) and the r10 R1 row's reason (plan:334).**
   - Qualify "checks no more" with the state set that starts a new run on the same open circuit (B1, B2).
   - For example, replace the text from "A circuit that a failed check signs out" to "pause with it open." with:

     > "A circuit that a failed check signs out, such as one whose check meets a paused database (corrections
     > C2.4), or that its cap signs out, has no run left, and an anonymous state starts none (B3, B2). It checks
     > again only when a state set brings a principal that starts a new run (B2), as the hub's set on a reconnect
     > does when the reconnecting request's cookie is accepted (B1; AR-C6, advisor reading, OQ-11). After the cap
     > that takes a new sign-in, since the session's cookie is rejected from its cap on (Session bound). While it
     > stays open with no such set (R2:310), the database can then pause with it open."

   - Make the same change in both reason cells, and let row 21's pointer say so.
   - Keep the rest of OQ-3, H17's values and text, and OQ-4 unchanged.

Each of O1 to O4 has a fix of a line or two, if the planner wants it.
