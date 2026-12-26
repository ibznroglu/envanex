Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..124b460a5a7dc164cae184df9929c2172722dc17
Head: 124b460a5a7dc164cae184df9929c2172722dc17

## Findings

What I read: the plan, the plan review, the identity note, ADR 0010, the roadmap rows that the branch changes,
the CLAUDE.md diff, every changed file under `src/`, the test files cited below, and Parts 1, 3, 4 and 5 of
`TestResults/7b2-v3.patch`. I built nothing and ran nothing. Any runtime claim below that does not come from
reading the code is marked UNVERIFIED. The clean build, the format check and the 155/183/808/66 passing tests
are the caller's report, not my evidence.

### R1 to R4 of the plan review

- **R1, the repeated state set: met, by option (a).** plan:62 records the reading of ComponentHub.cs:221-249,
  :297-305, :90-98 and CircuitRegistry.cs:231-241 at v10.0.16. plan:441 is the answer. docs/roadmap.md:233 hands
  the repeated `ConnectCircuit` reads to 7c, before the first deploy. UNVERIFIED: the source reading itself, and
  the phrase "the version that ships". global.json:3-4 (SDK 10.0.400, `rollForward: latestFeature`) and
  .github/workflows/ci.yml:17 (`10.0.x`) let the runtime float. To settle it, run `dotnet --list-runtimes` on CI
  and on the deploy target, and read ComponentHub.cs at the tag that resolves there. This does not block the
  merge: either way the row hands the consequence to 7c.
- **R2, the browser checks of 7b1 and 7b1b: met.** plan:66 lists what those plans asked for, and plan:240-264
  names a test for each. The one check that was dropped, the frozen Code column, is recorded at plan:75-76. Each
  named test exists:
  - SignInTests: the sign-in flow, and JavaScript off.
  - AccessibilityTests.cs:22-39: axe, contrast included.
  - AccessibilityTests.cs:43-85: the ring at every stop.
  - AccessibilityTests.cs:89-110: the skip link, and the focus after it.
  - PageLayoutTests: sideways scrolling, room for the bar, a phone held sideways.
  - ProductListTests.cs:169-184 and :288-312: the focus after a navigation, late data included.
  - ConnectionTests.cs:53-72: the reconnect dialog.
  - ConnectionTests.cs:76-94: the error bar.
- **R3, NoAccess for a signed-in user: met.** LiveCircuitTests.cs:159-187 reaches "Yetkiniz yok" in a live
  circuit, checks that the rows are gone, runs axe and follows the link to /sign-out. See also plan:443 and
  roadmap:228.
- **R4, outcomes recorded before they exist: met.** plan:63 adds the deploy-gate row, plan:417-421 orders the
  outcome rows after the test run of the code commit, and plan:444 is the answer. At the head, roadmap:199, :200
  and :228 and ADR 0010:112-114 state the live outcome. They come in docs commit 124b460, after code commit
  5fa9f5f. That commit order comes from the caller's list and is UNVERIFIED by me (`git log --oneline
  493f2c4..124b460`). The tree hashes at plan:206-207 are also UNVERIFIED (`git rev-parse 124b460:src
  124b460:tests`). That the runs passed is the caller's report; the tester's run on this head settles it.

### Sound, by reading

- LatestCall.cs:33-54. An answer is handed back only while its call is still the newest (:42). A call that was
  superseded or disposed ends in null (:44-47). An older answer cannot be shown.
- UseCaseInvoker.cs:
  - :72-80 asks the provider on every call, and refuses before any scope or query starts.
  - :84-85 keeps the deadline and the caller's token apart.
  - :145-151 gives each call its own scope, which the call disposes itself.
  - :99-117 checks the caller's token, then the deadline, then a database fault, then rethrows. That is the right
    order for SqlClient, which reports a cancelled command as a SqlException.
- Who may see a page:
  - ComponentRulesTests (patch 7230-7263) pins exactly four static pages. It requires a named policy and no
    `AllowAnonymous` on every other page, and it checks the allowlist of injected types.
  - Routes.razor:12-16 renders `NotAuthorized` in MessageLayout, so the bar, the search and the email go with the
    page.
  - I found no way for a user without CanRead to reach data, beyond the revalidation bound that ADR 0009 and
    roadmap:200 accept.
- EnvanexAuthenticationEvents.cs:68-74 and :109-117. The ended-session notice is added only to a redirect to the
  login page, and only when that request carried the session cookie. It tells the requester nothing they do not
  already know.
- The query and the repository:
  - GetProductListQueryHandler.cs:25-41 refuses a page outside the bounds and an unknown currency. A search longer
    than any name gets an empty answer without a database call.
  - ProductReadRepository.cs:99-100 ends every order on the unique code.
  - ProductPageTests.cs:81-96 runs `%`, `_` and `[a-z]` against SQL Server, and :128-156 pages through products
    with equal names.
- ProductListNavigation.cs:100-111 and :115-148, with ProductSearch.razor:65-94:
  - Each step starts from the last address asked for.
  - Typing is one step for the back button.
  - Enter replaces a pending rest.
  - ProductListTests.cs:111-225 would fail if any of this broke.

### Findings (file:line, issue, severity)

1. **src/Envanex.Web/Components/Layout/MainLayout.razor:63. The skip link breaks when the address has a fragment.
   Accessibility fault, medium. Required change 1.**
   - The href is built from `Navigation.Uri`, fragment included.
   - In the circuit the address can carry `#main-content`. The skip link adds it itself, because `target="_top"`
     makes the jump a browser fragment navigation. A reload of that address, or the back button to it, then
     starts or reports the circuit at an address with the fragment.
   - The href then becomes `./?page=2#main-content#main-content`. That fragment names no element, so the link
     moves neither the scroll nor the focus (WCAG 2.2, 2.4.1).
   - The doubled fragment follows from the code. That the circuit's `Navigation.Uri` carries the browser's
     fragment is UNVERIFIED (NavigationManager starts from `location.href`).
   - AccessibilityTests.cs:89-110 uses the link once, from an address without a fragment, so it cannot catch this.
   - The comment at :61-62 ("whatever it holds") is false for such an address.
2. **src/Envanex.Web/Components/Pages/ProductList.razor.css:131-136. Below 75em, a row under the pointer turns
   yellow. Departure from the note, low. Required change 2.**
   - The identity note gives yellow to "a selected row" (note:44) and grey #ECEFF1 to "a row under the pointer"
     (note:46).
   - Neither plan Decision 8 (plan:126-130) nor the list "Four things differ" (plan:72-79) mentions it, so the
     plan's list of departures is false.
3. **ProductList.razor.css:84-91 and src/Envanex.Web/wwwroot/data-grid.css:88-101. The focus ring on rows is
   inset. Departure from the note, low. Required change 2.**
   - The ring on a row link, a grid row and a heading has offset -3px, and the grid itself has offset 0.
   - The note says 3 px black, 2 px away (note:51), as app.css:195-198 does everywhere else.
   - An inset ring is the practical choice for a whole row, but no document records the departure.
4. **src/Envanex.Web/Components/Pages/ProductList.razor:287-294. A second click on the selected row likely clears
   the grid's mark but not the panel. Medium. Required change 3.**
   - A click, or Enter, on the selected row: the grid clears its selection and reports an empty one.
   - The guard keeps `_selection` as the same list instance, so the grid's `Value` parameter does not change.
   - Radzen re-reads `Value` only when it changes. The grid then likely shows no selected row (no yellow, and
     `aria-selected="false"` on every row), while the panel (`aria-label="Seçili ürün"`, :103-110) still shows
     the product. UNVERIFIED: this depends on Radzen 11.2.8 internals.
   - No test covers the guard. ProductListTests.cs:46-50 clicks a row that is not selected.
   - So this is both a panel that disagrees with the grid and a component behaviour with no test.
5. **src/Envanex.Web/UseCases/UseCaseInvoker.cs:97-101 and :136-143. A bug in a call that nobody waits for any
   more is dropped without a trace. False statement, low. Required change 4.**
   - A call whose caller stopped waiting (a newer question, or the component's end) runs on. If it then throws a
     bug, the bug is marked observed and dropped: nothing logs it, and the circuit does not end.
   - A bug that arrives together with the caller's cancellation becomes the caller's OperationCanceledException
     at :101, and LatestCall turns that into null.
   - These places say that every other exception is not caught and ends the circuit: ADR 0010:53-55, plan
     Decision 2 (plan:96-97) and UseCaseInvoker.cs:28-29.
   - ADR 0010:107-108 names only the deadline as a case whose fault is not reported.
   - The bugs that would hide this way are those that come with overlapping calls, which is the case LatestCall
     exists for.
6. **src/Envanex.Web/wwwroot/app.js:16-17 and :43-61. The takeover pairs controls by position. Observation,
   medium.**
   - It pairs the two lists of controls by index and checks only the tag (:46).
   - If another program's control sits inside `.shell` in one list and not in the other, every later pair shifts.
     A checked "Aktif" is then repeated as a click on "Pasif": the takeover tells the circuit something the reader
     did not do.
   - The claim at :16 (and plan:142) that such software adds its controls outside the shell is UNVERIFIED.
     ConnectionTests.cs:37-38 injects at the start of `body` only.
   - With the site's own markup I found no state in which the two lists differ before the filters.
   - Pairing by tag, type, name and value, or by id, would close it.
7. **app.js:20-32 and :55-60. Some of what a reader did before the circuit stood is not carried over.
   Observation, low.**
   - The focus is carried over only to an element in the list. If the skip link was used before the circuit
     stood, the focus is on `main#main-content` (tabindex -1). That element is not in the list, so the focus
     falls to `body`.
   - A radio or select changed before app.js ran is not carried over. Only the search field has the
     `defaultValue` check (:51).
8. **src/Envanex.Web/Components/Pages/ProductDetail.razor:39-43 and :82. Focus on a product page that is read in
   the circuit. Observation, low.**
   - Suppose a product page is the circuit's first page and its first HTML could not read the product. When the
     circuit's read succeeds, the page focuses its h1 on the circuit's first page. That goes against plan:143-144,
     and can take the focus from a reader who is typing in the search by then.
   - A read that fails in the circuit shows the "Ürün" h1 without moving the focus to it.
9. **src/Envanex.Web/Components/Routes.razor:17-20 with src/Envanex.Web/Components/Layout/NoAccess.razor:6-17.
   The focus falls to `body` in two places. Observation, low.**
   - When a session ends, NoAccess takes the page's place without a change of page type. No FocusOnNavigate fires,
     so the focus falls to `body`; `role="alert"` still announces the sentence.
   - At ProductList.razor:44-49, the "Yeniden dene" button is removed when the retry succeeds, and the focus falls
     to `body` there too.
10. **ProductList.razor:157-170 with :67-68. While a new page loads, the pager and the range already name the new
    page over the old rows. Observation, low.**
11. **ProductList.razor:308 with src/Envanex.Web/Components/Products/ProductListAddress.cs:91-93. Pages above 501.
    Observation, low.**
    - Above 10,020 products the pager offers pages above 501.
    - GoToPage asks for `page=502`, the address reads it back as 501, and the browser keeps showing `page=502`.
    - This needs 7b3's volume.
12. **src/Envanex.Web/Components/Products/ProductFilters.razor:32-53. A select can disagree with the list.
    Observation, low.** When the address names a unit or currency that is not among the choices, the list is
    filtered while the select shows "Bütün birimler" or "Bütün paralar". Examples: `?unit=XYZ`; `?unit=mt` against
    a case-insensitive collation; choices that failed to load.
13. **src/Envanex.Application/Products/Queries/GetProductListQueryHandler.cs:25-41. No check for an undefined
    `ProductSortField`. Observation, low.** ProductReadRepository.cs:95 then throws instead of the handler
    returning a failure. Only typed callers exist today; no controller uses the query.
14. **UseCaseInvoker.cs:123-134. A pool timeout ends the circuit. Observation, low.** SqlClient's pool timeout is
    an InvalidOperationException with no DbException inside, so it ends the circuit as a bug rather than coming
    back as "unavailable" (UNVERIFIED).
15. **ProductList.razor.css:122-129 and data-grid.css:74-86. Two smaller departures from the note. Observation,
    low.**
    - An inactive row is also greyed, beyond "marked by the word Pasif" (note:63-64).
    - The sort marks are solid triangles, while the note's icons are drawn with lines (note:54).
    - Both may be what the owner wants. Recording them with item 2 would make the list complete.
16. **tests/Envanex.BrowserTests/ProductListTests.cs:64-86. The request count stops at NetworkIdle. Observation,
    low.** A request made after that point is not counted, so the bound protects only what happens before the
    network goes idle.
17. **tests/Envanex.BrowserTests/LiveCircuitTests.cs:288-300. The check `At <= due + Deadline` has 2 s of slack.
    Observation, low.** It can fail on a machine whose timers fire more than 2 s late, with no fault in the code.
    The author's runs with the processor overloaded passed.
18. **ProductListAddress.cs:112-113. The claim "As [SupplyParameterFromQuery] does it when an address says
    something twice" is UNVERIFIED. Observation, low.**
    - Microsoft Learn says only that the parameter names are case-insensitive.
    - ProductListAddressTests covers FromUri, not the page's side.
    - A ProductPagesTests case that loads `/?status=active&status=inactive` and compares the list with the address
      would settle it.

## Required changes

1. **MainLayout.razor:63. Build the skip link from the address without its fragment.**
   - Cut `Navigation.ToBaseRelativePath(Navigation.Uri)` at its first `#` before appending `#main-content`.
   - Correct the comment at :61-62.
   - Add a browser test to AccessibilityTests:
     - Open `/?page=2#main-content` (or reload after using the link) and wait for the circuit.
     - Expect the link's href to be `./?page=2#main-content`.
     - Press Tab, then Enter, and expect `main` to have the focus.
     - Use the link a second time in the same test.
   - The test settles finding 1's UNVERIFIED premise, and the cut is right either way.
2. **ProductList.razor.css:131-136 and :84-91, and data-grid.css:88-101. Make the pages and the note agree.**
   - Either follow the note: grey under the pointer, and the ring 2 px away.
   - Or record each departure where the plan records the others (Decision 8 at plan:126-130, or the list at
     plan:72-79), and in the identity note for the owner.
   - Which way is the owner's choice. That the records say what the pages do is required. Finding 15 can go into
     the same record.
3. **ProductList.razor:287-294. Test the click on the selected row.**
   - Add a browser test: on a wide window, click the row that is already selected, and press Enter on it.
   - Expect it still to be highlighted with `aria-selected="true"`, and the panel's code to be unchanged.
   - If the test fails, give the grid a new list holding the same product, so that it marks the row again. For
     example, set `_selection = [.. _selection]` in the branch that ignores the empty selection.
4. **UseCaseInvoker.cs:136-143. Make the code and the records agree on a bug in a call that nobody waits for any
   more.** The records are ADR 0010:53-55 and :107-108, plan:96-97, and UseCaseInvoker.cs:28-29. Either:
   - Log the bug in ObserveFault, as an Error event that leaves out cancellation and database faults.
   - Or say in each of these places that the fault of a call given up by its caller is dropped unreported, not
     only that of a call given up at its deadline. The ADR's text is the human's to write.
