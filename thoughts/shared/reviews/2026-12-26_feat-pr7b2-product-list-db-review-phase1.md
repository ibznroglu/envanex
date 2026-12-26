Verdict: DB_APPROVED
Reviewer: db-reviewer
Scope: thoughts/shared/plans/2026-12-25_pr7b2-product-list.md phase 1
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..c0c15c1af4299c2de0b83fed93ae709ce3b101b9
Head: c0c15c1af4299c2de0b83fed93ae709ce3b101b9

## Findings

Read: the plan in full (Queries :191-214, Decisions 6 and 7 :119-128, Rollback :512-515). Part 3 of
TestResults/7b2-v3.patch for Application and Infrastructure (:454-1055, :3293-3303). In the working tree:
ProductReadRepository.cs, the three SampleData files, Infrastructure DependencyInjection.cs, ProductConfiguration.cs,
UnitOfMeasureConfiguration.cs, EnvanexDbContext.cs, both converters, both conventions, the InitialSchema migration and
the model snapshot, Product.cs, UnitOfMeasure.cs, Money.cs, Currency.cs, Quantity.cs, Result.cs,
GetProductListQueryHandler.cs, IProductReadRepository.cs, ProductListDto.cs, ProductListAddress.cs,
UseCaseInvoker.cs:60-156, Program.cs:227-234, appsettings.json, ProductPageTests.cs, SampleCatalogueSeederTests.cs,
EnvanexWebApplicationFactory.cs, SqlServerFixture.cs (container, migration, reset) and BrowserFixture.cs. Also roadmap
:192-229, and on Learn: EF Core "Using Transactions" and the SQL Server provider's function mappings.
The working-tree files match Part 3 line for line. That the tree equals c0c15c1 is the caller's statement;
`git diff --quiet c0c15c1` settles it. Nothing was run. Every claim below about translated SQL, plan shapes or
runtime is from reading and is UNVERIFIED unless a test pins it. `dotnet test tests/Envanex.IntegrationTests --filter
"FullyQualifiedName~ProductPageTests|FullyQualifiedName~SampleCatalogueSeederTests"`, with
`Microsoft.EntityFrameworkCore.Database.Command` logged at Information (event 20101), settles the statements. Actual
plans on 7b3's volume settle their shapes. The caller's report that both classes passed on SQL Server 2022 is not my
evidence.

No finding needs a change before the merge. Points 1 to 6 hold at this scale. O1 to O5 at the end are observations.

**1. GetPageAsync: every order translates by reading, and every order is total.**
- The five orders key on entity members before the projection (ProductReadRepository.cs:68-74, :88-96): `Code`,
  `Name`, `ListPrice_Currency` then `ListPrice_Amount`, the unit's `Name`, and `ReorderPoint`. None of them names a
  member of a converted value, which is what the comment at :68-69 avoids. The two converted keys sort by their stored
  values. The currency sorts by its code (EUR, TRY, USD), which is Decision 6's "by currency first". The reorder point
  sorts by its decimal, because `QuantityConverter` maps a value to itself (QuantityConverter.cs:8-10).
- Every order ends on `Code` (:99-100). `IX_Products_Code` is unique (ProductConfiguration.cs:16;
  InitialSchema.cs:77-81) under the column's collation, and the ORDER BY compares in that same collation. So no two rows
  can tie, and OFFSET/FETCH pages are disjoint and complete. The tie-break is ascending in both directions, which is
  still total. ProductPageTests.cs:55-79 pins all five orders both ways. :128-156 reads 21 equal names in three pages
  and finds each product once.
- Sorting by `Code` repeats the key (:90 and :100). That is harmless whether EF drops the repeat or sends it.
- An undefined `ProductSortField` throws at :95 after the count at :81 has already run. The address maps `sort` through
  an allowlist (ProductListAddress.cs:158-172), so only a typed caller could send one (code review O13). No data risk.

**2. The count covers the same rows as the page.**
- Both come from one `rows` (:70-79), with the same predicates and the same inner join. The join neither drops nor
  doubles a product: `UnitOfMeasureId` is a required foreign key, with Restrict, to the units' primary key
  (ProductConfiguration.cs:20-24; InitialSchema.cs:69-74). The early return (:83-86) answers a page past the end from
  the count alone.
- The currency filter compares the stored code with a parameter that the converter writes. The handler has already
  refused an unknown code (GetProductListQueryHandler.cs:30-33), so `.Value` at :64 cannot throw on that path.
- The count and the page are two statements without a common snapshot, so a write between them can make one answer
  disagree with itself. plan:193-195 records this, and it is acceptable for a read-only list.

**3. Money and quantities stay exact on the way to the DTO.**
- Amount: a scalar of the `Money` complex type with no converter, stored as `decimal(18,4)`
  (MoneyComplexTypeConvention.cs:17-19; snapshot :61-63). It is read straight into `ListPriceAmount` (:109).
- Reorder point: `decimal(18,6)` (EnvanexDbContext.cs:31-33; snapshot :45-47). It is materialized through
  `Quantity.Of`, which rounds to six places, half to even (Quantity.cs:16-25). For any value that column can hold, the
  rounding changes nothing. `.Value` then runs on the client (:111).
- Currency: `nvarchar(3)` (EnvanexDbContext.cs:35-37; snapshot :65-68). It is materialized through `Currency.Of`
  (Currency.cs:16-31), which trims, upper-cases and checks the three codes, so a code the domain wrote comes back
  unchanged (:110).
- `ProductListDto`'s two numbers are `decimal` (ProductListDto.cs:15, :17). No `float`, `real` or `money` appears on
  the way. ProductPageTests.cs:112-124 reads 0.0185 USD back. SampleCatalogueSeederTests.cs:55-75 compares all 69
  seeded rows with the catalogue by value, including the four-place price and the fractional reorder point.
- The `.Code` and `.Value` member accesses run on the client in the final projection, after Skip/Take, and nothing is
  composed over them. `GetAll` and `GetByIdAsync` already use the same projection on `main`.
- Pre-existing, not part of this phase: both converters throw on a value the domain refuses, such as a negative
  quantity or a fourth currency (Result.cs:46-48), and the columns carry no CHECK constraint. One such row, written
  outside the app, would fail every list page that reads it, as a bug rather than as "unavailable". The app itself
  cannot write such a row.

**4. The search: how the typed text reaches LIKE, and what it costs.**
- The path: the address trims the text and drops a blank one, but sets no length limit (ProductListAddress.cs:81,
  :176). The handler trims again. Above 200 characters (`Product.NameMaxLength`) it returns an empty page without
  asking the database, and it passes a blank text as no search (GetProductListQueryHandler.cs:35-44). The repository
  then builds `Code.Contains(search) || Name.Contains(search)` (:54).
- The text reaches SQL Server as a parameter, because it is a captured local. So there is no injection, and the plan
  cache holds a bounded number of plans whatever is searched. Learn's mapping table gives `Contains` as
  `LIKE N'%' + @value + N'%'` and does not show the escaping. Whether EF builds a `LIKE … ESCAPE` pattern or uses
  `CHARINDEX` is UNVERIFIED; the command log settles it. The meaning is pinned either way: `%` finds only the row whose
  name contains one, and `_` and `[a-z]` find nothing (ProductPageTests.cs:86-89). Typed text is matched as text. The
  plan review's O2 asked for the `[` case, and :89 now has it.
- The cost: given the escaping that :86-89 pins, only the leading and trailing `%` act as wildcards, so no text can make
  LIKE backtrack. A search costs two scans per page, one for the count and one for the rows. Each row compares up to
  50 + 200 characters, in the default collation, against at most 200 typed characters plus their escapes.
- Cancellation: the token the query gets is linked to the 15 s deadline and to the caller's token, and each call gets its
  own scope (UseCaseInvoker.cs:85-88, :150-156). So a search that a newer one replaces, or that runs past the deadline,
  is also cancelled on the server, not only abandoned by the page. This is by reading: SqlClient sends an attention when
  a command is cancelled. UNVERIFIED.
- This is acceptable at 69 rows. A pattern that starts with `%` cannot seek a B-tree index at any volume, so 7b3's
  choice is between a scan and full-text or n-gram indexing (roadmap :211).
- Unusual texts. Each is harmless and each is UNVERIFIED (O2, O3):
  - The escape character `\` has no test.
  - A character that the default collation gives no weight, and that `Trim()` keeps (U+200B, for example), may match
    every row.
  - The handler's comment says a longer text is "longer than any code and any name, so nothing can hold it" (:37-41).
    That is true of ordinal text. Under a linguistic collation, ignorable characters and expansions (ss against ß) can
    let a longer pattern match a shorter name. The shortcut errs toward "nothing found", and it keeps the cost bounded.

**5. GetFiltersAsync: its bound, its order, and the EXISTS.**
- Units: `EXISTS (SELECT 1 FROM Products WHERE UnitOfMeasureId = u.Id)` (:129) returns each unit once, however many
  products it has; a join would need DISTINCT for that. `IX_Products_UnitOfMeasureId` (snapshot :76;
  InitialSchema.cs:83-86) serves it, either as a seek per unit or as a scan of that narrow index (shape UNVERIFIED).
- The order is by name, then code (:130-131). The code is unique (InitialSchema.cs:93-97), so the order is total, and
  `TOP(100)` (:133, a constant) cuts the same rows on every read.
- The bound is silent: the DTO cannot tell 100 of 100 from 100 of more, and a unit beyond the bound can only come in
  through the address. Code review finding 12 covers what the select shows then. The EXISTS ignores `IsActive`, which
  matches the list, since the list shows inactive products too.
- Currencies: `SELECT DISTINCT ListPrice_Currency` over the whole table (:136-140), a scan each time the filters are
  read. The result is bounded by the domain's three codes, not by the query, and it is sorted ordinally on the client
  (:142). Acceptable now (plan:203; roadmap :211).

**6. The seeder: a second boot, a boot beside another one, and a failed boot.**
- Second boot: two reads, then a save with nothing in it, which sends no command. The units are read by code, at most
  9 of them (:41-44), through a seek on `IX_UnitOfMeasures_Code` with a lookup per row. The product codes, at most 69
  (:53-57), come through `IX_Products_Code`, which covers the projection. The second boot leaves nothing behind. A
  sample deleted outside the app (`src/` has no delete path) comes back with a new id, and
  SampleCatalogueSeederTests.cs:98 pins that.
- Rows a user has edited: the seeder only adds (:49, :73), and nothing in it updates or deletes. The edited price
  survives the second boot (SampleCatalogueSeederTests.cs:88, :99). The unit read is tracked, though (:42, no
  `AsNoTracking`). So "changes none that exists" holds because change detection finds those units unchanged (they have
  no converted property), not by construction (O4).
- Failed boot: there is one `SaveChangesAsync` (:76). By default, all changes of one call are applied in one
  transaction, and a failure rolls them all back (Learn, Using Transactions). So a failed boot leaves nothing: no unit
  without its products, and no partial set. The host then does not start, because Program.cs:232 is unguarded; the
  identity seeding at :229 is unguarded the same way, on purpose. No test makes a save fail (O3). A later version with
  two saves would pass every test and would leave the units behind on a failure. The next boot would still complete
  the set, so that would be untidy, not wrong.
- A boot beside another one: both boots can read a code as missing. Each code is unique-indexed, so one boot commits,
  the other's transaction rolls back whole, and that boot fails. Its next boot finds nothing to add (plan:211-214;
  SampleCatalogueSeeder.cs:20-24). By reading, the loser may also end as a deadlock victim (1205) rather than on the
  index (2601), because each host inserts in the order of its own keys. The outcome is the same. UNVERIFIED:
  `xml_deadlock_report` from the `system_health` session during two concurrent boots settles it. No interleaving
  leaves duplicate or partial data.
- Code matching: the reads compare codes in the column's case-insensitive collation, while the dictionary (:42-46) and
  `ExceptBy` (:59) compare them ordinally. The two agree because the domain upper-cases every code (Product.cs:83;
  UnitOfMeasure.cs:57) and nothing ever changes a code. A row written outside the app, with a code that differs from
  a sample's only by case, would make every boot fail while the switch is on. The read finds that row, the ordinal check
  does not, and the insert meets the index (O4).

**7. Checklist.**
- Money is `decimal(18,4)` and quantity `decimal(18,6)`; no `float`, `real` or `money`. Unchanged (point 3).
- Every aggregate root has `RowVersion`, by convention (AggregateRootConvention.cs:15-35; snapshot :49-52, :107-110,
  :141-144).
- Nullability: no mapping change. Every DTO field is required, and every column the new reads take is NOT NULL
  (InitialSchema.cs:18-24, :56-64).
- Unique constraints: product, unit and warehouse codes (InitialSchema.cs:77-81, :93-103). Points 1, 5 and 6 rely on
  the first two.
- Foreign keys: explicit, Restrict, no cascade (ProductConfiguration.cs:20-24; UnitOfMeasureConfiguration.cs:21-25).
- Immutability: there is no ledger yet, and nothing here updates.
- Migrations: none, and no mapping file changes. Part 3's Infrastructure diffs are only at patch :683, :704, :835,
  :954, :972 and :3293, and none touches Domain. No drift, UNVERIFIED: `dotnet ef migrations
  has-pending-model-changes -p src/Envanex.Infrastructure -s src/Envanex.Web --context EnvanexDbContext` settles it.
- Indexes: the plan's table (plan:197-203) is correct row by row. Two reads are missing from it, and both are covered:
  - the unit filter (:76-79), which can seek `IX_UnitOfMeasures_Code` and then `IX_Products_UnitOfMeasureId`;
  - the seeder's two reads, seeks on the unique code indexes.
- The status and currency filters are residual predicates on the scans. The scans are acceptable now: 69 rows, a page
  of 20, two statements per page, each cancelled at 15 s or when replaced. 7b3 owns the measurement, on a volume made
  for it (roadmap :211-213).
- N+1: none. No navigation exists, and the one join is explicit.
- `IQueryable`: the two new methods return DTOs (IProductReadRepository.cs:9-10). `GetAll` (:8) belongs to the
  datasource and is unchanged.
- `AsNoTracking`: on both new reads (:50, :128, :137). No projection holds an entity, and by reading the operator
  applies to the whole query, the joined units included.
- `DataSourceLoader`: untouched (Decision 6). Outbox, or an external call inside a transaction: none.

**Observations** (no change asked):
- O1, for 7b3: the tie-break on `Code` stays total only while the ORDER BY compares codes in the collation that
  `IX_Products_Code` enforces. A sort that uses `EF.Functions.Collate` with another collation could tie two codes that
  the index keeps apart, for example an accent-insensitive collation and two codes that differ only by an accent. A
  product could then appear on two pages, or on none. Keep the column and the order on one collation, or end the order
  on `Id`.
- O2, for 7b3's collation: the two search effects in point 4. A weightless character may match every row, and a longer
  pattern could match a shorter name. `SELECT COUNT(*) FROM Products WHERE Name LIKE N'%' + NCHAR(8203) + N'%'` on the
  dev database settles the first.
- O3, tests that would turn reading into evidence:
  - In `ProductPageTests`, a search for `\`.
  - In `ProductPageTests`, a search for the whole 76-character name of `KLP-W4-40-60`, which is longer than the `Code`
    column. By my reading, EF sends a value longer than the column's type widened rather than truncated, but no test
    runs such a search against SQL Server.
  - In `SampleCatalogueSeederTests`, a boot whose save fails. For example: raw SQL inserts a product with a sample's code
    in small letters, and the test asserts that the boot throws and that no sample unit was added. That would pin
    Decision 7's single transaction and the failure mode of point 6.
- O4, seeder hardening: `AsNoTracking()` on the unit read (SampleCatalogueSeeder.cs:42) would make "changes none that
  exists" hold by construction.
- O5, for the operator, while the switch is on:
  - A sample deleted outside the app returns at the next boot.
  - Sample products attach to whatever unit already holds a sample unit's code in that database, for example an
    existing `MT` that means something else.
  - Sample rows carry no marker, so after the switch has been on in a real installation, only the code list identifies
    them. plan:127-128 and :512-515 already say most of this.

## Required changes

None. O1 and O2 go to 7b3. O3 and O4 are optional and can come in any later phase. O5 is a note for whoever turns the
switch on.
