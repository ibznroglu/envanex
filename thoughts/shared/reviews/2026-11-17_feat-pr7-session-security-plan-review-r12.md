Verdict: APPROVED
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..90f17198778e0ce09aa6ecd2bf389a11c7c4cddb
Head: 90f17198778e0ce09aa6ecd2bf389a11c7c4cddb

## Findings

`plan:N` is line N of the plan at `90f1719`. `r11:N` is line N of the eleventh re-review. `I`, `δ` and `L` are
the plan's names for the interval, the deadline and the absolute lifetime.

### What I read and what I could not do

I read:
- the whole plan and the eleventh re-review;
- the sources OQ-3 cites:
  - T1, `thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md` (:185-244);
  - its corrections file, `2026-11-03_pr7-hosting-and-deploy-corrections.md` (:185-246, C2.4 and C2.5 among
    them);
  - R2, `thoughts/shared/research/2026-11-05_pr7-security-architecture.md` (:180-359, so :254, :263-264, :310
    and :341-342);
- the record behind AR-C6, `thoughts/shared/notes/2026-11-05_pr7-security-architecture-advisor-record.md`
  (:70-129, C5 to C6);
- `src/Envanex.Web/Components/Routes.razor`, which R2:310 cites;
- these Learn pages:
  - EF Core, "Asynchronous Programming";
  - Microsoft.Data.SqlClient `SqlConnection.OpenAsync` and `SqlCommand.ExecuteReaderAsync`, in the 6.1 view,
    and the 7.1 view through search;
  - SqlClient, "Asynchronous programming";
  - ASP.NET Core Blazor, "dependency injection" (Service lifetime), "server-side state management" (Pause and
    resume circuits) and "authentication and authorization" (Server-side Blazor authentication).

I have no shell, so I built, ran and diffed nothing. The hunk map is the advisor's, not mine: in particular, that
H17's record, H11 to H16, the mutation table and the rollback notes are unchanged since `2df8c04`.

H1 to H17 bind. Every claim of mine that no Learn page or record settles is marked UNVERIFIED, with what would
settle it.

### Required

None. r11's one required change is met (Item 1), and nothing in the changed text needs a change.

### Observations (no change required)

**O1. The r11 section's reason for not adding O1's optional citation holds on two of its three grounds.**
plan:351-355.
- Grounds two and three hold.
  - The note names no issue (no number, no link) and no version, so it settles nothing.
  - C6 already marks whether and when the operation ends UNVERIFIED, with its settlers, and says that nothing
    in the design depends on it (plan:858-865).
- Ground one is worded loosely.
  - Learn's 6.1 page lists four overloads, and two of them take no token: `ExecuteReaderAsync()` and
    `ExecuteReaderAsync(CommandBehavior)`. The note is only in the remarks of `ExecuteReaderAsync()`, which r11
    called the parameterless overload. "the overload without a token" would be exact as "the parameterless
    overload".
  - The note itself speaks of "canceling queries via a cancellation token". Where it sits therefore does not,
    on its own, make it irrelevant to the token overload that C6 cites.

**O2. C6 asserts the connection-open case one sentence before it qualifies it.** plan:850-858.
- "so the real store is asked to abandon its operation at `ApplyBefore`, whether the read is still opening its
  connection or already running its command" reads as fact.
- The next sentence marks the opening-connection half UNVERIFIED and names EF Core's relational connection
  source as its settler. Read together, C6 does not present that half as settled, and its later sentences say
  nothing depends on it.
- If the planner wants the claim and its mark in one place, one clause does it. For example: "... already
  running its command, and, on the reading marked UNVERIFIED below, while it is still opening its connection".
- The command half rests on reading EF Core's sentence as reaching the query's command. r11 accepted that, and
  I do not reopen it.

**O3. OQ-3 names two runtime premises; a third, the completed task, is marked elsewhere.** plan:2506-2519.
- "Before the cap, a reconnect ... brings such a principal" uses B2's last branch, which needs a task that is
  complete at the set. So it presupposes that the hub passes a completed task.
- B2 (plan:1491-1494) and OQ-13 (plan:2567) mark that as advisor reading, UNVERIFIED. Phase 3's framework
  claims (plan:1690-1692) name, as its settler, the same 7b case that OQ-3 names for premise 1.
- A pending task would publish anonymous and start no run (H11). That only adds a case in which the circuit
  checks no more, so the hosting consequence does not change.
- If wanted, premise 1 could read "that the hub sets the state on a reconnect with a completed task", as
  plan:1690 does.
- Learn supports premise 1 in substance: "The authentication context is maintained for the lifetime of the
  connection and is re-evaluated on reconnection" (Blazor "authentication and authorization", Server-side
  Blazor authentication). The path through the provider's `SetAuthenticationState` stays with the 7b case.

**O4. OQ-3 names one writer and leaves the others to its citations.** plan:2506-2508.
- B1 names five writers: the hub on start, on reconnect and on resume, static rendering, and the run's own
  verdicts (plan:1479-1482).
- OQ-3's "on an open circuit that set is the hub's on a reconnect" holds for each of them (Item 4's table).
  OQ-3 gives the reason only by citing AR-C6.
- AR-C6 covers start and resume (record :100). It does not mention static rendering, which writes to the
  request's provider (plan:1114, :1417-1420).
- One clause would say why, if wanted.

**O5. The R1 row's "7b settles them" reads stronger than OQ-3.** plan:360.
- OQ-3 names what settles each premise (plan:2514-2519).
- The first settler is a case that 7b inherits. The second, dropping and reconnecting a signed-out circuit's
  transport, is not among the inherited cases (plan:35-40), and the same cell says that no 7b case is added.
- So premise 2 can stay UNVERIFIED after 7b unless 7b's plan runs that step. Nothing in 7a depends on it, and
  the human's direction is that no case is added. "What settles them is in 7b's harness" would match OQ-3.

**O6. Wording.**
- The r10 R1 row keeps "as one is whose check meets a paused database" (plan:335). OQ-3 now reads "such as one
  whose check met a paused database" (plan:2510-2511).
- The R1 row says that OQ-3 states the consequence "from every rule that ends a run" (plan:360).
  - OQ-3 names the sign-out, the cap and an anonymous set.
  - The other endings follow a set that OQ-3 covers, or close the circuit: B4's discard, B5's supersede and
    dispose, and B7's dispose. So the consequence holds for them, but OQ-3 does not name them.

### Item 1. "Review response, re-review r11" (plan:338-360)

| # | Pointed text exists | Resolves as r11 stated, or taken where the section says | What remains |
|---|---|---|---|
| R1 | Yes: OQ-3, plan:2504-2519; the r9 R1 row, plan:315; the r10 R1 row, plan:335; row 21, plan:103 | Differs from r11's example, and the row says why (plan:360). It does what r11 asked: "checks no more" now holds only "While no such set comes" (plan:2513), after the set that starts a new run on the same open circuit is named (B1, B2; AR-C6). The cap clause reads as a condition (plan:2511-2513). Both reason cells carry the change, and row 21's pointer says so. The rest of OQ-3, H17's values and text, and OQ-4 (plan:2530-2532) are unchanged | O3 to O6 |
| O1 | Yes: C6, plan:855-858 and :864-865; the r9 R2 row, plan:316; the r10 preamble, plan:324-325 | Taken | O2 |
| O2 | Yes: plan:335 | Taken: ":218-220 ... likewise :242-246", as OQ-3 has it (plan:2502-2503). The words are at corrections :219-220, and :218 starts their sentence | — |
| O3 | Yes: plan:335 | Taken: "unchanged by R1 (since r11, O3)" | — |
| O4 | Yes: plan:316; plan:176 | Taken. The r9 R2 row names "Cancellation is best effort", and its Tests cell says that C6 names the operation since r10. G7 carries "(since r10, O3)" | — |
| O1's citation | — | Not added; the reason holds | O1 above |

- No mutation row changes: M31 (plan:2451) is still the last ID.
- No 7b case is added. The inherited list (plan:35-40) and Phase 5's rows :174 and :175 (plan:2358, :2364) name
  the same five live cases as before.

### Item 2. H1 to H17

- H17's rule on later changes is stated only as recorded:
  - the record itself: plan:279-280;
  - verbatim quotations: plan:307-308, :336 and :906-907;
  - pointers only: plan:310, :458-459 and :2490-2491.
- plan:515 and :2531-2532 state H9's rule, and neither changed.
- No changed sentence goes against or beyond H1 to H17:
  - OQ-3 keeps H17's values, "not a reason to loosen anything" (plan:2492-2493) and "as H17 requires"
    (plan:2523).
  - The new derivation restates B1 to B3, Phase 2 and the Session bound. It decides nothing.
  - A circuit that a reconnect signs in again after a revocation is still anonymous by `R + I + δ`:
    - each set anchors at its principal's V (plan:499-503);
    - a reconnect at or after `R + I` carries a due cookie, which its read rejects (plan:496-497).
    So H17's "a circuit is signed out by 15 min 15 s after a revocation" (plan:277) still holds.
  - H11: a pending task starts no run, as B2's last branch requires.
  - H9: G = 0 is kept (plan:2519-2521).
  - C6 and the response rows state no rule.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a
tolerance.
- A search for toleran, slack, grace, leeway, approximat, margin, skew, loosen, lengthen and extend finds only:
  - prohibitions;
  - H17's "not lengthened" (plan:274);
  - quotations of H17's loosening rule (plan:307, :336, :906) and pointers to it (plan:310, :2491);
  - the r9 R1 row's "not a reason to loosen anything ... unchanged" (plan:315);
  - matches in text that did not change.
- OQ-3's new sentences add no figure.
- "then checks again" restates B2's existing branch and stays within the Session bound (Item 2).

### Item 4. The changed text

**OQ-3 against every rule that ends or starts a run, and every writer B1 names (plan:2504-2519)**

| Rule or writer | Effect on an open circuit that has no run | OQ-3 |
|---|---|---|
| B3: a sign-out ends the run; at the cap the run applies `LifetimeExceeded` and ends; no check starts after the cap (C3). B6: a subscriber's exception follows the run's own sign-out | Ends the run | Named (plan:2504-2506) |
| B2: a pending, faulted or cancelled task; an unauthenticated principal; an unreadable, future-dated, capped or overdue principal | Publishes anonymous, or as given, and starts no run | Named: "a set that publishes anonymous starts no run" |
| B2's last branch | The only rule that starts a run: B3's loop continues a run and starts none. B7 adds that a disposed provider starts none, and an open circuit's provider is not disposed | Named, as a necessary condition |
| B4's discard; B5's supersede or dispose; B7's dispose | End a run, but only after a newer set, which B2 covers, or on a closed circuit | Not named; the consequence holds (O6) |
| The hub on start | A new circuit, with its own scope and provider (AR-C6, record :95-96, :100; Learn, Blazor DI: "the DI scope lasts for the duration of the circuit") | Excluded, by citing AR-C6 |
| The hub on reconnect | The same provider (record :97, :101). Before the cap, an accepted cookie (Phase 2, behaviours 2 to 4) reaches B2's last branch | Named, with its two premises UNVERIFIED |
| The hub on resume | A new circuit: "Resuming the circuit establishes a new circuit and initializes it using the persisted state" (Learn, Blazor server-side state management). So a new provider (record :98, :100) | Excluded, by citing AR-C6; Learn settles this half |
| Static rendering | The request's provider (plan:1114, :1417-1420). Learn, Blazor DI: scoped services are recreated "on each HTTP request", while a circuit's DI scope "lasts for the duration of the circuit" | Not named; the consequence holds (O4) |
| The run's verdicts | An applied Valid continues the run, and a sign-out ends it (B3, B4) | Covered by "A run starts only at a set" |
| Session bound, Cap; Phase 2, behaviours 1 and 5 | At or after the cap the cookie is rejected, the reconnect is anonymous, and B2 starts no run | Named (plan:2511-2513) |
| The cookie's idle expiry (Session policy, plan:523-525) | An idled-out cookie is not accepted | Covered by "whose request's cookie is accepted" |

- Sources. Each citation supports what OQ-3 uses it for:
  - T1:194-199, :210-225 and :229-237;
  - corrections C2.4 (:217-228; the pattern's condition at :218-220, and likewise :242-246) and C2.5 (:230-235);
  - R2:254, :263-264, :310 and :341-342.
- R2:310's "stays open" matches this repository.
  - The `NotAuthorized` template shows a message and a link (Routes.razor:14-20) and does not redirect.
  - The template Learn describes would "redirect the user to sign in", but this repository does not use it.
- Runtime premises.
  - OQ-3 names two. Both are UNVERIFIED, and each has its settler (plan:2514-2519).
  - The completed task is marked in B2 and OQ-13 (O3).
  - The exclusion of start and resume rests on AR-C6, which is advisor reading; Learn settles the resume half
    (O4).
- No test and no 7b case is added (Item 1).

**C6 (plan:846-867)**
- All four quotations match Learn word for word:
  - EF Core, "Asynchronous Programming": "EF Core passes cancellation tokens down to the underlying database
    provider in use (e.g. Microsoft.Data.SqlClient). These tokens may or may not be honored - consult your
    database provider's documentation."
  - `SqlConnection.OpenAsync(CancellationToken)` and `SqlCommand.ExecuteReaderAsync(CancellationToken)`, 6.1
    view: the two "request that the operation be abandoned before the connection/command timeout elapses"
    sentences. The 7.1 view carries the same sentences.
  - SqlClient, "Asynchronous programming": "Cancellation is best effort. The operation might finish before
    cancellation takes effect, and the observed exception depends on where cancellation occurs."
- Read with its next sentence (O2), C6 states as fact only what the quotations support.
  - The opening-connection reading is marked UNVERIFIED, with its settler.
  - Whether and when the operation ends stays UNVERIFIED, with two settlers.
  - "For the same reasons, nothing in it depends on whether the token reaches a read still opening its
    connection" follows from C7 and from the read owning its scope and sources.

**The changed rows**

| Row | Says what changed | Points at text that exists |
|---|---|---|
| Row 21 (plan:103) | "and by the state set that starts a new run on the same open circuit since r11, R1" | Yes: OQ-3 |
| G7 (plan:176) | "(since r10, O3)" | Yes |
| r9 R1 (plan:315) | "(wording since r10, R1, and r11, R1)" | Yes: OQ-3 |
| r9 R2 (plan:316) | "since r11, O4" and "since r11 (O1)"; the Tests cell's "(C6 names the operation since r10, O1)" | Yes: C6 |
| r10 preamble (plan:320-331) | "(since r11, O1, ...)" | Yes: C6 |
| r10 R1 (plan:335) | "cited so since r11, O2", "(wording since r11, R1)" and "unchanged by R1 (since r11, O3)" | Yes: OQ-3 and the corrections lines |
| r11 section (plan:338-360) | Its preamble and its R1 row | Yes (Item 1) |

- Each row agrees with OQ-3 and C6 as they now stand.

### Item 5. Claims stated as fact

The human's three claims:
- **"Checks do not pile up": not stated.**
  - The r9 R2 row says that no such statement is added (plan:316).
  - C6 keeps the operation's end UNVERIFIED.
  - B8 keeps the outstanding reads: "Three state sets during one hung check therefore leave three reads"
    (plan:1555).
- **"The chance of a failure exactly doubles": not stated.**
  - "doubl" has no match, and "twice" matches only state writes and raises (plan:92, :170, :1411).
  - H17 says "more occasions" (plan:270-271).
- **"The effect on test time is negligible": not stated.**
  - "negligib" has no match.
  - plan:289 and :1283-1284 say "not measured".
  - plan:640's "likely to reach 1 m" is hedged.

The changed text holds no unmarked framework or runtime claim of consequence:
- OQ-3's premises are marked, in OQ-3 itself or in B2 and OQ-13 (O3);
- AR-C6 is cited as advisor reading;
- C6's readings are marked.

My own claims that are UNVERIFIED:
- That the hub passes a completed task on reconnect (O3). 7b's
  `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` settles it.
- That a static render never writes to a circuit's provider, beyond what Learn's lifetimes say (O4). In 7a,
  `StaticRender_ShouldWriteTheAuthenticationStateOnce`, whose counter reads the request's provider, settles it,
  together with 7b's live cases.

## Required changes

None.

O1 to O6 each have a fix of a clause or a line, if the planner wants it.
