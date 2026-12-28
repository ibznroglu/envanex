# Plan: PR 7b3, Turkish text, one index, and the datasource's gaps

**Branch:** `feat/pr7b3-turkish-text`, from `main` at `74000fc`

**Inputs:**

- `docs/roadmap.md`, known gaps: the rows on the unit list, the indexes, the collation, the list's 10,020
  products, and the five rows on the datasource
- `thoughts/shared/research/2026-11-05_pr7-ui-and-data-architecture.md` ("R3"), sections U4 and U5 and questions 16
  to 28
- `thoughts/shared/plans/2026-12-25_pr7b2-product-list.md` ("the 7b2 plan"), sections Queries and Code review response
- `thoughts/shared/reviews/2026-12-26_feat-pr7b2-product-list-db-review-phase1.md` ("7b2's db-review"), O1 to O5
- `docs/adr/0011-names-in-turkish-order-codes-as-they-are-kept.md`, a draft that comes with this plan. It is the
  owner's to change and to adopt

## Goal

- Names stand where a Turkish reader looks for them, and a search finds a word however its letters were typed:
  "celik", "ÇELİK" and "Çelik" find the same products.
- The order by name is read from an index, in both directions. The other orders and the search are measured, and stay
  scans for a reason.
- The product list says so when it ends before the products do, and its pager shows the right numbers on every page.
- The REST datasource answers what it cannot serve with a 400 instead of a 500, and never loads the whole table into
  the app for one page.
- The list of units has an order and a bound.
- No route, no permission and no rate limit changes.

## Non-goals

- Sorting and filtering the datasource by `ListPriceCurrency` and `ReorderPoint` (Decision 8).
- A way past page 501, and a full-text index for the search. Both can wait for a catalogue far beyond the sizes that
  were measured here.
- The tables of ASP.NET Core Identity.
- Pages and ProblemDetails for errors, and the window for a lost connection: 7b4.
- `EnableRetryOnFailure`, and how a deploy applies migrations: 7c.

## Touches schema? (yes/no — db-reviewer required if yes)

Yes. One migration: the collation of seven columns, and one index. See the section Migration.

## ADR needed? (title, or "no")

Yes: 0011, Names in Turkish order, codes as they are kept.

## What earlier plans ask of this part

| Asked by | What | Met by |
|---|---|---|
| 7b1 plan, How 7b is split | Collation, indexes, and the corrections of the datasource and the unit list | Decisions 1, 3, 7 and 9. The sample catalogue, which that table gives to this part too, came with 7b2. One gap of the datasource stays open on purpose (Decision 8) |
| 7b2 plan, Queries; its plan review, O3; R3, question 28 | A volume to measure on, and where it comes from | The author's measurements (section Measured), and 12,000 products that a test makes in T-SQL and takes away again (`LargeCatalogue`). The app never sees them |
| 7b2's db-review, O1 | The last key of an order stays unique only in the collation of its unique index | No order names a collation, so each uses the column's own. Only the search names one, in its filter |
| 7b2's db-review, O2 | What a character without weight, and a pattern longer than any name, do to a search | Decision 10. The bound of 200 characters stays. It can only err towards "nothing found", for a name of 200 characters with a "ß" in it |
| 7b2's db-review, O3 | Three tests: a search for `\`, one for a name longer than any code, a boot whose save fails | `ProductPageTests` and `SampleCatalogueSeederTests` have them |
| 7b2's db-review, O4 | `AsNoTracking` on the seeder's read of the units | Done. Nothing can be seen of it from outside, so it has no test |
| 7b2's db-review, O5 | Notes for whoever turns the sample catalogue on | Nothing to change |
| 7b2's code review, finding 11 | Above 10,020 products the pager offers pages that the list does not have | Decision 5 |
| R3, question 16 | Whether the REST datasource and the list share one definition of their fields | They do not. The datasource's fields are the controller's list, and the list's are an enum. Each has its own tests, and nothing needs the two to be equal |
| R3, questions 17 to 19, 24, 26 and 27 | The bounds, the count and the filters of the list, the culture of its texts, and the sample data | Settled in 7b2 |
| R3, question 20 | Currency and reorder point | Decision 8 |
| R3, questions 21 and 22; section U5 | `Select`, `TotalSummary`, a group without a selector, the flat walk through a filter, and a test that knows every option of the library | Decision 7. `select` and `totalSummary` are refused whatever field they name, and the tests ask with a field of the allowlist and with one outside it. `EveryOptionThatTheLibraryReads_ShouldBeServedOrRefused` is the test that knows the options |
| R3, question 23 | The collation of the database, of the columns, or none, before the first deploy | Decision 1, ADR 0011 |
| R3, question 25; section U5 | Which indexes, after what measurement; a test of the index against the schema, and a plan at volume | Decision 3, Measured. `APageByName_ShouldBeReadFromItsIndex_InBothDirections` takes the place of the schema test. It reads the plan that the server uses for a page out of 12,000 products. The plan has to name the index, and it may not sort |
| ADR 0006, last consequence | How well an index serves an order that ends on `Code` | Only the order by name has one. The others are measured as scans |

## Decisions

1. **Names have a Turkish collation, codes and currencies a Latin one, on the columns.** ADR 0011 says why, and why not
   on the database.
2. **The search passes over marks and capitals.** It names `Latin1_General_100_CI_AI` in the query, for the code and
   for the name. A collation in a query gives up the index of its column. Here none is lost, because no index leads to
   a text in the middle of another one. Only the list's search does so. A filter of the datasource goes by the collation
   of its column.
3. **One new index: products by name, then by code.** By name is how people read a catalogue, and without an index the
   server sorts the names of all products for one page. The order by code has had its index since the first migration.
   The orders by price, by unit and by reorder point stay scans. On 12,000 products they take 20 to 50 ms, and on
   100,000 up to 0.4 s. An index for each would make every write to a product slower for that.
4. **The code, the last key of every order, goes the way of the key before it.** An index has two ends and serves an
   order and its reverse. With the name going down and the code going up it serves neither, and the server sorts the
   table. The rule holds in the list's query and in the datasource's guard. For a reader it means that a click on the
   heading turns the whole list round, products of the same name included.
5. **The list ends at 10,020 products, and says so.** `GetProductListQuery.MaxSkip` stays at 10,000, as the
   datasource's bound. The pager counts up to page 501 and no further. If there are more products, page 501 says how
   many, and that a search or a filter finds them. The server has to walk past 10,000 products to get there, which
   costs 52,000 page reads (Measured), and each page after it would cost more. A reader who is looking for something
   does not turn 500 pages.
6. **The pager's numbers.** A fault of 7b2: a list with more than five pages that was opened on a far one showed the
   numbers 1 to 5, and marked none. Radzen's pager works out its numbers before it takes over the page that the grid
   gives it, so `AddressedDataGrid` has it work them out a second time.
7. **The datasource's guard refuses what it does not know,** and not only what it knows to be wrong. The loader throws
   on what it cannot read, and the client would get a 500 for a mistake of its own.
   - A field may be named in any case. The endpoint's JSON says `code`, and a grid asks for the name that it was given.
   - An operation has one spelling, in small letters, as a grid writes it. The loader lowers the word by the culture of
     its host (`FilterExpressionCompiler.CompileBinary`, read at 5.1.0). On a Turkish host "CONTAINS" becomes
     "contaıns", which it does not know, and the client gets a 500. `main` does that today: the author saw the 500 under
     `tr-TR`, and a 200 without it.
   - "contains", "notcontains", "startswith" and "endswith" take a text. The loader turns a number into text by the
     same culture, and a `null` into the empty text, which every row contains. The other six operations take a text, a
     number, `true`, `false` or `null`.
   - Refused, and until now a 500 or the answer to another question: a `null` in a sort or a group, a group's
     interval, and a filter in a form that the loader does not read. It throws on some of them. In others it passes
     over what it does not understand: a word between two conditions counts as "or" unless it has "and" or "&" in it,
     and what stands behind the value of a condition counts for nothing. A sort entry without a selector was a 400
     already, although the roadmap expects a 500.
   - Refused, and answered until now: `select`, `totalSummary` and a last group that is expanded. The first two can name
     fields outside the allowlist, and most of those end in a 500. For an expanded group the loader reads every row that
     the filter leaves, and pages in memory. Nothing in the app asks for any of the three.
8. **Currency and reorder point stay out of the datasource.** The product list sorts by both, through its own query
   (7b2). Nothing reads through this endpoint today: the app does not, and the cookie of a signed-in browser does not
   open it (ADR 0008). To open the two fields, `Quantity` and `Currency` would have to become complex types (ADR 0006,
   Alternatives), which changes the mapping of every quantity and every currency in the model. The roadmap's row moves
   to "not scheduled" with that reason. The two tests that hold the 400 stay.
9. **The list of units goes by name and then by code, and ends at 1,000.** A company has dozens. The bound is there so
   that one call can never read a table of any length, and it is silent, as the 100 of 7b2's unit filter is.
10. **A search leaves out what nobody sees.** A code that is copied from a web page or a message can bring a zero-width
    space, a mark for the direction of the text or a soft hyphen along. The server looks for the first, so nothing is
    found. It passes over the other two, so a search for nothing but one of them finds every product.
    `GetProductListQueryHandler` drops the characters of the Unicode category Format before it trims. Those beyond
    U+FFFF, such as the tags, stay. When a product is saved, its name and its code keep them all. So one with a
    zero-width space inside its name is no longer found by a copy of the whole name. That is for the place where names
    are saved, and the roadmap has a row for it.

## Measured

By the author on 27 December 2026, on a public SQL Server 2022 (RTM-CU26, Linux, Express edition, at dbfiddle.uk), with
the statements that EF Core sends and plans that were in the cache. "Pages" are logical reads of all tables together.
The machine does not change them. Two other things do: how full the pages of a table are, and which plan the server has
kept. The tables here were new, and the plans were made for them. The times depend on the machine, and that server's
clock moves in steps of about 4 ms.

| Read | 12,000 products | 100,000 products |
|---|---|---|
| Count of all products | 89 pages | 475 pages, 17 ms |
| First page by code | 105 pages, under 5 ms | not measured |
| First page by name, with the new index, up or down | 106 pages, under 5 ms | 112 pages, under 5 ms |
| The same without the index, or with the code going the other way | 451 pages, 41 to 45 ms | 3,396 pages, 420 to 590 ms |
| First page by price | 451 pages, 20 ms | 3,396 pages, 200 ms |
| First page by unit | 413 pages, 49 ms | 3,358 pages, 412 ms |
| First page by reorder point | 451 pages, 20 ms | 3,396 pages, 188 ms |
| Page 501, by code or by name | 52,000 pages, 50 to 53 ms | not measured |
| Count of a search | 263 pages, 41 to 49 ms | 1,454 pages, 364 ms |
| First page of a search, by code | 411 to 451 pages, 45 to 53 ms | 470 pages, under 5 ms with many hits; 319,000 pages, 650 ms with none |

A search takes both of its statements, the count and the page. Together that is about 0.1 s for 12,000 products. For
100,000 it is about 0.4 s with many hits and 1 s with none.

The new index takes 263 pages (2 MB) for 12,000 products.

The count of all products keeps the first plan that the server makes for it. A plan made for a handful of products goes
through the index by name, and it stays when the table grows: 199 to 267 pages for the 12,000 products of the tests,
where a new plan reads about 80. That is little beside a search, so nothing was done about it.

The same server also says which letters each collation takes for one:

| Collation | One letter | Two letters |
|---|---|---|
| `Turkish_100_CI_AS` | i and İ, ı and I | i and I, c and ç |
| `Latin1_General_100_CI_AS` | i and I | i and ı, i and İ, I and ı |
| `Latin1_General_100_CI_AI` | i, ı, I and İ; c and ç, g and ğ, o and ö, s and ş, u and ü | |

These numbers are the reason for Decision 3. They are not evidence for the reviewers or the tester. What must stay
true of them is held by `ProductListVolumeTests`, which reads the plan of such a page on the tests' own server.

## Migration

`20261227185506_TextCollationsAndProductNameIndex`, written by EF Core 10.0.16's own generator and not edited.

| Column | Collation |
|---|---|
| `Products.Name`, `UnitOfMeasures.Name`, `Warehouses.Name` | `Turkish_100_CI_AS` |
| `Products.Code`, `UnitOfMeasures.Code`, `Warehouses.Code`, `Products.ListPrice_Currency` | `Latin1_General_100_CI_AS` |

New: `IX_Products_Name_Code` on `(Name, Code)`.

- Types, lengths and nullability stay. No row and no `RowVersion` changes.
- EF drops the three unique indexes on the codes and builds them again after the change of their column, in the same
  transaction. If the new rules made two codes equal, the index could not be built, and the migration would change
  nothing.
- Statistics that the server has made of a column by itself go with the change. It makes them again when it needs them.
- `Down` drops the new index and gives the columns the default of their database back.
- The tables are locked until it is done. There is no database yet for which that matters.
- The code works on both sides of the migration: the old code on the new columns, and the new code on the old ones,
  where texts keep their old order and the order by name has no index. So a deploy may do the two in either order.
- That model, snapshot and migration agree is checked on every run of the tests. `MigrateAsync` throws on a model that
  has changed since the snapshot, and both fixtures call it. Two tests look at what the migration has then made:
  `EveryTextColumn_ShouldNameItsCollation` at the collations, and `APageByName_ShouldBeReadFromItsIndex_InBothDirections`
  at the index.

## Queries

| Query | Shape | Index |
|---|---|---|
| The list's count and its page by code | As in 7b2 | `IX_Products_Code` |
| The page by name, both directions | `ORDER BY Name, Code` or both `DESC` | `IX_Products_Name_Code`, with a lookup per row of the page |
| The pages by price, unit and reorder point | `ORDER BY …, Code`, all keys one way | None: a scan and a sort (Decision 3) |
| Search | `Code COLLATE … LIKE '%…%' OR Name COLLATE … LIKE '%…%'` | None leads to it. For the count the server reads the new index from end to end instead of the table, because it holds both columns |
| The list of units | `TOP(1000) … ORDER BY Name, Code` | None: a table of dozens |
| The datasource | As before, with `Code` going the way of the key before it. For a page the loader adds `Id` behind it, the same way. Nothing in the code names it a key; the loader picks it by itself (`EFSorting.FindSortableMember`) | By name and by code as above: each index holds the id |

## How the change arrives

The change was written and tried outside this pipeline, on the source of `74000fc`. The main session applies it from
patch files, so no coder agent runs. The first file brought the documents. `7b3-r2.patch` brought the answers to the
plan review and the code. `7b3-r3.patch` and `7b3-r4.patch` correct one test of that code, the same one, and the last of
them holds the documents that record the outcome. `7b3-r5.patch` holds the answers to the code review. If a check fails
once a part is applied, the step stops and the patch goes back to its author. Nobody repairs it on the spot.

The author reports these results from the trial, with SQLite in place of SQL Server. It compared texts by an open copy
of the tables that Windows collations use. The results are not evidence for the reviewers or the tester, who check the
branch itself:

- The integration tests and the Application tests of the list's query: 852 of 875 cases passed. Of the `Persistence`
  folder, only `ProductPageTests`, `ProductListVolumeTests`, `SampleCatalogueSeederTests` and `TurkishTextTests` ran.
  `RefreshTokenServiceTests` did not run. Two of the other 23 cases read what only a SQL Server has,
  `EveryTextColumn_ShouldNameItsCollation` and `APageByName_ShouldBeReadFromItsIndex_InBothDirections`. The rest fail on
  `main` in the same environment too.
- With `tr-TR` as the culture of the host, the same 23 cases failed, and `DemoDisable_ShouldRefuseTheDemoRefreshToken`
  beside them. That one comes and goes in this environment, on `main` too.
- All 77 browser tests passed.
- 47 places in the new code were broken, one at a time. 46 times a test noticed. The other one is `AsNoTracking`.
- 112 odd requests to the datasource, such as a word for a number or a filter in a filter, ended in a 200 or a 400,
  under both cultures. On `main`'s code ten of them ended in a 500, and eleven under `tr-TR`.
- The statements of the list, the units, the seeder and each filter that the guard allows were translated by EF Core's
  own SQL Server provider, to read their SQL.
- Ten pages of a list of 12,069 products, from the first to one far beyond the end, showed the right numbers in the
  pager, in the first HTML and in the circuit, and page 501 its sentence, on windows from 1440 down to 320 px.
- What SQLite cannot show ran on the public server above, as statements typed by hand:
  - Every change that the migration makes to a column or an index, in EF Core's own statements, forward and back, on 100
    products and with statistics that the server had made by itself. No row and no `RowVersion` changed.
  - The query that reads the collation of every text column, which named the seven of them.
  - The order of the names in `TurkishTextTests`, up and down, its 17 searches, and its code in small letters. The
    searches of `ProductPageTests`. The order of the units, and 1,001 units made in one statement. Each gave what its
    test expects.
  - The plan of a page from the 12,000 products of `LargeCatalogue`, read as the test reads it, after the statements of
    tests that run before it. By name, in both directions, it has the index and no sort. By reorder point it sorts, and
    also with the names going down and the codes going up.

The tests themselves met a SQL Server for the first time on the owner's machine, on 28 December 2026. In each of the
first two runs 1373 of 1374 passed, and `APageByName_ShouldBeReadFromItsIndex_InBothDirections` failed. Both times the
fault was in the test:

- In the first run it waited for the messages of `SET STATISTICS IO`, and none came. The server sends them behind the
  rows. EF Core reads no further than the rows, and SqlClient drops the rest when the reader is closed
  (`SqlDataReader.TryCloseInternal`, read at 6.1.8).
- In the second run it counted the pages that its session had read, and allowed fewer than 250. It found 399. The author
  had seen 169, on tables that no other test had used. After the statements of the tests that run before it, the public
  server read 385 to 392: 267 for the count of all products, by a plan made for three of them, and the rest for the
  page, from the index and without a sort.

So the test reads the server's plan now. `LargeCatalogue` also makes the server forget what it has kept from the tests
before: the statistics of both tables, and the plans. The statistics matter. With seven units of earlier tests in those
of `UnitOfMeasures`, the public server left the index and sorted. Nothing but this test changed, and in the third run
all 1374 passed.

## What checks it

| What | By |
|---|---|
| Names in Turkish order, up and down | `NamesInAnOrder_ShouldFollowTheTurkishAlphabet` |
| A word typed on any keyboard, in small letters and in capitals, in names and in codes | `ASearch_ShouldFindAWordHoweverItsLettersWereTyped` |
| A code in small letters; every text column has the collation that this plan names | `ACode_ShouldBeFoundInSmallLetters`, `EveryTextColumn_ShouldNameItsCollation` |
| The migration on tables that hold rows and statistics, forward and back, with no row changed and every collation and index back as it was | `Migrations_OnADatabaseInUse_ShouldApplyAndGoBackWithoutChangingARow` |
| The index serves both directions; a sort would show | `APageByName_ShouldBeReadFromItsIndex_InBothDirections`, with the order by reorder point as its control |
| The last key goes the way of the field | `GetPageAsync_Descending_ShouldTurnTheOrderRound`, `Sort_ShouldEndOnTheDefaultSelector` |
| The end of the list: the sentence, the pager that stops and its mark, and no sentence when the products end exactly there | `TheLastPage_ShouldSayThatTheListEndsThere` |
| The pager's numbers and its mark on a near, a middle and the last page | `List_OnAnyPage_ShouldShowTheNumbersAroundIt` |
| What nobody sees in a search | `HandleAsync_ShouldSearchForTheTextThatAReaderSees` |
| The guard, branch by branch, on options read from a query string as the endpoint reads them | `DataSourceGuardTests`, twelve tests with 68 cases |
| The loader answers whatever the guard lets through: every field in both spellings, groups page by page and paged in the database, 14 filters, a count alone | `ProductsDatasourceTests` |
| Five mistakes of a client that were a 500, on the endpoint itself | `Datasource_WithAnOptionThatTheLoaderCannotRead_ShouldReturn400NotServerError` |
| `select` and `totalSummary` are refused also with a field that a client may see | `Option_ThatTheEndpointDoesNotServe_ShouldBeRefused`, `Datasource_WithAnOptionThatTheEndpointDoesNotServe_ShouldReturn400` |
| The unit list's order and its bound | `ListUnitOfMeasures_ShouldReturnAllUnitsByNameAndThenByCode`, `ListUnitOfMeasures_ShouldNotReturnATableOfAnyLength` |
| How a search and an order feel on the site | The human's look |

## Phase 1: the collations, the index, the end of the list and the guard

### Files

Under `src/Envanex.Application/`:

- `Products/Queries/GetProductListQueryHandler.cs` — modified: Decision 10
- `Products/Queries/GetProductListQuery.cs`, `Abstractions/Persistence/IUnitOfMeasureReadRepository.cs` — modified:
  their documentation

Under `src/Envanex.Infrastructure/`:

- `Persistence/Constants/Collations.cs` — created
- `Persistence/Configurations/ProductConfiguration.cs`, `UnitOfMeasureConfiguration.cs`, `WarehouseConfiguration.cs`,
  `Persistence/EnvanexDbContext.cs` — modified: a collation on every text column, and the index
- `Migrations/20261227185506_TextCollationsAndProductNameIndex.cs`, `.Designer.cs` — created
- `Migrations/EnvanexDbContextModelSnapshot.cs` — modified
- `Persistence/Repositories/ProductReadRepository.cs` — modified: Decisions 2 and 4
- `Persistence/Repositories/UnitOfMeasureReadRepository.cs` — modified: Decision 9
- `Persistence/SampleData/SampleCatalogueSeeder.cs` — modified: `AsNoTracking`

Under `src/Envanex.Web/`:

- `DataSource/DataSourceGuard.cs` — modified: Decisions 4 and 7
- `Components/DataGrid/AddressedDataGrid.cs` — modified: Decision 6
- `Components/Products/ProductListAddress.cs`, `Components/Pages/ProductList.razor`, `.razor.css` — modified: Decision 5

Under `tests/`:

- `Envanex.Application.Tests/Products/Queries/GetProductListQueryHandlerTests.cs` — modified
- `Envanex.IntegrationTests/`: `Api/DataSourceGuardTests.cs`, `Persistence/TurkishTextTests.cs`,
  `Persistence/ProductListVolumeTests.cs` — created
- `Envanex.IntegrationTests/`: `Api/ProductsDatasourceTests.cs`, `Api/UnitOfMeasuresApiTests.cs`,
  `Blazor/ProductPagesTests.cs`, `Persistence/MigrationTests.cs`, `Persistence/ProductPageTests.cs`,
  `Persistence/SampleCatalogueSeederTests.cs` — modified

### Signatures

- `Collations` (internal): `const string Names`, `Codes`, `Search`
- `UnitOfMeasureReadRepository.MaxUnits = 1_000` (internal)
- `ProductListAddress.MaxProducts = LastPage * PageSize`, which is 10,020
- `DataSourceGuard`: its constructor and `ValidateAndApply` keep their signatures. New error codes:
  `DataSource.UnreadableFilter`, `DataSource.GroupIntervalNotAllowed`, `DataSource.ExpandedGroupNotAllowed`,
  `DataSource.TotalSummaryNotAllowed`, `DataSource.SelectNotAllowed`. The controller answers each with the 400 and the
  English detail that the older ones have
- Unchanged: every route, `CanRead` on both endpoints, `defaultTake` 20, `maxTake` 100, `maxSkip` 10,000

### Tests to add

3 cases in Application.Tests (183 before) and 134 in IntegrationTests (822 before): 68 in `DataSourceGuardTests`, 35 in
`ProductsDatasourceTests`, 21 in `TurkishTextTests`, 3 in `ProductPagesTests`, 2 each in `ProductListVolumeTests` and
`ProductPageTests`, 1 each in `MigrationTests`, `SampleCatalogueSeederTests` and `UnitOfMeasuresApiTests`.

Two expectations of `ProductPageTests` change with Decision 4: products of one unit, and 21 products of one name, stand
in the reverse order of their codes when the list is turned round. Two requests of `ProductsDatasourceTests` that asked
for an expanded group ask for a closed one.

`ProductListVolumeTests` and `MigrationTests` use the shared container. The first makes its products once for its two
tests and empties the tables afterwards. The second works in a database of its own and drops it. What either adds to
the suite's duration is seen in the first run; the roadmap's row on that duration is due before PR 8.

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 186 (Application.Tests), 956 (IntegrationTests) and 77 (BrowserTests), each with
  Failed: 0 and Skipped: 0
- Human only, on the committed code and before the security review: the migration on the development database, then a
  look at the list. A search in several spellings, the order by name, and the pager. The 69 sample products do not show
  the Turkish order, because their names have the same order by both rules, and they do not reach the end of the list.
  The tests have both. The command for the migration, with `ENVANEX_CONNECTION_STRING` set:
  `dotnet ef database update -p src/Envanex.Infrastructure -s src/Envanex.Web --context EnvanexDbContext`

## Pipeline and order

1. The documents: this plan, the ADR's draft, and in the roadmap what is decided and not what has yet to be shown:
   7b2b's status, this part's row, and which part closes each gap. Then the plan review.
2. The answers to that review, in a commit of their own that brings the review along. No second plan review runs. Some
   of the answers are code, so the code review checks all four beside it.
3. The code in a commit of its own, validated.
4. If every test passed there, a documents commit records it: the closed gaps leave the roadmap's table, and CLAUDE.md
   says that a text column names its collation.
5. The code review of the whole branch, with its `Range:` from `git merge-base main HEAD`. There is one phase, so this
   is the phase's review and the PR-end review in one. Its second round reads what the answers to the first one changed.
   Then the db-review of the same head.
6. The human applies the migration to his development database and looks at the list, which may start while the reviews
   run. Then `/security-review`, and he sets its verdict.
7. The three new reviews in one commit; then the tester; then `/gate` and `/pr`.

A change that a review asks for under `src/Envanex.Infrastructure/` sends the db-review round again.

7b's one journal entry comes after 7b5 (the 7b1 plan, Pipeline and order).

## Plan review response

Answers `thoughts/shared/reviews/2026-12-27_feat-pr7b3-turkish-text-plan-review.md`, NEEDS_REVISION on `f2d76fc`.

| Required change | Answer |
|---|---|
| 1, the five mistakes that were a 500 | The test sends "Code" now, which was a 500 on `main`. The row in What checks it stays |
| 2, what a search costs | Measured adds the two statements up, and so will the roadmap's row, which comes with the outcome |
| 3, `select` and `totalSummary` with a field of the allowlist | Both are refused, in the guard's test and on the endpoint. The counts follow |
| 4, an operation with a capital I | The review was right: the loader lowers an operation by the host's culture, and under `tr-TR` the author got the 500, on `main` too. The guard takes an operation in small letters only (Decision 7) |

Its observations, by its own numbers:

- Taken up in the code: O11, the test records what the parser asks for. O12, an object is no value of a condition. The
  loader would have answered with no rows. Beside it, the four operations on texts refuse a number and a `null`.
- Taken up in the text: O1 (How the change arrives), O2 (Queries), O3 and O4 (Migration, ADR 0011, a comment in
  `TurkishTextTests`), O5 (Decision 8), O6 (ADR 0011), O10 and O14 (What earlier plans ask of this part), O13 (What
  checks it), O15 (the commands in Validation and in Rollback notes).
- O7 to O9 ask for nothing.

## Code review response

Answers `thoughts/shared/reviews/2026-12-28_feat-pr7b3-turkish-text-code-review-branch.md`, NEEDS_REVISION on `21c6a6b`.
It asked for one thing, F1: to settle where the groups of a closed last group are paged.

In the database, as the comment in the test says. For one level of groups the loader leaves the paging to the query
(`remotePaging` in `DataSourceLoaderImpl.LoadAsync`, read at 5.1.0). The author had the test's second request translated
by the package's own code and EF Core's SQL Server provider. This is what they send:

```sql
SELECT COUNT(*) AS [I0], [u].[Name] AS [I1]
FROM [Products] AS [p]
INNER JOIN [UnitOfMeasures] AS [u] ON [p].[UnitOfMeasureId] = [u].[Id]
GROUP BY [u].[Name]
ORDER BY [u].[Name]
OFFSET @p ROWS FETCH NEXT @p ROWS ONLY
```

So the comment stays. `Datasource_GroupsPageByPage_ShouldReturnEachGroupOnceWithItsNumberOfRows` looks for that `OFFSET`
now, and a later version of the package cannot change it unseen. With two levels of groups the loader does read every
group and pages them itself. The allowlist keeps those few: a unit's name, and whether a product is active.

| Finding | Answer |
|---|---|
| F2, what a DevExtreme grid can still group by | Nothing reads through the datasource (Decision 8). What it refuses stands in Decision 7 |
| F4, which words between two filters mean "and" | It is so: the loader looks for "and" or "&" anywhere in the word (`FilterExpressionCompiler.CompileGroup`). The comment and Decision 7 say it now |
| F6, a saved name keeps what nobody sees | Decision 10 says it, and the roadmap has a row |
| F7, such characters beyond U+FFFF | Decision 10 says it |
| F9, a list exactly as long as its pages, and the mark on page 501 | Taken up. 10,020 products of `LargeCatalogue` are active now, where 10,010 were |
| F10, a screen reader does not announce the sentence | 7b5, where the human tries a real one |
| F11, two units of one name | Five now |
| F13, one column of seven, and no index | The migration test compares every collation and every index with what was there before |
| F14 to F17, four sentences | The roadmap, CLAUDE.md and the comment in `TurkishTextTests` say it more exactly |
| F18, whether the `Id` that the loader adds goes the way of the code | It does. By name and turned round, the same provider sends `ORDER BY [p].[Name] DESC, [p].[Code] DESC, [p].[Id] DESC`. What the index makes of it is the db-review's to judge |
| F3, F5, F8, F12 and F19 | They ask for nothing |

Nothing in the app changed with these answers but the comment of F4. The author broke three things to try the new
checks, the condition of the sentence, the order of the units and the package's paging of groups, and each time a test
noticed. The questions that the migration test asks now were put to the public server before the migration, after it and
after the way back. The first answer and the last were the same.

## Rollback notes

Revert the squash commit. The columns may keep their collations, because the older code runs on them. To take them
back as well, run this before the revert, with `ENVANEX_CONNECTION_STRING` set. No row is lost either way.

`dotnet ef database update InitialSchema -p src/Envanex.Infrastructure -s src/Envanex.Web --context EnvanexDbContext`
