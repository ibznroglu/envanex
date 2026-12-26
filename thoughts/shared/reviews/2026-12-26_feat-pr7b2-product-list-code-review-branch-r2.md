Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..c0c15c1af4299c2de0b83fed93ae709ce3b101b9
Head: c0c15c1af4299c2de0b83fed93ae709ce3b101b9

This is the second review (r2) of `feat/pr7b2-product-list`, against `thoughts/shared/plans/2026-12-25_pr7b2-product-list.md`.

## What this review rests on

**What I read for it.**
- Every hunk of `TestResults/7b2-v4.patch`:
  - the code (src from line 8, tests from line 610);
  - the plan, ADR 0010, the identity note and the roadmap (from line 1167).
- Each touched file at head.
- The unchanged files that the changed lines depend on: `ReconnectModal.razor` and its `.js`, `App.razor`, `MessageLayout.razor`, `NoAccess.razor`, `ProductSearch.razor`, `LatestCall.cs`, `AddressedDataGrid.cs`, `ProductFacts.razor`, `data-grid.css`, `app.css` (the tokens and `h1:focus-visible`), `Currency.cs`, `UnitOfMeasure.cs`, `Site.cs`, `Line.cs`, `Visit.cs` and `ProductListPage.cs`.

**What rests on the first review.** That review is `2026-12-26_feat-pr7b2-product-list-code-review-branch.md`, which covered the whole branch at `124b460`. I did not read or judge the following again:
- Everything outside the patch:
  - the queries, the seeder and the schema;
  - `ProductListNavigation` and `SessionVerdictService`;
  - the layouts and stylesheets, apart from the changed rules;
  - the fixtures, apart from `BrowserFixture`'s browser arguments and `WatchedDatabase`'s hold.
- Its findings 11, 13, 14, 16 and 17. The plan's Code review response (plan:502-510) leaves them as they were or moves them to 7b3, and they stand as that review put them.

**What the caller reports.** These are the caller's, not evidence of mine:
- the build without warnings and the format check;
- the 155, 183, 815 and 72 passed tests on this code;
- the author's trials.

I ran nothing. Any claim below about a browser, Radzen, SqlClient or the framework at runtime is UNVERIFIED, unless a passing test is named for it.

## Findings

### Q1. The first review's four required changes

1. **Skip link: met.**
   - `src/Envanex.Web/Components/Layout/MainLayout.razor:64` drops the fragment of `Navigation.Uri` before it adds `#main-content`.
   - The first HTML's address never carries a fragment. So the first HTML and the circuit now render one `href`, and the link's key in `byName` is the same in both. The comment at :61-63 is true.
   - `tests/Envanex.BrowserTests/AccessibilityTests.cs:112-133` opens `/?page=2#main-content`, checks the `href`, and follows the link twice. With the doubled fragment the target would not exist, `main` would not take the focus, and the test would fail.
   - The test reaches the link with `FocusAsync` (:125-126), not Tab. That is the stated deviation, and its reason holds. The Tab stop itself is still covered at :89-110.
2. **The pages against the identity note: met.**
   - `ProductList.razor.css:131-139` gives a row the muted grey under the pointer and the brand yellow while it is pressed, at every width.
   - The wide block has no hover of its own any more. Its highlight rule comes later, so a selected row stays yellow under the pointer.
   - The note (`thoughts/shared/notes/2026-12-25_visual-identity.md:44`, `:51`, `:63-66`) and Decision 8 (plan:135-142) now say what the stylesheets do:
     - the focus ring inside a row and inside a grid heading;
     - the ring of the whole grid at its edge;
     - the secondary grey of an inactive row;
     - the solid triangle.
   - A pressed row keeps its own text colours. I computed their contrast on #FFD100 from `app.css:98-113`:
     - the secondary grey (inactive rows and the unit column): 4.57:1;
     - the danger red of "Pasif" (`ProductList.razor.css:105-107`): 5.23:1.

     So AA holds, narrowly for the grey. Whether the result matches the drawing is for the human to judge.
3. **The click on the selected row: met.**
   - The guard is gone, and `ProductList.razor:70` binds `_selection` directly.
   - `ProductListTests.cs:64-82` clicks the selected row again and presses Enter. After an ArrowDown, so once both events have reached the server, it asserts that row 2 is still `aria-selected` and that the panel has not changed.
   - If the grid dropped its selection when the row was chosen a second time, :79-80 would fail.
   - The plan's reason (plan:492: `RadzenDataGrid.OnRowSelect` returns early at 11.2.8) is UNVERIFIED by me. I cannot read Radzen's source, so the test is the evidence.
4. **A bug in an abandoned call: met.**
   - `UseCaseInvoker.cs:100-107` attaches `LogABugIn` whenever either token has fired. It does so before it rethrows the caller's cancellation or returns Unavailable.
   - :137-148 logs event 3304 for a fault that is not a `DbException`. `OnlyOnFaulted` leaves a cancellation out.
   - These now say the same: the remarks (:27-31), Decision 2 (plan:96-101), and ADR 0010 (:53-56 and :108-111).
   - The tests:
     - `UseCaseInvokerTests.cs:218-227`: a bug that the caller gets is not also logged;
     - :230-259: both ways of giving up, with a control at :253;
     - :262-277: a bug that comes together with the caller's cancellation.

### Q2. The changed code

**UseCaseInvoker** (`src/Envanex.Web/UseCases/UseCaseInvoker.cs:96-148`): correct. I traced each path.
- **A bug, with neither token fired.** It is rethrown at :116 and not logged by the invoker. The circuit ends and Blazor logs it. It is told once.
- **A bug after either token fired, or at the same moment.** Event 3304 is logged once. The caller gets its cancellation or Unavailable, never the bug.
- **Nothing is lost.**
  - A call that is still running when it is given up carries the continuation, and the continuation logs whenever the call faults.
  - A call that has already faulted runs the continuation at once, because of `ExecuteSynchronously` with an antecedent that is already complete.
- **A stopped query is not taken for a bug.**
  - A cancelled async method ends Canceled, which `OnlyOnFaulted` skips.
  - A `DbException` anywhere in the inner chain is skipped at :141.
- **O1 (observation) at :98-107 and :141.** Two residuals remain, both stated in the plan or left by design:
  - A database fault that comes after the caller gave up is in no log. Plan:99-101 says so, and the deadline's 3302 is still logged.
  - A pool timeout in a call that was given up is logged as "ended in a bug", because SqlClient raises `InvalidOperationException`, not a `DbException`.
    - This is the first review's finding 14, which plan:507-508 leaves as it is.
    - The plan's sentence "the fault is in the log, whether the deadline or the pool gives up first" holds either way.
    - Whether SqlClient's wait for the pool listens to the token is UNVERIFIED. If it does, only 3302 tells.

**`app.js` followThePages, with PageHeading, Routes, ProductDetail and ProductList** (`src/Envanex.Web/wwwroot/app.js:102-142`): correct for every case that the plan names. I traced each one.
- **A navigation.** The old page's controls go, the focus is on body, and the new heading takes it.
- **A failed product read** (`ProductDetail.razor:23-29`). The "Ürün" heading comes where there was no heading, with the focus on body.
- **Another try.**
  - On the list, `ProductList.razor:40` keys the heading on `_tries` (`@key="_tries"`), which `TryAgainAsync` changes (:218-225).
  - On the product page, `LoadAsync` (:72-75) empties both branches, so the next heading is a new element.
- **The way back from a product.** First the heading takes the focus. Then the row takes it, if the focus is still where app.js put it. At 75em and up the row's link is hidden, `focus()` does nothing, and the heading keeps the focus.
- **The end of a session.** NoAccess replaces the layout, and the focus is on body or inside the dialog.
- **A late page whose reader has moved the focus.** `last` is not taken from a page that had no heading (:117).

`Routes.razor:19-22` no longer renders FocusOnNavigate in the circuit. So on the circuit's first page only app.js can move the focus, and `ConnectionTests.cs:81-106` holds it to leave the reader alone.

- **O2 (observation, UNVERIFIED) at app.js:115-138, with `ReconnectModal.razor.js:13-15`.** Behind the open dialog of a lost connection, the end of a session and the way back are right. In both the old page had a heading. So either `last` is the element that the dialog holds, or `close()` gives the focus back to the heading. `LiveCircuitTests.cs:145-147` and `:177-180` cover this. One case is not right:
  - A product page that is still loading when the connection goes has no heading. When its heading arrives while the dialog is open, `last` stays body.
  - When the dialog closes, there was no focused element to give the focus back to. `document.activeElement` is then likely still inside the closed dialog, which is neither body nor `last`. The heading does not take the focus, and the browser's focus fixup later puts it on body.
  - This depends on three things:
    - `showModal` having moved the focus into the dialog;
    - the server resending the late render batch before the dialog closes;
    - the fixup coming after the observer's microtask.
  - It is not a regression: the inner FocusOnNavigate that this patch removed could not reach an inert heading either.
  - To settle it, write a browser test. Hold the product read, call `Line.Drop()`, release while the dialog is open, and expect the heading to be focused once the dialog is hidden.
  - If the case is real, one fix is to count an `activeElement` inside a `dialog:not([open])` as nobody's.
- **O3 (observation) at app.js:115-120 and :132-137.** The rule cannot tell a reader who stays in a control that outlives the page from one who goes on typing there.
  - An example: the reader is in the bar's search at 75em and up, goes back or forward in the browser to a product page, and types while it loads. `last` is the search, and the late heading takes the focus.
  - The path is narrow, and the typed text stays in the field.
  - The comment at :103-104 ("a reader who has put it somewhere since") is exact. Plan:158-159 ("a reader who has gone on in the meantime") reads wider than the code. "Who has moved the focus" would be exact.
- **O4 (observation) at `ProductList.razor:44-50` and :243-253.** On the list, a failed read can start from a click in the grid, on a pager button or a column heading.
  - The failure removes the grid, and the focused control with it. The heading is unchanged, so app.js has nothing to do, and the focus falls to body.
  - The alert is still announced.
  - The same happens after "Bütün ürünleri göster" (:57): its link goes once rows come.
  - This has not changed since `124b460`, and it is not among the first review's findings.
  - Plan:276 names `List_WhenTheDatabaseGoesDown_ShouldSaySoAndTryAgain` for "the focus on the heading when a read has failed". That test checks the focus only after the retry (`ProductListTests.cs:283`). For the failure itself, only the product page is tested (:320).
  - Either let plan:276 say so, or move the focus on a failure too and assert it near :275.
  - If the focus is moved, move it only when it is on body. Otherwise a new heading would take the focus from a reader whose search failed while they were typing in it.

**`app.js` byName** (:68-87): correct.
- **One control cannot have two names.** Each map holds each element once.
- **Two of the site's controls cannot share a name.**
  - Each radio has its own value.
  - The search and each select have their own `name` (`ProductFilters.razor`).
  - Links differ by `href`.
  - Every other control differs by its class and its number among its like.
- **What the takeover could tell the circuit wrongly.**
  - A wrong delivery needs a control that only one of the two renders has, and that matches a site control in tag, type, name or class, value and `href`. Only an injected copy of a site control is like that.
  - Then a later control of the same kind would receive its partner's text (an `input` event), its click or its focus.
  - A control whose key differs between the two renders has no partner. Its change is dropped, not delivered to the wrong control.
- `ConnectionTests.cs:24-58` protects the rule. Its init script inserts the button while the page is still being parsed, so before app.js reads `first`. Pairing by position would hand "Aktif" to "Pasif".

**ProductFilters, ProductListAddress, the range and the row's colours**: correct.
- `ProductListAddress.cs:88` capitalises a unit as the domain does (`ToUpperInvariant`). It drops a unit longer than `UnitOfMeasure.CodeMaxLength`.
- `ProductFilters.razor:94-112` offers the asked unit or currency when the choices lack it, so the select says what the list shows.
- The range (`ProductList.razor:161-174`) counts from `_shownPage`, which only `Show` sets (:268-271). It is right in three cases:
  - while the next page is on its way;
  - after the jump past the last page (:255-262);
  - on the first render, where `Show` runs before the first `await` (:202-205).
- The colours: see Q1.2.

**The tests.** Each new or changed test would fail if the behaviour in its name broke:
- `AccessibilityTests` :112-133.
- `ConnectionTests`:
  - :24-58;
  - :62-77: with `[tabindex]` dropped from `stops`, `main` would have no partner;
  - :81-106: focusing unconditionally, or taking `last` from a page without a heading, would take the search's focus.
- `LiveCircuitTests` :180 and :306.
- `ProductListTests`:
  - :64-82;
  - :85-100: a range taken from `_address.Page` fails while the read is held;
  - :283: without `@key="_tries"` the focus stays on body;
  - :320 and :326;
  - :341-355;
  - :362-387.
- The new cases in `ProductListAddressTests` and `ProductPagesTests`.
- `UseCaseInvokerTests` :218-277.

None of them should fail on a slow machine without a fault in the code:
- Each hold ends at `Dispose`.
- Every wait is a Playwright assertion that retries, `Eventually` or `WaitForAsync`.
- `ReadAsync_WhenABugComesWithTheCallersCancellation_ShouldLogIt` asserts without waiting, and that is deterministic:
  - the use case faults before `ReadAsync` attaches the continuation;
  - `WaitAsync` returns the task, which is already complete;
  - `ExecuteSynchronously` then runs the continuation inline.
- A hold longer than the invoker's 15 s deadline would turn a held read into "unavailable", but no test holds that long.

`BrowserFixture.cs:179-186` passes `MAP * ~NOTFOUND , EXCLUDE 127.0.0.1`. That leaves the site (`Site.cs:45`, 127.0.0.1) and the `Line` (loopback) reachable, and nothing else. How Edge and Chrome apply the flag is UNVERIFIED, and the passing runs are the evidence.

- **O5 (observation, UNVERIFIED) at `LiveCircuitTests.cs:145-147`.** The focus check after the drop rests on the browser, not on app.js: on `close()`, the browser gives the focus back to the heading, as the HTML spec says. Settle it with `dotnet test tests/Envanex.BrowserTests --filter LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`.
- **O6 (observation).** No test pages or sorts in place at 75em and up and then checks the panel. The removed guard covered only a second click, so this matters only if Radzen ever raises an empty `ValueChanged` there.

### Q3. Comments and documents

These are true of the code:
- **The changed comments**:
  - `UseCaseInvoker.cs`, `app.js`, `Routes.razor`, `ProductDetail.razor`, `MainLayout.razor` and the tests;
  - `PageHeading.razor`, apart from O7;
  - `ProductList.razor` at :122, :218-219, :273-275 and :287;
  - `ProductListAddress.cs:52`.
- **Decision 2** (plan:93-102).
- **Decision 8** (:129-142).
- **Decision 10** (:147-159), apart from O3 and O8.
- **Decision 12** (:163-166). It counts five things: the takeover, the focus, the copy, and two keyboard repairs. app.js holds exactly those.
- **Decision 14** (:172-179).
- **The Code review response** (:483-510). Its Radzen sentence is UNVERIFIED (Q1.3).
- **ADR 0010** at :53-56 and :108-111.
- **The identity note** at :44, :51 and :63-66.
- **The roadmap row** at :213.
- **The plan's test counts**, which add up: 129 = 122 + 7, 67 that start no host, 72 = 66 + 6, and 815 = 808 + 7.

- **O7 (observation, UNVERIFIED) at `PageHeading.razor:4-5`, `Routes.razor:19-22` and plan:159.** They say that on the static pages FocusOnNavigate gives the heading the focus.
  - Every way into and out of the four static pages is a full load (`[ExcludeFromInteractiveRouting]`, Decision 11).
  - In static rendering the component gets no `OnAfterRender`. Whether it moves the focus there at all depends on blazor.web.js, which I cannot read.
  - No test checks the focus on a static page.
  - To settle it, read `FocusOnNavigate.cs` at the .NET 10 tag for a static-rendering path. Or write a browser test that opens `/sign-out` from the circuit and expects its h1 to be focused.
  - If the component does nothing there, the clause is false and should go.
- **O8 (observation) at plan:154-155: "and not by its place".** The key does end in a number among controls of the same kind (app.js:79-83). Radzen's pager buttons, for one, are known by their place among their like. app.js:68-70 says this exactly; "not by its place among all of them" would match it.

## Required changes

None. The changed code has no bug, security or accessibility fault, unmet plan requirement, test that protects nothing, or statement that I could show to be false. O1 to O8 are observations. O2 and O7 are UNVERIFIED, and each names the test or source that settles it. If O7 turns out to be false, its clause should be removed. O3, O4 and O8 are small corrections to the wording of the plan.
