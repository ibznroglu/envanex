# Plan: PR 7b2, the product list

**Branch:** `feat/pr7b2-product-list`, from `main` at `493f2c4`

**Inputs:**

- `thoughts/shared/notes/2026-12-25_visual-identity.md` ("the identity note"), section The product page:
  the look, decided by the project owner
- `thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md` ("the 7a plan"), sections Slicing
  rationale and Conditions carried from review: what 7a leaves to the first interactive component
- `thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md` ("the 7b1 plan"), sections How 7b
  is split and What checks the pages
- `thoughts/shared/plans/2026-12-25_pr7b1b-visual-identity.md` ("the 7b1b plan"), section What checks the pages
- `thoughts/shared/notes/2026-11-07_pr7-visual-design-decisions.md` ("the visual note"), section Application
  acceptance checks
- `thoughts/shared/research/2026-11-05_pr7-ui-and-data-architecture.md` ("R3"), questions 1 to 21
- `docs/adr/0010-interactive-pages-and-the-call-from-a-circuit.md`, a draft that comes with this plan. It
  is the owner's to change and to adopt

## Goal

- A signed-in user sees the products: a list that is searched, narrowed down, sorted and paged on the
  server, and a page for each product. It is the first page of the app that runs in a circuit.
- Every call from a circuit goes one way, through `UseCaseInvoker`. It asks who the user is now and
  whether they may read, runs the use case in a dependency scope of its own, and gives up after 15 seconds.
- A session that ends while a page is open ends on the page too: the products go, and a message stands in
  their place. The login page then says why it comes.
- A browser test project holds real circuits in a real browser. With its five live tests, the circuit
  half of the session blocker and the demo disable's live case close.
- `GET /` keeps its rule, `CanRead`. The new route `/products/{id}` has the same one. No other route and no
  permission changes.

## Non-goals

- Changing a product, a unit or a stock level.
- Turkish collation, indexes for the sorted and searched columns, the datasource's corrections, the unit
  endpoint's order and bound: 7b3.
- A page for the 403 body and for the 429 answer: 7b4.
- The one-click demo, its password, a content security policy: 7b5.
- The limiter, forwarded headers, the key ring, HTTPS: 7c.
- "Etiketi yazdır": in no plan (identity note).
- A menu: the app has one list. The first part with a second one brings it.

## Touches schema? (yes/no — db-reviewer required if yes)

No migration and no mapping. New queries and a seeder under `src/Envanex.Infrastructure/Persistence/`, so
the db-reviewer is required. See the section Queries.

## ADR needed? (title, or "no")

Yes: 0010, Interactive pages, and the call from a circuit.

## What earlier plans ask of this part

| Asked by | What | Met by |
|---|---|---|
| 7a plan, conditions | `CanRead` on every call, against the provider's current state and never a kept one | Decision 2. `UseCaseInvokerTests`: no role, after the session ends, signed in again. `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall` in a live circuit |
| 7a plan, conditions | Token and deadline are separate, each tested | `ReadAsync_WhenTheCallerCancels_ShouldStopTheUseCaseAndThrow`, `ReadAsync_PastTheDeadline_ShouldGiveUpOnAUseCaseThatDoesNotListen` |
| 7a plan, conditions | Results that come out of order | `LatestCall` and `LatestCallTests` |
| 7a plan, slicing | Five live circuit tests, by name | `LiveCircuitTests`, all five, under the same names |
| 7a plan, r11 R1 | Two unverified premises: the hub sets the state on a reconnect, and a signed-out circuit's dropped connection comes back to the same circuit | The reconnect half of `LiveCircuit_OnStartReconnectAndResume_…`, and the last step of `LiveCircuit_AfterADroppedTransport_…` |
| 7a plan, fourth input to 7c (H51 (4); the phase 3 db-review's DBR-7) | Whether the hub accepts a state set that is repeated on one connection | Settled by reading the source at v10.0.16, the version that ships. It does, for one of the two calls: `ConnectCircuit` (ComponentHub.cs:221-249) does not look whether its connection has a circuit already, and the registry hands out a circuit that is connected (CircuitRegistry.cs:231-241), so each repeated call sets the state again. `ResumeCircuit` (:297-305), as `StartCircuit` (:90-98), ends a connection that has a circuit. So a client can choose how often a session that is due for its check is read, and no HTTP limiter sees it. The roadmap's limiter row now hands that to 7c |
| 7a plan, conditions | No deploy gate loosened, #16 included | The rows of the two blockers that this part has a share in stay as they are on `main` until the live tests have passed on this branch (Pipeline and order, step 3). #16, the limiter and the demo's password are untouched |
| Roadmap, known gaps | `AuthorizeRouteView`'s `NotAuthorized` template | Decision 1 makes it live. The live tests read both of its texts |
| 7b1 plan, Decision 8 | The login page's notice that a session has ended | Decision 9 |
| 7b1 and 7b1b plans, What checks the pages | Browser tests from 7b2 on: the sign-in flow; the menu, which 7b1b has taken out since; the skip link by keyboard; the room for the bar's parts; the focus after the skip link and after a navigation; 320 px, text and zoom at 200 %, a phone held sideways; JavaScript off; axe on every state; contrast and focus ring as rendered; the reconnect dialog and the error bar | This plan's section What checks the pages names the test for each |
| 7b1 plan, split; visual note, acceptance checks | Two checks of the grid: the frozen Code column at 360 px, and the grid beside its drawing | The first is dropped, see below. For the second, Decision 8 lists the differences, and the human looks |
| 7b1 plan, split | The request count, an input to 7c's limiter | A first visit to the list makes 16 requests at most, the WebSocket among them (`FirstVisit_ShouldMakeSixteenRequestsAtMost`). After that, sorting, paging, filtering and opening a product make none, apart from the label's face, which a phone fetches with its first product. The limiter still allows 100 a minute for everybody (roadmap, known gaps) |
| R3, question 15 | Whether the grid reads through the DevExtreme datasource | It does not (Decision 6) |
| Identity note | Up to which length a label draws a barcode | 20 characters. A longer code's thinnest bar is under half a pixel on the narrowest label |

Four things differ from what is written elsewhere. This part's documents say so in their places:

- **No Radzen theme.** The roadmap and the identity note expected one (Decision 5).
- **No check of a frozen Code column.** The visual note asked for one at 360 px. A phone shows a list there and
  no table (identity note), so no column is frozen.
- **The sample catalogue comes here and not in 7b3** (Decision 7).
- **`LoadData` does not drive the paging.** CLAUDE.md named it. The paging is on the server all the same
  (Decision 4).

## Decisions

1. **Every page runs in the circuit, except four.** `App.razor` gives `Routes` and `HeadOutlet` the
   render mode InteractiveServer, with prerendering. `Login`, `SignOut`, `NotFound` and `Error` opt out with
   `[ExcludeFromInteractiveRouting]`: signing in and out answers a request with a cookie, and a page that
   says something went wrong must not need a connection to say it. The other way, one interactive component
   on a static page, would make a request for each step between the list and a product, lose the list's
   place each time, and leave `NotAuthorized` unreachable.
   Inside a circuit no endpoint answers, so the fallback policy does not stand behind a page that forgets
   its own. `ComponentRulesTests` demands a named policy from every page in the circuit.
   Blazor follows links by itself there. To a place on the same page it scrolls and leaves the focus behind, so
   the skip link names a target window, which leaves it to the browser.
2. **`UseCaseInvoker` is the one way from a component to a use case.** `ReadAsync` always checks `CanRead`.
   The policy is no parameter, so a query cannot run under a weaker one by mistake. It has five answers:
   succeeded, failed, signed out, forbidden, unavailable. A database fault and a passed deadline are
   "unavailable", because they are expected now and then and the page has a sentence for them. Any other
   exception is a bug and goes to the caller: the circuit ends and 7b1's error bar shows. The page has no
   `ErrorBoundary`, which would hide it.
   A call that was given up, at its deadline or by its caller, has no caller any more. It runs on to its end, and
   a bug in it goes into the log. What a query ends with because it was stopped does not: a cancellation, or a
   fault that the database reports.
   A write path comes with the first page that writes.
3. **The address is the list's state:** `search`, `status`, `unit`, `currency`, `sort` and `page`. A click
   changes the address, and the list reads what the address asks for. So a list can be reloaded, sent to
   someone and returned to, and the back button undoes one step at a time. A word that the address does not
   say right is taken as not said. `ProductListAddress` is the only place that reads and writes it, and
   `ProductListNavigation` the only one that changes it. The browser reports a new address a round trip after
   it was asked for, so a step goes on from the address that was asked for last: a filter that is chosen right
   after typing keeps the search.
4. **Radzen's grid without `LoadData`.** The grid raises that event whenever its parameters change, and does
   not say who changed them. A handler that navigated would answer the back button with a step forward; the
   author's trial ran into that. So the handler does nothing, and only the grid's `Sort` and `Page` events,
   which clicks raise, change the address. `AddressedDataGrid` adds the one thing that the grid lacks: a
   page number as a parameter.
5. **No Radzen theme.** The smallest is 759 KB of rules for every component there is, and it brings an icon
   font of 1 MB. All but a few lines would be overridden here. `wwwroot/data-grid.css`, under 6 KB, gives
   the grid's own class names the look of the identity note. A Radzen that renames a class would leave a
   part without a look, so `Grid_ShouldStillHaveTheClassesThatItsStylesName` compares the two.
6. **A typed query, not the DevExtreme datasource.** `GetProductListQuery` names its filters and its orders.
   The page bounds are the same numbers as the datasource's, 100 rows and 10,000 skipped, each defined where it
   is enforced. A request beyond them is refused and not clamped (ADR 0006). The code is the last key of every
   order, so no product is on two pages. The price order goes by currency first: 100 EUR and 9 TRY have no order
   between them that helps a reader.
   Skip/take paging stays, for a table of this size.
7. **The sample catalogue comes here,** 9 units and 69 products of a made-up supplier. The list cannot be
   looked at or tested without products, and no page can create one.
   `SampleCatalogue:Enabled` ships `false`. When it is on, each boot adds the units and products whose code
   is missing, in one transaction, and changes none that exists. Turning it off removes nothing.
8. **The page follows the drawing:** the search in the bar, the state, the unit and the currency as filters,
   the selected product's label beside the list. Three things are not in the drawing:
   - A phone has no headings to sort by, so it gets a list of orders beside the title.
   - Below 1200 px a row is a link to the product's page. Coming back puts the focus on that row.
   - Below 1200 px the demo's words and the email stand at the foot of the page.

   In four places the identity note said too little about the list, or the page went its own way. The note has them
   now:
   - A row is grey under the pointer, as the note says, at every width. While it is pressed it is yellow, which is
     the drawing's answer to a finger.
   - The focus ring of a row and of a heading lies inside its edges. Outside them it would be drawn over the rows
     next to it, and on a phone over the edge of the window. The ring round the whole grid touches it.
   - The row of an inactive product has the grey of secondary text beside the word "Pasif", as in the drawing.
   - The heading that sorts carries the logo's solid triangle, as in the drawing, and no icon drawn with a line.
9. **The end of a session.** In the circuit, the router puts `NoAccess` in the page's place: "Oturumunuz
   sona erdi" with a link to sign in, or "Yetkiniz yok" for a user whose state has no role. On a full load,
   the redirect to `/login` carries `notice=session-ended` when the request brought the session cookie. A
   first-time visitor brings none and reads nothing about sessions.
10. **The first HTML is the page.** The list is read while the HTML is made and travels to the circuit in it
    (`[PersistentState]`), so the database is asked once. Without JavaScript a reader can still sign in, read
    the first page, search, open a product from a narrow window and sign out. The filters, the sorting and the
    pager need the circuit.
    When the circuit stands, Blazor puts elements of its own in the place of the first HTML. In the author's
    trial, on a line of 200 ms there and back, that was 1.7 s after the page showed, and a code that was typed by
    then was gone. So `app.js` carries over what a reader has done: the focus, the text in the search field and a
    chosen filter. It knows a control again by what it is, its kind and its name or address, and by its number among
    its like. A number among all of them would not do, because an extension of the browser may have put a button of
    its own between two of them.
    From the circuit's first page on, the focus follows the pages: to the heading of a new page or of what comes
    in a page's place, and on the way back from a product to its row. `app.js` sees to it, because only the browser
    knows where the reader is. A page whose data is late leaves the focus to a reader who has moved it in the
    meantime. The static pages keep `FocusOnNavigate`, which would also move the focus on a circuit's first page.
11. **The four static pages lead on by a full load** (`data-enhance-nav="false"`). Blazor would patch the next
    page into this one, and a script that arrives in a patch does not run: Radzen's would be missing, and the
    circuit would end.
12. **Five things in `wwwroot/app.js`,** each because the server cannot do it: the takeover and the focus of
    Decision 10; copying a code, which a browser allows only while it handles the click; and two repairs for the
    keyboard. Radzen's grid holds back the first Tab after an arrow key, and the browser does not scroll along
    with a row that the arrow keys mark.
13. **Sofia Sans Condensed for the codes,** as the identity note says: two files, 41 KB and 19 KB, unchanged
    from the npm package `@fontsource-variable/sofia-sans-condensed` 5.3.1 (OFL-1.1; tarball SHA-1
    `c762e6c008d1225437432b60a6ae5eedfb995a3b`). The first HTML preloads what a page uses. The circuit
    renders the head again when it starts, and the preloads are not in it then, or the browser would ask
    twice.
14. **Browser tests with Playwright,** in `tests/Envanex.BrowserTests`. `Microsoft.Playwright` 1.66.1 (MIT) is
    a 231 MB download, because it carries Node for every system. It drives a browser that the machine has,
    Edge on Windows and Chrome on GitHub's Ubuntu image, so no browser is downloaded and `ci.yml` does not
    change. The project starts its own SQL Server container and shares three fixture files with the
    integration tests by link. `dotnet test` runs it with the others. Without Edge or Chrome it fails and says
    which one is missing. The browser finds no host but the test's own, so a run does not depend on the network.
    `Deque.AxeCore.Commons` 4.14.0 (MPL-2.0) brings axe-core for the accessibility tests.
    Its one dependency, Newtonsoft.Json, comes with the test SDK already. Neither package reaches the app.
15. **What the last review left open** (O1 to O8 of
    `2026-12-25_feat-pr7b1b-visual-identity-code-review-branch-r2.md`):
    - O2, O3, O4: a test for the order of the font faces, two test names that say what they check, and the
      barcode's `preserveAspectRatio`.
    - O1, O6: the two comments in `LoginLayout.razor.css`. From 2048 px the login sentence still grows less
      than twofold at 200 % zoom. It is 112 px high there, and stays as it is.
    - O5: /Error is 283 px high on a phone of 568 x 320 px, as the author measured, so it fits.
    - O7: the mutation proof that the 7b1b plan calls pending ran on 2026-12-25. On the broken code 11 of 14
      tests failed, on the restored code none.
    - O8: the two additions that the 7b1b plan did not name are named by the review. Nothing to change.

## Queries

All of them read without tracking and end as DTOs. No `IQueryable` leaves the repository through the new
methods. Two reads make one page, the count and the rows. A write between them can make the two disagree
for one answer, which the next one corrects.

| Query | Shape | Index |
|---|---|---|
| Count, then a page by code | `JOIN` with units, filters, `ORDER BY Code`, `OFFSET … FETCH` | The unique index on `Code` can give the order |
| A page by name, unit, reorder point, or currency and amount | The same, ordered by that column and then by code | None: a scan and a sort of the products that match |
| Search | `Code LIKE '%…%' OR Name LIKE '%…%'`. EF Core escapes `%`, `_` and `[` in what was typed | None can help a pattern that starts with `%`: a scan |
| Units that have a product, 100 at most, by name | `EXISTS` on products | The foreign key's index on `UnitOfMeasureId` |
| Currencies in use | `SELECT DISTINCT` of one column | None: a scan |

The scans are acceptable now: the sample catalogue has 69 products, a page asks for 20 rows, and no page
waits longer than 15 seconds. 7b3 measures them and decides on indexes; the known-gaps table says so. It needs a
volume made for that, because 69 products are too few to tell an index from a scan. The collation is still the
server's default, so ç, ı, ö, ş and ü do not sort where a Turkish reader expects them, and a search takes i and İ
for different letters. That is 7b3 too.

The seeder reads the codes that exist and writes what is missing in one `SaveChanges`. Two hosts that boot
at once can both find a code missing. The unique index stops the second, that boot fails, and the next one
finds nothing to add. Production is a single instance, so this is recorded and not handled, as for the demo
account.

## How the change arrives

The change was written and tried outside this pipeline, on the source of `493f2c4`. The main session applies it
from patch files, so no coder agent runs: first the documents, for the plan review, then their second version and
the code, then the answers to the code review, and then the answer to CI's first run. If a check fails once a patch
is applied, the step stops and the patch goes back to its author. Nobody repairs it on the spot. That happened twice,
see below. Before each commit the main session compares `src/` and `tests/` with the author's.

The author reports these results from the trial, with SQLite and other stand-ins in place of what that
environment lacks. They are not evidence for the reviewers or the tester, who check the branch itself:

- The integration tests and the new Application tests, without most of the `Persistence` folder and
  `RefreshTokenServiceTests`: 685 of 732 cases passed. The other 47 fail on `main` in the same environment
  too, so none of them fails because of this change.
- All 72 browser tests passed, eight runs in a row, four of them with the processor overloaded.
- 71 places in the code were broken, one at a time. Each time the test that should notice did.
- On a line of 600 ms there and back, nine quick sequences of typing, filters, headings and the back button
  all ended where they should. On a line of 200 ms, nine ways to use the page before its connection stands went
  on in the circuit.
- The new queries were translated by EF Core's own SQL Server provider, to read their SQL. They did not run
  on a SQL Server.
- Sorting, paging, searching, opening a product and coming back also worked in WebKit, the engine of Safari, and
  so did typing and choosing a filter before the connection stands.

The first run of all tests, on the owner's machine on 26 December, passed 1211 of 1212.
`FirstVisit_ShouldMakeSixteenRequestsAtMost` had counted 19 requests: the site's 16, and three of a script that
Kaspersky puts into every page there. What came of it, and of the runs after it:

- The browser tests count and judge only what is the site's. The author has repeated them with such a script in
  every page, once with its server there and once without.
- A button that some other software puts before or among the page's own would have led the takeover astray: a
  choice of "Pasif" became "Aktif" (Decision 10).
  `Page_UsedBeforeItsConnectionStands_ShouldGoOnWithWhatItsReaderDid` has such a button among them now.
- Looking for more of the kind, the author found that a product whose data comes late did not get the focus on
  its heading (Decision 10). `Phone_ComingBackFromAProduct_ShouldFindItsRowAgain` has a slow database now.
- `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` failed in one of the
  author's runs. The hub answers a pause before it has kept the circuit's state, and a page that asks for it in
  that time gets none. That is Blazor's own order (`ComponentHub.PauseCircuit`); the test waits for the state now.

The second run, on `5fa9f5f`, passed all 1212. Its browser tests took 5 min 41 s, and those of the first run
2 min 24 s. The cause is not known. One thing that can do it: Kaspersky's script comes from another host, and a page
may have to wait until that host's name is found. In the author's trial with such a script and a name server that
takes 3 s to answer, each page took 6 s longer. The tests' browser does not ask any name server now (Decision 14),
and in the same trial the script cost nothing. The three runs since then took between 1 min 45 s and 1 min 51 s.

CI's first run, on `51a4dc6`, settled the rest of the plan review's O10: GitHub's Ubuntu has Chrome where Playwright
looks for it and room for two SQL Server containers, and all 72 browser tests passed. But 2 of the 815 integration
tests failed, both in `RefreshTokenConcurrencyTests`: two requests at once refresh a token that was used before, or
one that has expired. The two tests came with PR 6a (#11), and this branch had changed neither them nor what they
test. They expected the same answer for both requests. That holds only if both read the token before its family's
revocation is committed. A request that reads it later finds a revoked token and is told `Auth.InvalidRefreshToken`,
as `RefreshTokenService` means it to. No earlier run is known to have met this order. What brought it out is not
known. New to CI in that run were the browser tests beside the integration tests; on the owner's machine the two had
run side by side without it.

Both tests accept either order now. They also check what is in the database afterwards: every row of the family is
revoked, for the right reason, and neither request was issued a token. One thing they cannot see any more: a request
that read the token in time, lost the revocation to the other one and was then told `Auth.InvalidRefreshToken` looks
like one that came later. Two new tests in `RefreshTokenRevocationRetryTests` force that loss, for a replayed and for
an expired token, and hold the answer. The service is unchanged. For this change the code review, the security review
and the tester run again (Pipeline and order, steps 4 to 6). The db-review stands.

## What checks the pages

| What | By |
|---|---|
| The query's orders, filters, search and pages; the seeder | `ProductPageTests`, `SampleCatalogueSeederTests`, on SQL Server |
| The invoker, overlapping calls, the address and the steps through it, the numbers' format, the rules for components | Tests that need no browser |
| The first HTML: rows, controls, pager, panel, 404, what a static page leaves out | `ProductPagesTests`, `PageMarkupTests` |
| Clicks, the selected row, the back button, the arrow keys, a page that is slow to come, a database that is down, the clipboard, the first visit's requests | `ProductListTests` |
| Signing in and out, going back after it, the way from a static page into the circuit | `SignInTests` |
| JavaScript off | `Reader_WithoutScripts_ShouldGetInAndToAProductAndOut` |
| axe on every state, with the contrast of every text as rendered among its rules | `Page_ShouldHaveNoFaultThatAProgramCanFind`, every page, wide and narrow: eleven cases. A state that a test has to bring about is looked at there: a wrong password, a database that is down, a lost connection, a bug, a session that has ended, a user without the role |
| The colours that a control takes under the pointer | `StyleSheetTests`: styles use tokens only, and their pairs have the contrast |
| The focus ring as rendered, at every stop of the Tab key | `Keyboard_ShouldShowItsRingAtEveryStop` |
| The skip link by keyboard, and the focus after it, also at the address that it leaves behind | `SkipLink_ShouldBeTheFirstStop_AndLeadPastTheBar`, `SkipLink_AtTheAddressThatItLeavesBehind_ShouldLeadThereAgain` |
| The focus on the heading after a navigation, late data included, and on the row after coming back; neither when the reader has moved the focus by then | `Phone_ComingBackFromAProduct_ShouldFindItsRowAgain`, `Search_FromAProductsPage_ShouldLeadToTheListOnEnter`, `Focus_ThatItsReaderHasMoved_ShouldNotFollowAPageThatIsLate` |
| The focus on the heading when a product's read has failed, after another try on either page, and when a session has ended | `Product_OpenedWhileTheDatabaseIsDown_ShouldSaySoAndTryAgain`, `List_WhenTheDatabaseGoesDown_ShouldSaySoAndTryAgain`, `LiveCircuitTests` |
| No sideways scrolling, 15 widths from 320 px, ordinary letters and letters twice as large. A zoom of 200 % halves the width, so the narrow ones stand for it | `Page_InAnyWindow_ShouldNotScrollSideways` |
| Room for the bar's parts at the same widths, with the demo account's bar, the fullest one | `Bar_InAnyWindow_ShouldHaveRoomForItsParts` |
| A phone held sideways: the button in the first screen, no sideways scrolling | `Page_OnAPhoneHeldSideways_ShouldShowItsButtonInTheFirstScreen` |
| What a reader does before the connection stands | `Page_UsedBeforeItsConnectionStands_ShouldGoOnWithWhatItsReaderDid`, `SkipLink_UsedBeforeTheConnectionStands_ShouldStillHaveSkippedTheBar`, `Product_ReadOnlyOnceTheConnectionStands_ShouldLeaveTheFocusToItsReader` |
| The dialog for a lost connection, and the way back | `Page_WhileItsConnectionIsGone_ShouldSaySoAndGoOnWhenItIsBack`. How it looks and moves: the human's look |
| The error bar, after a bug | `Page_WhoseCircuitABugHasEnded_ShouldSaySoAndOfferANewStart` |
| An open page whose session ends, or whose next connection brings a user without the role | `LiveCircuitTests` |
| Whether it looks right, at full width, at 820 px and at 390 px, beside the drawing too | The human's look |
| Safari | The author's trial only |
| A real screen reader | The human, once, in 7b5 |

Three branches have no test of their own, each for a reason:

- `ProductList` and `ProductDetail` say nothing when a call comes back signed out or forbidden. The router
  has taken the page away by then; only a call that was under way at that very moment gets there.
- `UseCaseStatus.Failed` cannot reach the list. The address keeps the query inside its bounds
  (`ToQuery_ForAPageFarBeyondTheEnd_ShouldStayInsideTheQuerysBounds`) and drops an unknown currency.
- `ProductList` leaves an address beyond the last page alone when the user is on the way to another list by
  then. That takes a step in the moment between the answer and the correction.

## Phase 1: the list, the invoker and the browser tests

### Files

`Envanex.slnx`, `Directory.Packages.props` — modified: the new test project, `Microsoft.Playwright` and
`Deque.AxeCore.Commons`

Under `src/Envanex.Application/`:

- `Products/Queries/GetProductListQuery.cs`, `GetProductListQueryHandler.cs`, `ProductSortField.cs`,
  `GetProductListFiltersQuery.cs`, `GetProductListFiltersQueryHandler.cs` — created
- `Products/DTOs/ProductPageDto.cs`, `ProductListFiltersDto.cs`, `Products/ProductListErrors.cs` — created
- `Abstractions/Persistence/IProductReadRepository.cs`, `DependencyInjection.cs` — modified

Under `src/Envanex.Infrastructure/`:

- `Persistence/Repositories/ProductReadRepository.cs` — modified: the two queries
- `Persistence/SampleData/SampleCatalogue.cs`, `SampleCatalogueOptions.cs`, `SampleCatalogueSeeder.cs` —
  created
- `DependencyInjection.cs`, `Envanex.Infrastructure.csproj` — modified: the options; internals visible to the
  browser tests

Under `src/Envanex.Web/`:

- `UseCases/UseCaseInvoker.cs`, `UseCaseOutcome.cs`, `LatestCall.cs` — created
- `Components/DataGrid/AddressedDataGrid.cs`, `TurkishRadzenTexts.cs` — created
- `Components/Products/` — created: `ProductListAddress.cs`, `ProductListNavigation.cs`, `ProductSummary.cs`,
  `ProductText.cs`; `ProductSearch`, `ProductFilters`, `ProductFacts` and `CopyCode`, each a `.razor` with its
  `.razor.css`; `BackMark.razor`, `ChoiceMark.razor`
- `Components/Pages/ProductList.razor`, `.razor.css` — created, in place of `Home.razor`, `.razor.css`
- `Components/Pages/ProductDetail.razor`, `.razor.css` — created
- `Components/Pages/Login.razor`, `SignOut.razor`, `NotFound.razor`, `Error.razor` — modified: out of the
  circuit; the login page's second notice
- `Components/App.razor`, `Routes.razor` — modified: Decisions 1, 9 and 10
- `Components/Layout/MainLayout.razor`, `.razor.css`, `AccountActions.razor`, `.razor.css`,
  `MessageLayout.razor`, `LabelFontPreload.razor`, `LoginLayout.razor.css` — modified
- `Components/Layout/PageHeading.razor` — modified: Decision 10
- `Components/Layout/NoAccess.razor`, `AccountEmail.razor`, `.razor.css` — created
- `Components/Layout/ReconnectModal.razor`, `.razor.css` — modified: the logo's two triangles take turns while
  it waits, and one sentence at a time. Its script and its ids stay
- `Components/Labels/ShelfLabel.razor` — modified: no barcode above 20 characters
- `Authentication/EnvanexAuthenticationEvents.cs` — modified: Decision 9
- `Extensions/ResultExtensions.cs`, `TurkishErrorMessages.cs` — modified: `ProductList.PageOutOfRange`
- `Program.cs`, `appsettings.json`, `Envanex.Web.csproj` — modified: four registrations, the seeder's call,
  its switch; internals visible to the browser tests
- `wwwroot/app.css` — modified; `wwwroot/data-grid.css`, `wwwroot/app.js` — created
- `wwwroot/fonts/sofia-sans-condensed-latin.woff2`, `sofia-sans-condensed-latin-ext.woff2` — created

Under `tests/`:

- `Envanex.Application.Tests/`: `Fakes/FakeProductReadRepository.cs` — modified; two handler test classes under
  `Products/Queries/` — created
- `Envanex.BrowserTests/` — created: the project, `BrowserCollection`, `BrowserFixture`, `Site`, `Visit`,
  `Line`, `Eventually`, `WatchedCircuit`, `WatchedDatabase`, `Axe`, `ProductListPage`, and six test classes
- `Envanex.IntegrationTests/`: `Blazor/ComponentRulesTests.cs`, `ProductListAddressTests.cs`,
  `ProductListNavigationTests.cs`, `ProductPagesTests.cs`, `ProductTextTests.cs`, `Persistence/ProductPageTests.cs`,
  `SampleCatalogueSeederTests.cs`, `UseCases/LatestCallTests.cs`, `UseCaseInvokerTests.cs` — created
- `Envanex.IntegrationTests/`: `Blazor/AuthenticatedShellTests.cs`, `LoginPageTests.cs`, `PageMarkupTests.cs`,
  `ShelfLabelTests.cs`, `StyleSheetTests.cs`, `Sessions/CookieSessionRevalidationTests.cs`,
  `Fixtures/EnvanexWebApplicationFactory.cs`, `CapturingLoggerProvider.cs`, and `DependencyInjectionTests.cs` in
  the project's own folder — modified. `Identity/RefreshTokenConcurrencyTests.cs`,
  `RefreshTokenRevocationRetryTests.cs` — modified after CI's first run

### Signatures

- `UseCaseInvoker.ReadAsync<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken)` returns
  `Task<UseCaseOutcome<TResponse>>`; `static readonly TimeSpan Deadline`. Log events 3301 (refused,
  Information), 3302 (deadline, Error), 3303 (database fault, Error), 3304 (a bug in a call that was given up,
  Error)
- `UseCaseOutcome<T>`: `UseCaseStatus Status`, `T? Value`, `Error? Error`, `bool IsSuccess`;
  `UseCaseStatus`: `Succeeded`, `Failed`, `SignedOut`, `Forbidden`, `Unavailable`
- `LatestCall.RunAsync<T>(Func<CancellationToken, Task<T>> call)` returns `Task<T?>`: null when a newer call
  or the component's end has overtaken it
- `IProductReadRepository`: `Task<ProductPageDto> GetPageAsync(GetProductListQuery query, CancellationToken ct = default)`
  and `Task<ProductListFiltersDto> GetFiltersAsync(CancellationToken ct = default)`
- `ProductListErrors.PageOutOfRange`: `ProductList.PageOutOfRange`, 400, with a Turkish text
- `SampleCatalogueSeeder.SeedAsync(IServiceProvider services, CancellationToken ct = default)`, called in
  `Program.cs` after the identity seeding
- `Login.SessionEndedNotice = "session-ended"`
- Unchanged: `CanRead` on `/`, every rate limit, the cookie and its checks, the revalidating provider, the REST
  surface, the ids that older tests rely on

### Tests to add

14 cases in Application.Tests (169 before), 131 in IntegrationTests (686 before), 72 in the new project. Of the 131,
67 need no host and no database. The browser tests, 66 then, took 2 min 24 s on the owner's machine in the first run,
beside the integration tests' 1 min 58 s, and 5 min 41 s in the second (How the change arrives). What to do about the
duration of the integration suite is still decided before PR 8 (roadmap, known gaps).

- `GetProductListQueryHandlerTests`, `GetProductListFiltersQueryHandlerTests`: the question passed on as it was
  asked, four pages outside the bounds and two on them, an unknown currency, the search's spaces, a search
  longer than any name
- `ProductPageTests`: five orders in both directions, six searches with `%`, `_` and `[` among them, each filter
  and all together, every column, pages of equal names, the filters' choices
- `SampleCatalogueSeederTests`: off by default, off, on, a second boot over an edited and a deleted sample, and
  the cases that the set has to hold
- `UseCaseInvokerTests`: both roles, no role, who the user is on every call, a refusal, a scope per call, the
  caller's cancellation, a cancelled query that ends as a fault, the deadline, a fault in two wrappings, a bug, a
  bug in a call that was given up in three ways
- `LatestCallTests`: the older answer last and first, whose call is cancelled, the component's end, failures
- `ProductListAddressTests`, `ProductTextTests`: the address there and back, thirteen addresses that say nothing,
  a unit in small letters, the bounds; numbers in three host cultures
- `ProductListNavigationTests`, with a browser that reports late: steps that add up, what is one step for the
  back button, a browser that is somewhere else than asked, the way back from a product
- `ComponentRulesTests`: which pages are outside the circuit, a policy on every page inside, and no component
  that is given anything but the invoker to reach a use case
- `ProductPagesTests`: the section What checks the pages
- `StyleSheetTests.FontFaces_OfEveryFamily_ShouldEndWithTheLatinFile`; three more pairs for the contrast;
  `data-grid.css` under the rules for colours and tokens; two renamed tests (Decision 15)
- `ShelfLabelTests.Label_ShouldLeaveOutTheBarcodeOfACodeThatIsTooLongForOne`
- `CookieSessionRevalidationTests`, `AuthenticatedShellTests`, `LoginPageTests`: the notice for an ended
  session, and none for a first-time visitor
- `RefreshTokenRevocationRetryTests`: what a replayed and an expired token are told when their revocation loses to
  another writer (How the change arrives)
- `LiveCircuitTests`: `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline` (stamp
  change, role removal, role addition, deletion, demo disable),
  `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`,
  `LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound`,
  `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider`,
  `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall`; and one more,
  `LiveCircuit_WhoseNextConnectionBringsAUserWithoutTheRole_ShouldTakeThePageAway`
- `ProductListTests`, `SignInTests`, `ConnectionTests`, `PageLayoutTests`, `AccessibilityTests`: the section What
  checks the pages

`EnvanexWebApplicationFactory` pins the new switch to `false` after every other source, so no test host reads it
from a developer's user-secrets. Classes that need products start from an empty table. The live tests have a host
of their own with an interval of 4 s and a deadline of 2 s. They read from the server when a circuit's user went,
and count from the session's last check, so a slow machine makes them slower and not wrong. That a resumed page
came by the hub's own resume path is read in Blazor's script at v10.0.16: `resumeCircuit()` answers true only
after the hub's `ResumeCircuit` has given it a circuit (CircuitManager.ts).

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 183 (Application.Tests), 817 (IntegrationTests) and 72 (BrowserTests),
  each with Failed: 0 and Skipped: 0
- This prints nothing and exits 1:
  `grep -rni --exclude-dir=bin --exclude-dir=obj -e DbContext -e IQueryHandler -e IServiceScopeFactory src/Envanex.Web/Components`
- Human only, on the committed code and before the security review, signed in as the demo account and with
  the sample catalogue on: the list at full width and at 390 px, a search, a filter, a heading, the pager, a
  product and the way back, and what the page does while the app is stopped and started again

## Pipeline and order

1. The documents: this plan, the ADR's draft once the owner has read it, the roadmap, the identity note and
   CLAUDE.md. Then the plan review. Its answers and the review itself come in a second commit. No second plan
   review runs, as in 7b1: step 4 checks the answers beside the code that they are about.
2. The code in a commit of its own, validated. Its `dotnet test` is the first run of the live tests that counts.
3. If all of them passed there, a documents commit records it: the roadmap's rows on the session blocker, on the
   demo account's lifecycle and on `NotAuthorized`, and the last consequence of ADR 0010. Until that commit they
   say what `main` says, or that the outcome is pending. If the tester's run in step 6 shows anything else, the
   branch does not merge.
4. The code review of the whole branch, with its `Range:` from `git merge-base main HEAD`. There is one phase, so
   this is the phase's review and the PR-end review in one. It also says for each required change of the plan
   review whether it is met. A later round says the same of the round before it. Then the db-review of the same
   head.
5. The human looks at the pages, which may start while the two reviews run, then runs `/security-review` and sets
   its verdict.
6. The reviews in one commit; then the tester; then `/gate` and `/pr`. If CI fails, steps 4 to 6 run again on the
   answer. After its first run they leave out the db-review and the look at the pages, because the answer changes
   neither a query nor a page.

A change that a review asks for under `src/Envanex.Infrastructure/Persistence/` sends the db-review round
again.

7b's one journal entry comes after 7b5 (the 7b1 plan, Pipeline and order). This part gives it its subject:
render modes, circuits and the invoker.

## Plan review response

Answers `thoughts/shared/reviews/2026-12-26_feat-pr7b2-product-list-plan-review.md`, NEEDS_REVISION on `0894dbe`.

| Required change | Answer |
|---|---|
| R1, the repeated state set | (a), by a reading of the hub at v10.0.16: a row in What earlier plans ask of this part, and the roadmap's limiter row |
| R2, the browser checks of the two earlier plans | The row says what they asked for, and What checks the pages names the test for each. One check is dropped, and stands among the differences |
| R3, `NoAccess` for a signed-in user | The path that the review saw is real: `LiveCircuit_WhoseNextConnectionBringsAUserWithoutTheRole_ShouldTakeThePageAway` signs in with another account in a second tab and cuts the first one's connection |
| R4, outcomes before they exist | (a): Pipeline and order, steps 2 and 3. In this commit the roadmap's three rows are those of `main`, and the ADR says "pending". The row on the deploy gates is added |

Its observations, by its own numbers:

- Taken up in a test: O1 (the first visit's requests), O2 (a search for `[a-z]`), O7 (going back after signing out).
- Taken up in the text: O3 (Queries, and two places in the roadmap), O4 (the identity note), O5 and O6 (below the
  list of tests), O8 (Decision 6), O9 (Files, Signatures).
- Left as it is: O10. The runs of this branch and of its pull request settle it.

Two of the checks that R2 asked for found a fault, and both are repaired. The skip link did not skip: in the
circuit it scrolled and left the focus on itself (Decision 1). And what a reader typed before the connection stood
was lost, with the focus (Decision 10).

## Code review response

Answers `thoughts/shared/reviews/2026-12-26_feat-pr7b2-product-list-code-review-branch.md`, NEEDS_REVISION on
`124b460`.

| Required change | Answer |
|---|---|
| 1, the skip link | Done as asked. The circuit's address does carry the fragment: before the change the author saw the link end in `#main-content#main-content` and lead nowhere. The test does not reach the link by the Tab key: at an address that names `main` the browser starts there, which is past the link |
| 2, the pages and the identity note | The colour under the pointer follows the note now. The ring inside a row stays, and so do the two departures of finding 15, which are the drawing's. Decision 8 and the note say so |
| 3, the click on the selected row | It stays selected. When the one selected row is chosen again, Radzen's grid returns before it touches its selection (`RadzenDataGrid.OnRowSelect` at 11.2.8). So the guard had nothing to guard against and its comment was wrong, and both are gone. `SelectedRow_ChosenOnceMore_ShouldStaySelected` holds the grid to it |
| 4, a bug in an abandoned call | It is logged (event 3304), also when it comes together with the caller's cancellation. `UseCaseInvoker`'s remarks, Decision 2 and two places in ADR 0010 say so |

Its observations, by the numbers of its findings:

- Taken up in the code, each with a test: 6 and 7 (the takeover, except for a filter that is chosen before
  `app.js` runs), 8 and 9 (the focus, by one rule in the browser instead of three on the server, Decision 10), 10
  (the range belongs to the rows; the pager names what was asked for), 12 (a filter shows what the address asks
  for, a choice or not).
- 15 comes with required change 2, and 18 has its case in `ProductPagesTests`.
- 11 goes to 7b3, which makes the volume that it needs (roadmap).
- Left as they are:
  - 7's filter. `app.js` ran 0.1 s after the first paint in the author's trial, with an empty cache and on a line of
    200 ms there and back.
  - 13. Only the app's own typed code can ask for such an order.
  - 14. A pool that has no free connection for 15 s is a matter of the host's size, which 7c measures. The fault is
    in the log, whether the deadline or the pool gives up first.
  - 16. No page asks for a file later by itself.
  - 17. The bound is the one that ADR 0009 states. With more slack the test would show less.

The third round, `2026-12-26_feat-pr7b2-product-list-code-review-branch-r3.md`, NEEDS_REVISION on `3beca31`, was about
the answer to CI's first run (How the change arrives). Its two required changes, a comment and a sentence, are made as
it proposed. Its O1 has the two new tests in `RefreshTokenRevocationRetryTests`. O2 and O3 are taken up in
`RefreshTokenConcurrencyTests`, and O4 to O6 in the two paragraphs on that run.

## Rollback notes

Revert the squash commit. There is no migration. Products that the sample catalogue added stay in the
database; they were added only where its switch was on.
