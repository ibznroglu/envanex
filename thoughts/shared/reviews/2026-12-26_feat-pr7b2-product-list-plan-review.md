Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-12-25_pr7b2-product-list.md phase 1
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..0894dbe00c42b9b69ddd555437c8943bc61d3563
Head: 0894dbe00c42b9b69ddd555437c8943bc61d3563

Paths are relative to the repository root. "plan" is thoughts/shared/plans/2026-12-25_pr7b2-product-list.md,
"the 7a plan" is thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md, "the 7b1 plan" is
thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md, "the 7b1b plan" is
thoughts/shared/plans/2026-12-25_pr7b1b-visual-identity.md, and "patch" is TestResults/7b2.patch (untracked).
No shell was available. Every claim about runtime, compilation, library behaviour or git is marked UNVERIFIED.

## Findings

### Findings behind the required changes

**F1 (R1). plan:52-64: the table misses the 7a plan's repeated-state-set question.**
- The 7a plan routes this question to 7b's live test: "if the hub accepts repeated state sets on one
  connection, which 7b's live test settles, its limits take the reads that those sets start as an input".
  It says so at :69-71 and again at H51(4), :942-944.
- DBR-7 is the source (thoughts/shared/reviews/2026-12-22_feat-pr7-session-security-db-review-phase3.md:177-187).
  It is marked "an input to 7b and 7c", and it says that "7b's live test" settles it.
- No test in the patch settles it:
  - The reconnect half of `LiveCircuit_OnStartReconnectAndResume_…` reconnects on a new connection
    (`circuit.Connections == 2`, patch:5744-5746).
  - The resume half goes on in a new circuit (patch:5750-5760).
  - Neither one sends a second ConnectCircuit or ResumeCircuit on the same connection.
- The plan, ADR 0010 and the roadmap do not mention DBR-7.
- Why it matters: 7c's plan is told that 7b settles this. It would get neither an answer nor a record that the
  question is still open. Hub-message reads that no HTTP limiter sees would then be missing from the
  limiter's inputs.

**F2 (R2). plan:61 and :66-71: the browser checks that two earlier plans give to 7b2 are misstated, and some are dropped.**
- Row :61 says the 7b1 plan asks browser tests for "the sign-in flow, no sideways scrolling, text at 200 %,
  where the focus goes".
- The 7b1 plan's "From 7b2 on" column (:188-192) gives browser tests more than that:
  - the skip link by keyboard;
  - the header's items having room from 768 px;
  - the focus going into the page after the skip link, and to the heading after a navigation
    (`FocusOnNavigate`, patch:3447);
  - JavaScript off;
  - axe on every state;
  - contrast and the focus ring as rendered;
  - the reconnect dialog and the error bar.
- The 7b1b plan (:141-142), which this plan does not cite, adds a phone held sideways, 200 % zoom, the skip
  link by keyboard, JavaScript off and axe on every state.
- The 7b1 split row (:68) gives 7b2 "its two checks of the grid". The identity note keeps one of them, and it
  keeps the measurement of contrast and focus on the built pages (thoughts/shared/notes/2026-12-25_visual-identity.md:24;
  thoughts/shared/notes/2026-11-07_pr7-visual-design-decisions.md:79-82).
- No browser test in the patch:
  - turns JavaScript off;
  - runs axe;
  - uses the skip link;
  - opens the reconnect dialog or the error bar;
  - uses a phone held sideways (`PageLayoutTests` uses a height of 900 at every width, patch:5885 and :5933).
- The plan moves some of these checks: "The dialog for a lost connection | The human's look", and "axe on
  every state; Safari | The author's trial only" (plan:215-217). It also says that the trial is not evidence
  (plan:188-189).
- "Three things differ" (plan:66-71) names none of these moves.
- Why it matters:
  - Requirements from two earlier plans are dropped or moved without a record.
  - Decision 10 and ADR 0010:79-80 claim that the page works without JavaScript. Decision 2 claims that the
    error bar shows. No check that counts as evidence supports either claim.
  - The 7b1 and 7b1b plans still promise checks that no part runs.

**F3 (R3). plan:120-121, :220-227 and docs/roadmap.md:228: one of NoAccess's two branches has no test.**
- Decision 9 describes two branches.
- Only "Oturumunuz sona erdi" is reached, by `LiveCircuitTests` (`ShouldShowThatTheSessionHasEndedAsync`,
  patch:5830-5835).
- No test reaches the signed-in branch: "Yetkiniz yok" with "Farklı bir hesapla gir" (patch:2499-2504).
  - `SignInTests.UserWithoutTheRole_ShouldGetNeitherAPageNorACircuit` reads the endpoint's 403 body, which
    has the same sentence (src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs:42).
  - The same test asserts that no circuit exists (patch:6419-6423).
- "Three branches have no test of their own" (plan:220-227) leaves this branch out.
- roadmap:228 closes the NotAuthorized gap because "LiveCircuitTests read its text". They read one branch of
  the two.
- Whether the branch can be reached is open:
  - A role change signs a circuit out, and a role-less sign-in gets the 403 before any circuit exists.
  - But the 7a plan reads a reconnect as setting the user of the new connection's cookie (:384). A tab that
    shares its cookies with a later sign-in by a role-less user might reach the branch on its next
    reconnect. UNVERIFIED: a browser test with two pages in one context, a role-less sign-in in the second
    page and a dropped transport in the first, settles it.
- Why it matters:
  - CLAUDE.md asks for a test of every component behaviour.
  - The plan's list of untested branches presents itself as complete and is not.
  - The roadmap records the gap as closed on half of its subject.

**F4 (R4). docs/roadmap.md:199-200, :228 and docs/adr/0010-interactive-pages-and-the-call-from-a-circuit.md:111-113: outcomes are recorded before they exist.**
- At the reviewed head, which is the documents commit, these lines say:
  - "Verified live in PR 7b2";
  - "PR 7b2 — closed";
  - "The live proof ... exists now".
- The session-revalidation row has lost its BLOCKER marker and its sentence "Must be closed before the first
  public deploy." (the text on main is at patch:167).
- At this head no code or test of 7b2 is on the branch.
- The plan says the author's results "are not evidence for the reviewers or the tester" (plan:188-189). Its
  Pipeline (plan:362-363) commits these records before the code.
- The 7a plan gives 7b the condition "No deploy gate loosened, #16 included" (:1485). The table has no row for it.
- Why it matters:
  - CLAUDE.md says: "Record an outcome only once it exists; mark it pending until then."
  - A deploy blocker reads as closed before the five tests that close it have run on this branch.
  - If a review renames or changes one of those tests, the roadmap names tests that do not show what it says.

### Observations (not required)

- **O1. plan:62 and docs/roadmap.md:233.** The figure of 16 requests on a first visit comes only from the
  author's trial, which the plan says is not evidence. No test counts the requests, and 7c sizes its limiter
  on this number. Either say "in the author's trial" in the roadmap row, or count the requests of a first
  visit in a browser test (Playwright's request events).
- **O2. plan:166.** The plan says EF Core escapes `%`, `_` and `[`. The tests cover `%` and `_`
  (patch:7777-7778) but not `[`.
  - UNVERIFIED: whether `Contains` becomes `LIKE … ESCAPE` or `CHARINDEX` in the shipped EF Core. Logging one
    search's command (EF Core event 20101), or adding a `[` case to `GetPageAsync_WithASearch_…`, settles it.
  - The plan's claim that a search is a scan holds in either case.
- **O3. docs/roadmap.md:76 and :211, plan:171.** Three places still speak of realistic data: "realistic
  Turkish seed data", "measured on realistic data", and "7b3 measures them on realistic data". The seed data
  has moved here as 69 products, so no part now brings a realistic volume to measure indexes on (R3 question
  28). 7b3's plan will have to say where its measurement set comes from.
- **O4. thoughts/shared/notes/2026-12-25_visual-identity.md:68.** "How RadzenDataGrid gets there is 7b2's
  decision" stays open in the note and in the plan. The patch decides it: two lines below 48em, with the
  whole row a link (patch:4011). The barcode decision was recorded in the note (:69-70); this one is not.
- **O5. plan:342.** "The test hosts run as `Testing`, which loads no user-secrets" is not true of every host.
  - `DevelopmentEndpointExemptionTests` runs in Development, which loads user-secrets (see the comment in
    tests/Envanex.IntegrationTests/Fixtures/EnvanexWebApplicationFactory.cs).
  - The factory pins `SampleCatalogue:Enabled=false` after the host's own sources, so no secret reaches the
    switch.
  - Browser tests launch the machine's Edge or Chrome with a fresh profile. Policies set for the whole machine
    still apply. They can make a test fail, but not pass.
- **O6. patch:5750-5760.** The resume half of `LiveCircuit_OnStartReconnectAndResume_…` asserts two things:
  that `Blazor.resumeCircuit()` returned true, and that the new circuit's provider was set once. It does not
  check that the hub's resume path, rather than a fresh start, made that circuit. UNVERIFIED: whether
  `resumeCircuit()` returns true only after the hub's ResumeCircuit succeeds. blazor.web.js at the shipped
  version settles it.
- **O7. plan:120-127.** The plan does not say what the back button shows after sign-out. The list's HTML
  holds a sign-out form, so antiforgery should mark the response no-store, and the browser should not
  restore the page from its back-forward cache. UNVERIFIED: a browser test that signs out and goes back
  settles it. The weight is low, because the public demo account can read the same catalogue.
- **O8. plan:106-108.** The plan calls the page bounds "the datasource's". They are the same numbers defined
  twice:
  - `GetProductListQuery.MaxTake` and `MaxSkip` (patch:774-777);
  - src/Envanex.Web/Controllers/ProductsController.cs:49-50 and src/Envanex.Web/DataSource/DataSourceGuard.cs:23.

  No test ties the two, so drift between them would go unnoticed (R3 question 16).
- **O9. Two small mismatches with the patch.**
  - At plan:285-286, `DependencyInjectionTests.cs` reads as if it were under `Sessions/`. Its path is
    tests/Envanex.IntegrationTests/DependencyInjectionTests.cs (patch:7660).
  - plan:297-300 leave out the `= default` that the patch gives the `CancellationToken` parameters
    (patch:661-662 and :1199).

  Both are harmless.
- **O10. Runtime facts that need a run.** UNVERIFIED:
  - that `Microsoft.Playwright` 1.66.1 resolves;
  - that GitHub's ubuntu-latest image ships Google Chrome where Playwright's `chrome` channel looks for it
    (.github/workflows/ci.yml:11 and :29 are unchanged);
  - that two SQL Server containers fit on the CI runner;
  - the earlier counts of 155, 169 and 686 tests.

  `dotnet restore`, a local `dotnet test` and the PR's CI run settle them.

### Verified

- **Decisions 1, 2 and 9, on a full load, in a circuit and when a session ends.**
  - Every page in the circuit names `CanRead` or `CanWrite`, and none is `[AllowAnonymous]`
    (`ComponentRulesTests`, patch:6768-6776).
  - The endpoint authorizes before the page is prerendered.
  - The invoker reads `GetAuthenticationStateAsync()` and authorizes on every call, before it creates a scope
    (patch:2102-2110). The tests cover a user with no role, a signed-out user and a user who signs in again
    (patch:8241-8265).
  - When the circuit's user changes, the router puts NoAccess in the page's place.
  - `LatestCall` drops a call that outlives its component.
  - ProductList clears its products on SignedOut and on Forbidden.
  - The live tests check the server's state, the page heading, the empty table and the link to the login
    page (patch:5830-5835), so they cannot pass on the login page's own notice.
  - Apart from F3 and O7, no path was found on which a user sees data that `CanRead` does not allow.
- **Decisions 3, 4 and 6: the address is bounded.**
  - The page is clamped to 1..501 when the address is read (patch:1520-1522). Skip therefore stays at or
    below 10,000, and Take is 20 (patch:1571-1581).
  - An unknown currency, status or sort is dropped, and a page number that overflows reads as page 1.
  - The handler refuses a page outside the bounds before it queries anything (patch:829-831).
  - A search longer than 200 characters returns empty without a query. That is safe because
    `NameMaxLength` (200) is at least `CodeMaxLength` (50)
    (src/Envanex.Domain/Aggregates/Products/Product.cs:8-9).
- **Decisions 3, 4 and 6: each answer belongs to the last question.**
  - `LatestCall` cancels and drops the older call.
  - Each step builds on the address that was requested last.
  - The beyond-the-end correction applies only if the address has not moved (patch:3035).
  - The persisted first page does not record its address. It is used only on the first parameters set,
    which reads the address of the same document.
- **Queries.**
  - The index claims hold. `IX_Products_Code` (unique) and `IX_Products_UnitOfMeasureId` exist
    (src/Envanex.Infrastructure/Migrations/20260904115921_InitialSchema.cs:77-86, the only migration). No
    index covers the name, the unit name, the reorder point or the currency.
  - The page query (patch:927-1004) behaves as described:
    - every order ends on `Code`;
    - the count comes first, and a skip at or past the total makes no second query;
    - the unit filter is `Any`, which becomes `EXISTS`, ordered and taken at 100 (patch:1008-1015);
    - the currencies use `Distinct`;
    - no `IQueryable` leaves the repository.
  - The seeder's race behaves as the plan describes: its single `SaveChanges` meets the unique indexes on
    `Code`.
- **The three differences.** The roadmap (:65-66, :94), the identity note (:18, :23) and CLAUDE.md
  (patch:640-644) agree with Decisions 4, 5 and 7 and with ADR 0010.
- **The rest.**
  - The Files list matches the patch.
  - The test counts add up: 14 cases in Application.Tests, and 36 = 9 + 8 + 15 + 4 browser cases.
  - The grep in Validation finds nothing.
  - The three fixture files that the BrowserTests project links exist on disk.

## Required changes

**R1.** Add a row to "What earlier plans ask of this part" for the repeated-state-set question: the 7a plan's
fourth input to 7c (:69-71; H51(4), :942-944; DBR-7). Then do one of these:
- (a) Settle it in this PR. Either add a live test that sends a second ConnectCircuit, and a second
  ResumeCircuit, on one connection and asserts whether the provider's state is set again
  (`WatchedCircuit.States`), or record a reading of ComponentHub.cs and CircuitRegistry.cs at the shipped
  ASP.NET Core version.
- (b) Say that 7b2 does not settle it, and why. Hand it to 7c by name in the plan and in the roadmap's
  limiter row (:233), so that 7c's plan does not take it as answered.

**R2.** Correct row :61 so that it says what the 7b1 plan (:188-192) and the 7b1b plan (:141-142) give to
browser tests from 7b2 on. Add the grid check from the 7b1 split row (:68; identity note :24).
- For each item, say where it is met: a named browser test, the human's look (plan:356-358), a later part,
  or nowhere because it is dropped.
- List every move or drop among the differences (plan:66-71).
- Name what checks each of these:
  - JavaScript off (Decision 10; ADR 0010:79-80);
  - axe on every state;
  - contrast and the focus ring as rendered;
  - the skip link by keyboard, the focus after it, and the focus on the heading after a navigation;
  - the header's items from 768 px;
  - the reconnect dialog;
  - the error bar (Decision 2);
  - a phone held sideways.

**R3.** Give NoAccess's signed-in branch (patch:2499-2504) a named test. One way is to render NoAccess with
`IsSignedIn` true, as `ShelfLabelTests` renders a component; another is the reconnect path in F3, if it can
be reached. Otherwise, add the branch to "Three branches have no test of their own" (plan:220-227), with the
reason it cannot be reached. Make roadmap:228 say which branch the live tests read.

**R4.** Say in the plan when the records at roadmap:199-200, roadmap:228 and ADR 0010:111-113 become true,
and on what evidence. Choose one:
- (a) Mark them pending in this commit. Record the outcome in a documents commit after the code commit's own
  `dotnet test` output and before the whole-branch code review. CLAUDE.md lets documents land before step 1.
- (b) Keep them as written, by the human's decision. Then say in "Pipeline and order" that they go back to
  open if the tester's run at the head does not show all five live tests passing.

In either case, add the 7a condition "No deploy gate loosened" (:1485) to the table, with how 7b2 meets it.
The ADR's sentence is the human's to change.
