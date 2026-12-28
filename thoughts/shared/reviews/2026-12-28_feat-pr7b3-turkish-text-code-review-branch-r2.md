Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: 74000fcb875f19aaf13aa007e642f25cd9bc966e..e26d21902f2d4fa8a537186bc4325425153e3b50
Head: e26d21902f2d4fa8a537186bc4325425153e3b50

## Findings

This is the second round. Paths are relative to the repository root.
- "plan" is thoughts/shared/plans/2026-12-27_pr7b3-turkish-text-and-datasource.md.
- "the first review" is thoughts/shared/reviews/2026-12-28_feat-pr7b3-turkish-text-code-review-branch.md.
- "the patch" is TestResults/7b3-r5.patch.

Line numbers are the head's. I had no shell, so nothing was built, run or queried. Every claim about how DevExtreme.AspNet.Data, EF Core, Shouldly, Radzen or SQL Server behave is marked UNVERIFIED. The build, the format check and the counts 155/186/956/77 come from the caller's report, not from evidence of mine.

### What this round read, and what rests on the first review

- **Read and judged.** Parts 1 and 2 of the patch, each against its file at the head:
  - Part 1 (patch:9-219): the comment at src/Envanex.Web/DataSource/DataSourceGuard.cs:278, and ProductsDatasourceTests, UnitOfMeasuresApiTests, MigrationTests, ProductListVolumeTests and TurkishTextTests.
  - Part 2 (patch:222-382): the plan, docs/roadmap.md and CLAUDE.md.
  - Both parts match the files at the head line for line.
- **Read only to judge those lines, and not judged again.** ProductsController.cs, DataSourceLoadOptionsModelBinder.cs, the rest of DataSourceGuard.cs, Infrastructure/DependencyInjection.cs, ProductReadRepository.cs, the migration 20261227185506_TextCollationsAndProductNameIndex.cs, ProductList.razor, GetProductListQueryHandler.cs, Product.cs, UnitOfMeasure.cs, Warehouse.cs, the fixtures, ProductPagesTests.cs:104-130 and TurkishTextTests.cs:105-138.
- **Rests on the first review.** Everything else on the branch:
  - All code under src except the one comment.
  - The migration's DDL and ADR 0011.
  - The guard's logic (F3), the orders (F5), the pager (F8), and the isolation of the volume and migration tests (F12).
  - The test counts, and the plan review's R1 to R4.
  - Part 3 of the patch was not read. It is for the db-review.

### Question 1: F1, and the Code review response

- **F1 is met.** This depends on the caller's report that the suite passed on SQL Server 2022. I could not run the test.
  - ProductsDatasourceTests.cs:366-384 asks for the second page once more, through the loader itself. It does so in a context that logs `RelationalEventId.CommandExecuted`, which is what EF Core sent to the server.
  - It asserts one statement that holds both `GROUP BY` and `OFFSET`. If the test passed, the statement has an OFFSET, the required change falls away, and the comment at :340 stays true. The comment is now held by a check.
  - The answers through the endpoint (:358-359) hold what the paging means. They would fail if rows were paged instead of groups, or if a page were paged twice. The statement check holds where the paging happens. Together they settle it for one level of groups.
  - The plan did both of the ways that the first review offered: it read `DataSourceLoaderImpl` and it logged the statement (plan:392-394).
- **"For one level of groups the loader leaves the paging to the query" (plan:392-393). UNVERIFIED, but consistent.**
  - From memory, later versions of `DataSourceLoaderImpl.LoadAsync` take `remotePaging = Context.HasPaging && Context.Group.Count == 1`. My F1 in the first round came from an older version.
  - The same condition supports "With two levels of groups the loader does read every group" (plan:406-407).
  - "The allowlist keeps those few" is true whatever the depth. There are two group fields (ProductsController.cs:42-43), so the groups are at most the distinct unit names times two.
  - To settle the library claim, read `DataSourceLoaderImpl.cs` at the 5.1.0 tag.
- **The answers to the other findings (plan:409-421).**
  - **F2: true.** Decision 8 (plan:107-111) says that nothing reads through the endpoint. Decision 7 (plan:104-106) records that an expanded last group is refused. F2 asked for one sentence once a client is scheduled, and none is: docs/roadmap.md:224 keeps a DevExpress client on a branch that is never merged.
  - **F4: true of the guard.** DataSourceGuard.cs:278 and Decision 7 (plan:101-102) now say the same.
    - That the loader matches `and|&` ignoring case in `FilterExpressionCompiler.CompileGroup` is UNVERIFIED, but it agrees with my memory.
    - The difference cannot be reached, because the guard lets only "and" and "or" through (:279, :311-315).
  - **F6: true.** Decision 10 (plan:117-120) holds:
    - Product.cs:83-84 and :153 save a code as `Trim().ToUpperInvariant()` and a name as `Trim()`.
    - Neither call drops a Format character. That `String.Trim` drops only white space is UNVERIFIED, but standard .NET.
    - The row is docs/roadmap.md:215, and UnitOfMeasure.cs:57-58 and Warehouse.cs:37-38 trim in the same way.
  - **F7: true.** GetProductListQueryHandler.cs:55 tests each UTF-16 unit. Both halves of a surrogate pair are `Surrogate`, so the Format characters beyond U+FFFF stay (plan:117-118).
  - **F9: true.** 10,020 products are active (ProductListVolumeTests.cs:145, with the summary at :122). The test asserts the exact edge (:77-79) and the mark (:70, :74).
  - **F10: true as stated.** The 7b1 plan gives 7b5 one pass with a screen reader (thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md:71, :193). See O5.
  - **F11: true.** There are five units of one name now (UnitOfMeasuresApiTests.cs:180-183, :192).
  - **F13: true,** for the names of the indexes and whether each is unique. See question 2 and O3.
  - **F14 to F17: true.** See docs/roadmap.md:98-99 and :214, CLAUDE.md:74-77, and TurkishTextTests.cs:95-96.
  - **F18: consistent with the code. UNVERIFIED for the loader.**
    - The guard turns the code round with the key before it (DataSourceGuard.cs:209).
    - From memory, the loader's `Utils.AddRequiredSort` gives the `Id` it adds the direction of the last key.
    - What the index makes of it is the db-review's to judge.
  - **F3, F5, F8, F12 and F19: true.** Each of them asked for nothing.
  - **"Nothing in the app changed ... but the comment of F4" (plan:423): true.** Part 1 changes one line under src, DataSourceGuard.cs:278. Nothing I read contradicts the author's trials (plan:423-426).

### Question 2: the changed tests

- **ProductsDatasourceTests.cs:364-384.**
  - **Is it the same question as the endpoint's second page? Yes, by reading, at this head.**
    - **The options are the same.**
      - The binder only runs `DataSourceLoadOptionsParser.Parse` on a new `DataSourceLoadOptionsBase` (DataSourceLoadOptionsModelBinder.cs:13-18).
      - For `group=[{"selector":"unitOfMeasureName","isExpanded":false}]&skip=2&take=2`, the guard keeps the group, Skip 2 and Take 2. Take is not 0, so the default at :164-167 does not apply.
      - The guard sets Sort to the tiebreaker alone, `Code` ascending (:178, :194-197). Every other option keeps its default.
      - The test's object (:374-380) has the same four values and the same defaults.
    - **The source is the same.**
      - It is the same `ProductReadRepository.GetAll()` (ProductReadRepository.cs:25-44) over an `EnvanexDbContext`.
      - The app registers that context with `UseSqlServer(connectionString)` and nothing else (DependencyInjection.cs:32-33). Its host gets the fixture's connection string (EnvanexWebApplicationFactory.cs:45).
      - The test adds only `LogTo` and omits the CancellationToken. Neither changes the SQL (UNVERIFIED, EF Core).
    - So the statement that the test logs is the statement that the endpoint sends for its second page. The comment at :364-365 is true. The copy is kept by hand, though (O1).
  - **Would each check fail if what it looks at broke? Yes.**
    - `ShouldHaveSingleItem` fails if the loader sends a second statement or none.
    - `GROUP BY` fails if the loader groups in memory.
    - `OFFSET` fails if the loader pages the groups in memory. FETCH is not checked (O2).
  - **Could it fail on another machine without a fault? No.** The text depends only on the pinned packages, and a context with no retry strategy sends one command for one load.
- **MigrationTests.cs:50-82.**
  - **Do the two statements see the seven columns and the index? Yes.**
    - The first statement (:77) reads every column with a collation in every user table of `EnvanexInUse`. That includes the seven columns of the migration (migration :13-88).
    - The second statement (:80) reads every index of every user table, with `is_unique`. That includes `IX_Products_Name_Code` after Up, and the three unique indexes on the codes that EF drops and rebuilds (plan:175-177).
    - The snapshot (:50) is taken at `InitialSchema`, the only migration before this one, so the Down that is checked is this migration's.
    - Up is checked for `Products.Name` and the index (:58-60). The other six columns after Up rest on `EveryTextColumn_ShouldNameItsCollation` on the shared database.
  - **Would the comparison notice a Down that leaves one of them behind? Yes, on this server.** The comparison is `ShouldBe(schema, ignoreOrder: true)` at :65.
    - **A column left behind.** A column left at Turkish_100_CI_AS or Latin1_General_100_CI_AS gives a different string, as long as the database default is neither of the two.
      - The migrator creates `EnvanexInUse` without a COLLATE clause. The model names no collation for the database (ADR 0011), so the database takes the server's collation.
      - On the image that is SQL_Latin1_General_CP1_CI_AS. UNVERIFIED: settle with `SELECT DATABASEPROPERTYEX('EnvanexInUse', 'Collation')`.
    - **The index left behind.** It is one item too many. That Shouldly's `ignoreOrder` fails on a different count is UNVERIFIED (library). `EveryTextColumn_ShouldNameItsCollation` relies on the same behaviour. To settle it, `new[] { "a" }.ShouldBe(new[] { "a", "b" }, ignoreOrder: true)` must throw.
    - **A unique index on a code.** If one is not rebuilt, or is rebuilt without being unique, the lists differ too.
    - An index's key columns are not compared (O3).
  - **Could it fail on another machine without a fault? No.**
    - The statements have no `COLLATE DATABASE_DEFAULT`, unlike TurkishTextTests.cs:116-121. They need none, because `EnvanexInUse` has the server's collation and nothing in them comes from another database.
    - The suite passed per the caller. No finding.
- **ProductListVolumeTests.cs:70-84, :122, :145.**
  - **The exact edge.**
    - 10,020 of the products are active (:145), so `/?status=active&page=501` shows "10.001–10.020 arası, 10.020 üründen" and no sentence (:78-79).
    - `BeyondTheLastPage` is 0 there (ProductList.razor:165). A mutation of ProductList.razor:101 to `>= 0` would print "Kalan 0 ürünü" and fail :79, so the mutation of F9 is caught.
  - **The mark.**
    - `PageNumbers` (:82-84) is the helper of ProductPagesTests.cs:127-128. It brackets the button whose tag carries `aria-current="page"`.
    - "497 498 499 500 [501]" (:70) and "497 498 499 [500] 501" (:74) fail if the mark is missing, on another number, or on two.
    - That Radzen renders the attribute on the button is UNVERIFIED. ProductPagesTests and BrowserTests ProductListTests.cs:94 read the same attribute.
  - The expectations for 12,000 products stand, because 12,000 − 10,020 = 1,980 (:69). The case that is shorter than the pages is gone (O4).
  - **Another machine:** nothing new beyond the first review's F12.
- **UnitOfMeasuresApiTests.cs:174-193.**
  - Five "çift" units are seeded in the reverse order of their codes (:180-183). The test expects cm, then LIST-2 to LIST-6, then dal (:192).
  - Without `ThenBy(Code)`, equal names come in the order of the plan, not of the code.
    - The ids are version 7 (UnitOfMeasure.cs:90) and the clustered key (UnitOfMeasureConfiguration.cs:13). SQL Server orders them by their random last bytes first (UNVERIFIED, as in the first review).
    - So a run passes by chance about once in 120, where with two units it was once in 2. The comment (:174) says this.
  - The Turkish order of `UnitOfMeasures.Name` is still held: by Latin rules "çift" would come before "cm".
  - **Another machine:** `ORDER BY Name, Code` is total, so no.
- **TurkishTextTests.cs:95-96 and DataSourceGuard.cs:278.** These change comments only.

### Question 3: the new and changed comments and sentences

All of them are true of the code. Where they rest on a library they are UNVERIFIED, as marked above.
- **In the code.**
  - DataSourceGuard.cs:278, and ProductsDatasourceTests.cs:364-365.
  - UnitOfMeasuresApiTests.cs:174, and MigrationTests.cs:73.
  - ProductListVolumeTests.cs:77, :82 and :122.
  - TurkishTextTests.cs:95-96: Product.cs:83 uses `ToUpperInvariant`, under which the capital of i is I.
- **Decision 7 (plan:101-102).** See F4.
- **Decision 10 (plan:117-120).** See F6 and F7.
- **How the change arrives (plan:204-205).** It matches the patch's header (patch:1-6).
- **What checks it (plan:261, :264, :268).** It matches the tests. Where ":261" says "every ... index back as it was", that holds for names and uniqueness (O3).
- **Pipeline and order (plan:356-358).** It describes this round. With this round, the db-review and the security review, ":361" has three new reviews.
- **Code review response (plan:387-426).** See question 1. The quoted statement may be abridged (O6).
- **The roadmap.**
  - On 7b3 (docs/roadmap.md:98-99): one datasource row stays open, :216 (Decision 8). See O7.
  - The first row (:214): its 0.2 to 0.4 s agrees with plan:136-138, its "no index" with Decision 3, and the new reason to revisit (F15) is there.
  - The second row (:215): it agrees with Decision 10 and with the three aggregates' trims.
- **CLAUDE.md:74-77.** It is true. `EveryTextColumn_ShouldNameItsCollation` (TurkishTextTests.cs:127-137) holds that the model's tables have exactly the seven text columns, each with its collation.

### Observations

- **O1. ProductsDatasourceTests.cs:372-380: the options are a copy kept by hand. Observation.**
  - Today they equal what the binder and the guard hand on (question 2). But nothing ties them to the guard.
  - If the guard or the controller changed what it hands on, this check would go on asking today's question while the endpoint asked another.
  - The plan's "a later version of the package cannot change it unseen" (plan:405-406) is true for the package, not for the endpoint's own options.
  - Two cheap ties would help:
    - Parse the same query string and pass it through a guard with the controller's allowlists, as DataSourceGuardTests.cs:178-180 does.
    - Or assert that the copy's answer is the second page's, a single group ("metre", 2).
- **O2. ProductsDatasourceTests.cs:384: `OFFSET` without `FETCH NEXT`. Low.**
  - OFFSET shows that the skip is in the database, not the take. A statement that skipped there and took in memory would read every group after the page and still pass.
  - The neighbour at :213-214 checks both words.
- **O3. MigrationTests.cs:80, plan:261: an index is compared by its name and whether it is unique. Low.**
  - An index rebuilt by Down on other columns, or in another order, would pass.
  - The migration is the generator's and Down only drops an index and alters columns (migration :97-179), so the risk is small.
  - "Every collation and index back as it was" is true at that grain.
- **O4. ProductListVolumeTests.cs:145: the case shorter than the pages is gone. Low.**
  - With 10,010 active products, a condition of `!= 0` at ProductList.razor:101 printed "Kalan -10 ürünü" and failed the test. With 10,020 it survives, as `>= 0` survived before.
  - F9 asked for the exact case beside the other one, not in its place.
  - The range on a partial last page is still held by ProductPagesTests.cs:112.
- **O5. plan:416, F10: the 7b5 pass will not reach page 501 by itself. Observation.**
  - The sample catalogue has 69 products and does not reach the end of the list (plan:342-343).
  - The screen-reader pass of 7b5 meets the sentence only if it is told to look for it with more than 10,020 products. This plan is the only place that says so.
  - The 7b5 plan, or a row in the roadmap's table, would carry it.
- **O6. plan:402: the quoted statement may be abridged. Low, UNVERIFIED.**
  - It gives Skip and Take one parameter name, `OFFSET @p ROWS FETCH NEXT @p ROWS ONLY`. EF Core sends two parameters for them, so the log probably names them `@p` and `@p0`.
  - The OFFSET it shows is what the test holds. To settle the names, print `statement` from the test.
- **O7. docs/roadmap.md:98-99 against :224. No change needed.**
  - "Every gap of the REST datasource but one" is true of the five rows on the datasource that the plan took up.
  - Row :224 names `/api/products/datasource`, but it is about the bearer-only `/api/*` surface, recorded for a branch that is never merged.

## Required changes

None.
