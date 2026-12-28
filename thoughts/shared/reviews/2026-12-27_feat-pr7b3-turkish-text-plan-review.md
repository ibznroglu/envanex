Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-12-27_pr7b3-turkish-text-and-datasource.md phase 1
Range: 74000fcb875f19aaf13aa007e642f25cd9bc966e..f2d76fc16b1d0dc54d6c6d106c91e14320b1fa77
Head: f2d76fc16b1d0dc54d6c6d106c91e14320b1fa77

Paths are relative to the repository root. In this file:
- "plan" is thoughts/shared/plans/2026-12-27_pr7b3-turkish-text-and-datasource.md.
- "patch" is TestResults/7b3.patch, which git does not track. Part 2 starts at :450 and part 3 at :2502.
- "R3" is thoughts/shared/research/2026-11-05_pr7-ui-and-data-architecture.md.
- "main" is the tree at 74000fc.

No shell was available, so nothing was built or run. Every claim about runtime, library behaviour or the measurements
is marked UNVERIFIED.

## Findings

### Findings behind the required changes

**F1 (R1). plan:212: one of the "five mistakes of a client that were a 500" was a 400 on main.**
- The theory sends `filter=["code","like","A"]` (patch:1872).
- On main that request got a 400:
  - The allowlist is `FrozenSet.Create("Code", …)` with the default comparer, which is ordinal
    (src/Envanex.Web/Controllers/ProductsController.cs:34-35). The guard keeps that comparer
    (src/Envanex.Web/DataSource/DataSourceGuard.cs:36).
  - `FindDisallowedFilterField` therefore returns `code` at :203, and the answer is `DataSource.DisallowedFilterField`.
  - The roadmap row that this plan closes says the same thing: "a real grid sending `code` would get 400 on every sort and
    filter" (docs/roadmap.md:218).
- By reading, the other four cases were 500s on main:
  - `sort=[null]`: the loop at :76 dereferences the null entry.
  - `filter=["code"]`: the list has one element, so the walk checks nothing (:185, :214-225). R3:633-636 found the same.
  - `select` and `totalSummary`: main's guard does not read them.
- The test still protects the new operation check, because after the camelCase fix `code` reaches it. Only the record
  is wrong, or the input.
- Why it matters: "What checks it" is the record of what each test proves.

**F2 (R2). patch:2515 (part 3): by the plan's own numbers, the new roadmap row understates what a search costs.**
- The row says: "Its search reads every product …: 0.05 s for 12,000 products and up to 0.65 s for 100,000, as PR 7b3's
  plan measured it."
- A page of the list takes two statements: the count, then the rows. ProductListVolumeTests depends on that
  (patch:2187-2188).
- The plan measured both statements for a search (plan:126-127):
  - 12,000 products: 41–49 ms for the count and 45–53 ms for the page.
  - 100,000 products: 364 ms for the count, and up to 650 ms for the page when nothing is found.
- So one search costs about 0.1 s on 12,000 products. On 100,000 it costs about 0.37 s with many hits and about 1.0 s
  with none.
- Why it matters: the roadmap keeps this row as the basis for "both fit a catalogue of thousands", and as the trigger
  for revisiting that decision. Part 3 lands after the tests pass (plan:293-294).

**F3 (R3). plan:59: only half of U5's test for `select` and `totalSummary` is met.**
- U5 asks for "`select` and `totalSummary` requests, each with an allowlisted and a non-allowlisted field" (R3:631).
- Every case uses `RowVersion`, which is outside the allowlist (patch:1702-1703 and :1873-1874).
- R3's question 21 left two answers open: refuse both options, or allowlist their selectors. Under the second, a guard
  refuses only selectors outside the allowlist. Such a guard passes all of these tests. So no test holds Decision 7's
  choice to refuse both outright (plan:95-97; patch:1287-1297).
- The table row says that Decision 7 meets U5.
- Why it matters: the plan claims to meet a condition of one of its inputs, and it does not. And no test would notice
  if that decision were reversed.

**F4 (R4). Decision 7 (plan:87-97): an operation spelled with a capital I may pass the guard and then fail in the
loader. UNVERIFIED (library and host).**
- The guard accepts the ten operations in any case: `StringComparer.OrdinalIgnoreCase` at patch:1196-1198, checked at
  :1373.
- The loader may then fail on some of those spellings. This rests on my memory of DevExtreme.AspNet.Data's
  `FilterExpressionCompiler.CompileBinary`, not on 5.1.0's source:
  - It lowercases the operation with the current culture (`ToLower()`).
  - It throws `NotSupportedException` on a name that it does not know.
- Under tr-TR, any spelling with a capital I lowercases to a name the loader does not know. "CONTAINS" becomes
  "contaıns", and the same goes for "STARTSWITH", "ENDSWITH" and "NOTCONTAINS". The client would get a 500 for its
  spelling. That is the class of fault that Decision 7 removes.
- The culture is the host's:
  - The app sets none: src/ has no `UseRequestLocalization`, no `CurrentCulture` and no `InvariantGlobalization`.
  - src/Envanex.Web/Components/Products/ProductText.cs:5-9 already says that the thread's culture depends on the host.
  - Windows with Turkish regional settings would give tr-TR to the app and to the in-process test host alike.
- No test reaches this:
  - The 14 endpoint filters are all in lowercase (patch:1830-1843).
  - The only mixed spelling, `NotContains` (patch:1647), has no capital I, and that test calls the guard alone, so it
    never reaches the loader.
- Group words are safe, because "and" and "or" have no i.
- Either of two checks settles it:
  - Read `CompileBinary` in the 5.1.0 assembly.
  - Request `/api/products/datasource?filter=["name","CONTAINS","x"]` from a host whose
    `CultureInfo.DefaultThreadCurrentCulture` is tr-TR.

### Observations

**O1. plan:194-195: the list of things that "run for the first time" omits the collations themselves.**
- The trial did not use SQL Server:
  - It compared texts with SQLite and a copy of the Windows collation tables (plan:175-177).
  - It left out most of the Persistence folder (plan:179).
- So on the owner's machine, every expectation that depends on SQL Server's own `Turkish_100_CI_AS` and
  `Latin1_General_100_CI_AI` also runs against them for the first time:
  - the order and the 17 searches of `TurkishTextTests`;
  - the order in `UnitOfMeasuresApiTests`;
  - `ProductPageTests` under the new collations, for example `C-` → `C-3` (tests/Envanex.IntegrationTests/Persistence/ProductPageTests.cs:83),
    whose hyphen is now compared under `CI_AI`.
- The plan does not say whether `ProductPageTests` and `SampleCatalogueSeederTests` ran in the trial.
- Six search cases hold only if `Latin1_General_100_CI_AI` treats ı (U+0131) as i and I (patch:2427-2430, :2433-2434).
  ADR 0011:39 and `Collations.Search` (patch:622-625) both state that it does. UNVERIFIED. Either of these settles it:
  - `SELECT IIF(N'Civata' COLLATE Latin1_General_100_CI_AI LIKE N'%cıvata%', 1, 0)` on the test container;
  - `dotnet test tests/Envanex.IntegrationTests --filter FullyQualifiedName~TurkishTextTests`.
- A failure stops the step (plan:172-173), so this concerns the record and not the code.

**O2. plan:166: "The loader adds `Id` behind it". Nothing in the code makes it do so.**
- `ProductListDto` has no `[Key]`; src/ has no `KeyAttribute` at all.
- The controller sets neither `PrimaryKey` nor `DefaultSort`. Its one `LoadAsync` call is at ProductsController.cs:160.
- By my reading of the library (UNVERIFIED), it adds a key sort only from `[Key]` or from `PrimaryKey`.
- `Code` is unique, so the order is total either way, and no code is wrong here.
- To settle it, log the SQL of `sort=[{"selector":"name","desc":true}]` with `Microsoft.EntityFrameworkCore.Database.Command` at Information.
  The db-review reads that SQL anyway. If no `Id` appears, the row should not say that it does.

**O3. plan:150, ADR 0011:70-71 and the test comment at patch:2454-2455 say "the server's default".**
- A column that is altered without a collation takes the database's default. Learn, ALTER TABLE: "If you don't
  specify a collation, the column is assigned the default collation of the database".
- Azure SQL Database has no server collation at all (Learn, Collation and Unicode support).
- The outcome is right: `MigrationTests` asserts that the column gets its own collation back (patch:2065). Only the
  wording is wrong.

**O4. plan:154-155 credits `MigrateAsync` with more than it checks.**
- `MigrateAsync` compares the model with the snapshot only.
- Two tests hold that the migration does what the snapshot says: `EveryTextColumn_ShouldNameItsCollation` for the
  collations, and `APageByName_…` for the index.

**O5. plan:99: "a browser cannot (ADR 0008)" says more than ADR 0008 does.**
- ADR 0008 says that a browser *cookie* cannot. It also expects browser clients that hold a bearer token, "including
  the DevExpress showcase"
  (docs/adr/0008-policy-based-authorization-two-authentication-schemes-and-the-demo-account.md:82, :174-176).
- The rest of Decision 8 is true:
  - ADR 0006:97-109 gives the same reason: converters are registered by type, the fix is complex types, and it most
    likely needs a migration.
  - The code still gives the loader `p.ReorderPoint.Value` and `p.ListPrice.Currency.Code`.

**O6. Focus 2: ADR 0011 and Decisions 1–2 agree with how the domain writes names and codes.**
- Codes are stored as `Trim().ToUpperInvariant()` (Product.cs:83, UnitOfMeasure.cs:57). `Latin1_General_100_CI_AS`
  pairs i with I, as the invariant culture does.
- Names are stored as typed, compared by Turkish rules, and have no unique index.
- Three small points, none of them a contradiction:
  - ADR 0011:17 says a code "could only be found in capitals". By Turkish rules "vıda-8" would find it too.
  - ADR 0011:44-46 says that the names of tables and columns follow the database's collation. On Azure SQL Database
    they follow a `CATALOG_COLLATION` instead, which is chosen separately when the database is created (Learn,
    Database identifiers). The docs differ on its default (UNVERIFIED). The trap is real on SQL Server, where the
    development and test databases are.
  - The invariant culture leaves İ and ı as they were typed (UNVERIFIED .NET behaviour; R3:582-588 asked for a test of
    it). So "VİDA-8" and "VIDA-8" remain two codes under `Latin1_General_100_CI_AS`, as they are under today's
    default. This is not new, the search finds both, and the ADR claims nothing that depends on it.

**O7. Focus 2: no query compares, joins or concatenates a name with a code.**
- Joins are on ids: `GetAll` and `GetPageAsync` in ProductReadRepository, and the self-join in
  UnitOfMeasureReadRepository.
- Codes are compared with parameters: ProductRepository.cs:29, UnitOfMeasureRepository.cs:28, and the list's unit
  filter.
- The seeder's `Contains` becomes `IN` with one parameter per code, which is EF Core 10's default (Learn, EF Core 10
  breaking changes). So no OPENJSON column meets a code column.
- The search names its collation on both sides (patch:649-652).
- ADR 0011:64-66 holds.

**O8. Focus 3: every order stays total, and the Queries table (plan:161-165) is true of the code.**
- Each order ends on a unique key:
  - The list ends on `Code`, in the direction of the field (patch:665).
  - The units go by name, then code, with `TOP(1000)` (patch:687-689).
  - The filter's units go by name, then code.
  - The datasource gets `Code` unless some spelling of it is already there, in the direction of the key before it
    (patch:1314-1326).
- The claim at :164, that a search's count reads the new index, agrees with the plan's numbers: 263 pages for the count
  and 263 for the index (plan:126, :129).
- Decisions 3 and 5 agree with the Measured table: 20–49 ms, up to 412 ms, and 52,000 pages.

**O9. The Migration section (plan:134-155) is true of the patch.**
- The migration changes the seven columns and then creates the new index. `Down` drops the index first.
- The rollback goes to `InitialSchema`, the only earlier migration.
- The docs disagree on whether automatic statistics block a change of collation; ALTER TABLE says they are dropped.
  The control at patch:2048-2056 makes the test meet that case on a table with rows.

**O10. U5's index test is only half there.**
- U5 asks for "an index test against the schema … plus an actual plan at seed volume" (R3:625).
- `APageByName_…` (patch:2133-2142) counts the pages the query reads, which shows that the index exists and is used.
- No schema test pins the index, and the plan's table does not say that `APageByName_…` takes its place.

**O11. `EveryOptionThatTheLibraryReads_…` (patch:1687-1697) reads only the parser's public constants.**
- An option that the parser reads without a public constant would pass unseen.
- Recording the names that `DataSourceLoadOptionsParser.Parse` asks its callback for would catch that too.
- As written, it meets R3:638-639.

**O12. Focus 4: the other forms of filter, sort and group.**
- A JSON object as a condition's value (`["code","=",{}]`) is not refused, because `CheckFilter` refuses only a list in
  that position (patch:1363). It is UNVERIFIED what the parser makes of it, and whether the loader converts it or
  throws. One endpoint case settles it.
- The patch (:1233-1267, :1346-1447) and its tests (:1618-1682) refuse everything else that I read, as Decision 7
  says:
  - a sort or a group that is null or has no selector;
  - a group interval, and an expanded last group;
  - an empty or nested filter, and a negation or condition the loader does not read;
  - a trailing word, and "and" mixed with "or";
  - a field outside the allowlist anywhere in the tree.
- plan:93-94 says a sort entry without a selector was already a 400. That agrees with main by reading, if
  `FrozenSet<string>.Contains(null)` returns false (UNVERIFIED). Either way, patch:1622 holds the new code to it.

**O13. plan:207: `TheLastPage_…` does not check the pager when no products are left over.**
- For the active products (patch:2168-2170), the test checks the range and that the sentence is absent.
- The row says "neither", which includes the pager.
- With 10,010 products the pager stops at page 501 anyway, so only the wording is off.

**O14. plan:9-10 names R3's questions 16 to 28 as inputs. The table answers 16, 20–23, 25 and 28.**
- 17–19 were inputs of 7b2 (thoughts/shared/plans/2026-12-25_pr7b2-product-list.md:16).
- 24, 26 and 27 were settled in 7b2, by `ProductText` and the sample catalogue.
- One line in the table would account for the rest.

**O15. Checks that hold.**
- Files (plan:218-250) match the patch's files, and no other file is needed. The controller answers any refusal with
  its message.
- The signatures, the five new error codes and `Collations` match the patch (:610-625, :678, :1196-1297, :1530).
- Test counts:
  - Application: 183 + 3 = 186.
  - Integration: 822 + 125 = 947, made of 61 + 33 + 21 + 3 + 2 + 2 + 1 + 1 + 1.
  - Every test named in "What checks it" exists in the patch, and `DataSourceGuardTests` has 12 tests with 61 cases.
- Test isolation:
  - `LargeCatalogue` resets the tables before and after its tests (patch:2214-2234).
  - `MigrationTests` works in a database of its own and drops it.
  - No new configuration reaches a test host.
- Validation (plan:279-286) matches CLAUDE.md, with two notes on the human's steps:
  - The `dotnet ef database update` at plan:284 and the rollback at plan:308 need CLAUDE.md's full form:
    `-p src/Envanex.Infrastructure -s src/Envanex.Web --context EnvanexDbContext`, with `ENVANEX_CONNECTION_STRING`
    set.
  - The pinned dotnet-ef is 10.0.11 (.config/dotnet-tools.json:6), while EF Core is 10.0.16
    (Directory.Packages.props:17-18). That should give a version warning and nothing more (UNVERIFIED).

## Required changes

1. **plan:212 (F1).** Make the row true, in one of two ways:
   - Say that four of the five were a 500. The fifth, an unknown operation, was a 500 for `Code`, and a 400 for `code`
     only because main did not know that spelling.
   - Or change patch:1872 to `filter=["Code","like","A"]`, which was a 500 on main, and keep the row.
2. **patch:2515, part 3 (F2).** Give a search's cost as plan:126-127 measured it, in one of two ways:
   - The count and the page together: about 0.1 s for 12,000 products; for 100,000, about 0.4 s with many hits and
     1 s with none.
   - Or name the two statements, each with its own times.
3. **plan:59 and the tests (F3).** Do one of two things:
   - Add an allowlisted case to each refusal, both in `Option_ThatTheEndpointDoesNotServe_ShouldBeRefused` and in the
     endpoint theory. For example `select=["Code"]` and
     `totalSummary=[{"selector":"ListPriceAmount","summaryType":"sum"}]`. Then update the counts at plan:210,
     :265-267 and :281.
   - Or say in the row that U5's allowlisted half is not taken, and why.
4. **Decision 7 (F4).** Settle how the loader lowercases an operation, and record the answer in Decision 7.
   - If it uses the current culture, do one of two things:
     - Compare operations ordinally in the guard; DevExtreme clients send them in lowercase. Move
       `["Name","NotContains","a"]` (patch:1647) to the refused forms, and add a case with a capital I, such as
       `["Code","CONTAINS","A"]`.
     - Or keep any case, and add an endpoint test that runs under tr-TR and answers 200.
   - If it lowercases invariantly, record that as the reason the guard takes operations in any case.
