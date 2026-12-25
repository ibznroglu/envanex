# Plan: PR 7b2, the product list

**Branch:** `feat/pr7b2-product-list`, from `main` at `493f2c4`

**Inputs:**

- `thoughts/shared/notes/2026-12-25_visual-identity.md` ("the identity note"), section The product page:
  the look, decided by the project owner
- `thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md` ("the 7a plan"), sections Slicing
  rationale and Conditions carried from review: what 7a leaves to the first interactive component
- `thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md` ("the 7b1 plan"), section How 7b
  is split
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
| Roadmap, known gaps | `AuthorizeRouteView`'s `NotAuthorized` template | Decision 1 makes it live. The live tests read its text |
| 7b1 plan, Decision 8 | The login page's notice that a session has ended | Decision 9 |
| 7b1 plan, What checks the pages | Browser tests: the sign-in flow, no sideways scrolling, text at 200 %, where the focus goes | `SignInTests`, `PageLayoutTests`, `ProductListTests` |
| 7b1 plan, split | The request count, an input to 7c's limiter | A first visit to the list makes 16 requests, the WebSocket among them. After that, sorting, paging, filtering and opening a product make none, apart from the label's face, which a phone fetches with its first product. The limiter still allows 100 a minute for everybody (roadmap, known gaps) |
| R3, question 15 | Whether the grid reads through the DevExtreme datasource | It does not (Decision 6) |
| Identity note | Up to which length a label draws a barcode | 20 characters. A longer code's thinnest bar is under half a pixel on the narrowest label |

Three things differ from what is written elsewhere. This part's documents say so in their places:

- **No Radzen theme.** The roadmap and the identity note expected one (Decision 5).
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
2. **`UseCaseInvoker` is the one way from a component to a use case.** `ReadAsync` always checks `CanRead`.
   The policy is no parameter, so a query cannot run under a weaker one by mistake. It has five answers:
   succeeded, failed, signed out, forbidden, unavailable. A database fault and a passed deadline are
   "unavailable", because they are expected now and then and the page has a sentence for them. Any other
   exception is a bug and is not caught: the circuit ends and 7b1's error bar shows. The page has no
   `ErrorBoundary`, which would hide it.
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
   The page bounds are the datasource's, 100 rows and 10,000 skipped, and a request beyond them is refused
   and not clamped (ADR 0006). The code is the last key of every order, so no product is on two pages. The
   price order goes by currency first: 100 EUR and 9 TRY have no order between them that helps a reader.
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
9. **The end of a session.** In the circuit, the router puts `NoAccess` in the page's place: "Oturumunuz
   sona erdi" with a link to sign in, or "Yetkiniz yok" for a user whose state has no role. On a full load,
   the redirect to `/login` carries `notice=session-ended` when the request brought the session cookie. A
   first-time visitor brings none and reads nothing about sessions.
10. **The first HTML is the page.** The list is read while the HTML is made and travels to the circuit in it
    (`[PersistentState]`), so the database is asked once. Without JavaScript a reader can still sign in, read
    the first page, search, open a product from a narrow window and sign out. The filters, the sorting and the
    pager need the circuit.
11. **The four static pages lead on by a full load** (`data-enhance-nav="false"`). Blazor would patch the next
    page into this one, and a script that arrives in a patch does not run: Radzen's would be missing, and the
    circuit would end.
12. **Two repairs in `wwwroot/app.js`,** both for the keyboard. Radzen's grid holds back the first Tab after
    an arrow key, and the browser does not scroll along with a row that the arrow keys mark. The third thing
    in the file is copying a code, which a browser allows only while it handles the click.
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
    which one is missing.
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
waits longer than 15 seconds. 7b3 measures them on realistic data and decides on indexes; the known-gaps
table says so. The collation is still the server's default, so ç, ı, ö, ş and ü do not sort where a Turkish
reader expects them, and a search takes i and İ for different letters. That is 7b3 too.

The seeder reads the codes that exist and writes what is missing in one `SaveChanges`. Two hosts that boot
at once can both find a code missing. The unique index stops the second, that boot fails, and the next one
finds nothing to add. Production is a single instance, so this is recorded and not handled, as for the demo
account.

## How the change arrives

The change was written and tried outside this pipeline, on the source of `493f2c4`. The main session
applies one patch file in two steps, so no coder agent runs: first the documents, for the plan review, then
the code. The staged tree must then hold `b20c6b4280856dd29f0566316b1e8b2127486fa9` as `src/` and
`75cf0088ab62c710ea8b3fdb97acc1697ed4a6e9` as `tests/`. If a check fails after that, the step stops and the
patch goes back to its author. Nobody repairs it on the spot.

The author reports these results from the trial, with SQLite and other stand-ins in place of what that
environment lacks. They are not evidence for the reviewers or the tester, who check the branch itself:

- The integration tests and the new Application tests, without most of the `Persistence` folder and
  `RefreshTokenServiceTests`: 676 of 724 cases passed. The other 48 fail on `main` in the same environment
  too, so none of them fails because of this change.
- All 36 browser tests passed, three runs in a row, one of them with the processor overloaded.
- 30 places in the code were broken, one at a time. Each time the test that should notice did.
- On a line of 600 ms there and back, eight quick sequences of typing, filters, headings and the back button
  all ended where they should.
- The new queries were translated by EF Core's own SQL Server provider, to read their SQL. They did not run
  on a SQL Server.
- axe-core found no WCAG 2.0 to 2.2 A or AA violation in 20 states between 320 and 1440 px. Nothing
  overflowed between 320 and 1920 px, at ordinary letters and at 200 %. Sorting, paging, searching, opening
  a product and coming back also worked in WebKit, the engine of Safari.

## What checks the pages

| What | By |
|---|---|
| The query's orders, filters, search and pages; the seeder | `ProductPageTests`, `SampleCatalogueSeederTests`, on SQL Server |
| The invoker, overlapping calls, the address and the steps through it, the numbers' format, the rules for components | Tests that need no browser |
| The first HTML: rows, controls, pager, panel, 404, what a static page leaves out | `ProductPagesTests`, `PageMarkupTests` |
| Clicks, the back button, the focus, the keyboard, a database that is down, the clipboard | `ProductListTests` |
| Signing in and out, the way from a static page into the circuit | `SignInTests` |
| No sideways scrolling, 15 widths, ordinary letters and letters twice as large | `PageLayoutTests` |
| The end of a session in an open page | `LiveCircuitTests` |
| The dialog for a lost connection: its texts and its look | The human's look |
| Whether it looks right | The human's look |
| axe on every state; Safari | The author's trial only |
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

`Envanex.slnx`, `Directory.Packages.props` — modified: the new test project, `Microsoft.Playwright`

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
- `Components/App.razor`, `Routes.razor` — modified: Decisions 1 and 9
- `Components/Layout/MainLayout.razor`, `.razor.css`, `AccountActions.razor`, `.razor.css`,
  `MessageLayout.razor`, `LabelFontPreload.razor`, `LoginLayout.razor.css` — modified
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
  `Line`, `Eventually`, `WatchedCircuit`, `WatchedDatabase`, `ProductListPage`, and four test classes
- `Envanex.IntegrationTests/`: `Blazor/ComponentRulesTests.cs`, `ProductListAddressTests.cs`,
  `ProductListNavigationTests.cs`, `ProductPagesTests.cs`, `ProductTextTests.cs`, `Persistence/ProductPageTests.cs`,
  `SampleCatalogueSeederTests.cs`, `UseCases/LatestCallTests.cs`, `UseCaseInvokerTests.cs` — created
- `Envanex.IntegrationTests/`: `Blazor/AuthenticatedShellTests.cs`, `LoginPageTests.cs`, `PageMarkupTests.cs`,
  `ShelfLabelTests.cs`, `StyleSheetTests.cs`, `Sessions/CookieSessionRevalidationTests.cs`,
  `DependencyInjectionTests.cs`, `Fixtures/EnvanexWebApplicationFactory.cs` — modified

### Signatures

- `UseCaseInvoker.ReadAsync<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken)` returns
  `Task<UseCaseOutcome<TResponse>>`; `static readonly TimeSpan Deadline`. Log events 3301 (refused,
  Information), 3302 (deadline, Error), 3303 (database fault, Error)
- `UseCaseOutcome<T>`: `UseCaseStatus Status`, `T? Value`, `Error? Error`, `bool IsSuccess`;
  `UseCaseStatus`: `Succeeded`, `Failed`, `SignedOut`, `Forbidden`, `Unavailable`
- `LatestCall.RunAsync<T>(Func<CancellationToken, Task<T>> call)` returns `Task<T?>`: null when a newer call
  or the component's end has overtaken it
- `IProductReadRepository`: `Task<ProductPageDto> GetPageAsync(GetProductListQuery query, CancellationToken ct)`
  and `Task<ProductListFiltersDto> GetFiltersAsync(CancellationToken ct)`
- `ProductListErrors.PageOutOfRange`: `ProductList.PageOutOfRange`, 400, with a Turkish text
- `SampleCatalogueSeeder.SeedAsync(IServiceProvider services, CancellationToken ct)`, called in `Program.cs`
  after the identity seeding
- `Login.SessionEndedNotice = "session-ended"`
- Unchanged: `CanRead` on `/`, every rate limit, the cookie and its checks, the revalidating provider, the REST
  surface, the ids that older tests rely on

### Tests to add

14 cases in Application.Tests (169 before), 121 in IntegrationTests (686 before), 36 in the new project. Of the
121, 65 start no host. The browser tests take about a minute of their own. What to do about the duration of the
integration suite is still decided before PR 8 (roadmap, known gaps).

- `GetProductListQueryHandlerTests`, `GetProductListFiltersQueryHandlerTests`: the question passed on as it was
  asked, four pages outside the bounds and two on them, an unknown currency, the search's spaces, a search
  longer than any name
- `ProductPageTests`: five orders in both directions, five searches with `%` and `_` among them, each filter and
  all together, every column, pages of equal names, the filters' choices
- `SampleCatalogueSeederTests`: off by default, off, on, a second boot over an edited and a deleted sample, and
  the cases that the set has to hold
- `UseCaseInvokerTests`: both roles, no role, who the user is on every call, a refusal, a scope per call, the
  caller's cancellation, a cancelled query that ends as a fault, the deadline, a fault in two wrappings, a bug
- `LatestCallTests`: the older answer last and first, whose call is cancelled, the component's end, failures
- `ProductListAddressTests`, `ProductTextTests`: the address there and back, twelve addresses that say nothing,
  the bounds; numbers in three host cultures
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
- `LiveCircuitTests`: `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline` (stamp
  change, role removal, role addition, deletion, demo disable),
  `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`,
  `LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound`,
  `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider`,
  `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall`
- `ProductListTests`, `SignInTests`, `PageLayoutTests`: the section What checks the pages

The test hosts run as `Testing`, which loads no user-secrets, and `EnvanexWebApplicationFactory` pins the new
switch to `false`. Classes that need products start from an empty table. The live tests
have a host of their own with an interval of 4 s and a deadline of 2 s. They read from the server when a
circuit's user went, and count from the session's last check, so a slow machine makes them slower and not
wrong.

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 183 (Application.Tests), 807 (IntegrationTests) and 36 (BrowserTests),
  each with Failed: 0 and Skipped: 0
- This prints nothing and exits 1:
  `grep -rni --exclude-dir=bin --exclude-dir=obj -e DbContext -e IQueryHandler -e IServiceScopeFactory src/Envanex.Web/Components`
- Human only, on the committed code and before the security review, signed in as the demo account and with
  the sample catalogue on: the list at full width and at 390 px, a search, a filter, a heading, the pager, a
  product and the way back, and what the page does while the app is stopped and started again

## Pipeline and order

1. The documents in one commit: this plan, the ADR's draft once the owner has read it, the roadmap, the
   identity note and CLAUDE.md. Then the plan review.
2. The code in a second commit, validated. Then the code review of the whole branch, with its `Range:` from
   `git merge-base main HEAD`. There is one phase, so this is the phase's review and the PR-end review in one.
3. The db-review of the same head.
4. The human looks at the pages, which may start while the two reviews run, then runs `/security-review`
   and sets its verdict.
5. The reviews in one commit; then the tester, once; then `/gate` and `/pr`.

A change that a review asks for under `src/Envanex.Infrastructure/Persistence/` sends the db-review round
again.

7b's one journal entry comes after 7b5 (the 7b1 plan, Pipeline and order). This part gives it its subject:
render modes, circuits and the invoker.

## Rollback notes

Revert the squash commit. There is no migration. Products that the sample catalogue added stay in the
database; they were added only where its switch was on.
