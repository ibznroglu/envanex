Verdict: DB_APPROVED
Reviewer: db-reviewer
Scope: thoughts/shared/plans/2026-12-27_pr7b3-turkish-text-and-datasource.md phase 1
Range: 74000fcb875f19aaf13aa007e642f25cd9bc966e..e26d21902f2d4fa8a537186bc4325425153e3b50
Head: e26d21902f2d4fa8a537186bc4325425153e3b50

## Findings

**What I read**

- The plan in full, ADR 0011, 7b2's db-review, and both code reviews of this branch.
- TestResults/7b3-r5.patch, all three parts. Part 3 has src at :384-1480 and tests at :1481-2540.
- In the working tree:
  - The migration, its designer, the snapshot, and InitialSchema.cs.
  - The three configurations, EnvanexDbContext.cs and Collations.cs.
  - ProductReadRepository.cs, UnitOfMeasureReadRepository.cs, ProductRepository.cs, UnitOfMeasureRepository.cs and
    SampleCatalogueSeeder.cs.
  - DataSourceGuard.cs, ProductsController.cs, UnitOfMeasuresController.cs, GetProductListQueryHandler.cs, Product.cs and
    EnvanexUser.cs.
  - SqlServerFixture.cs, MigrationTests.cs, ProductListVolumeTests.cs, TurkishTextTests.cs, UnitOfMeasuresApiTests.cs,
    and the parts of ProductPageTests.cs and ProductsDatasourceTests.cs that are cited below.
  - Directory.Packages.props and docs/roadmap.md.
  - Every file that I compared with part 3 matches it.
- On Learn:
  - SQL Server: ALTER TABLE (COLLATE), Set or change the column collation, Set or change the database collation,
    Collation precedence, OPENJSON, and the index architecture and design guide.
  - EF Core: Managing Migrations, the breaking changes of 9 and 10, and what's new in 10.

**What this review rests on**

- Nothing was built, run or queried.
- Two things are the caller's statements: that the tree is e26d219, and that the suite passed on SQL Server 2022.
- A claim that rests on Learn says so.
- Every other claim about generated SQL, plans or runtime is UNVERIFIED, and says what would settle it.

Points 1 to 9 need no change. O1 to O9 at the end are observations.

**1. The migration says what the model says. No drift, by reading. Data risk: none.**
- The model names a collation for each of the seven text columns:
  - ProductConfiguration.cs:16 and :19, UnitOfMeasureConfiguration.cs:15 and :18, WarehouseConfiguration.cs:15 and :18.
  - The Currency convention gives ListPrice_Currency its collation (EnvanexDbContext.cs:35-38).
  - Those seven are all the text columns of the model. TurkishTextTests.cs:127-137 holds the exact list.
  - The new index (ProductConfiguration.cs:22) is not unique.
- The snapshot holds the same, at EnvanexDbContextModelSnapshot.cs:32-36, :41-45, :67-71, :81, :95-99, :108-112, :135-139
  and :144-148.
  - The designer's target model matches the snapshot's line for line (…Designer.cs:29-181).
  - The snapshot's ProductVersion changes from 10.0.11 to 10.0.16 (:21), as in Directory.Packages.props:17-18. That is
    only metadata.
- Up (migration :13-93) changes the collation of those seven columns and creates IX_Products_Name_Code on (Name, Code).
  - Each type, length and NOT NULL is unchanged from InitialSchema.cs:19-20, :42-43, :57-58 and :64.
  - No key, foreign key, RowVersion or other column changes.
- Since EF Core 9, MigrateAsync throws if the model has changes that no migration holds (Learn, EF Core 9 breaking
  changes).
  - The fixture calls it (SqlServerFixture.cs:226), and the caller reports that the suite passed.
  - An independent check: `dotnet ef migrations has-pending-model-changes -p src/Envanex.Infrastructure -s
    src/Envanex.Web --context EnvanexDbContext`.

**2. Down undoes Up. Reversible, and nothing is destroyed. Data risk: none.**
- InitialSchema named no collation, so Up took the database's default away from seven columns, and it added one index.
- Down drops that index first (:99-101). Then it alters each column without COLLATE (:103-178).
  - Such a column gets "the default collation of the database" (Learn, ALTER TABLE).
  - So Down restores the starting state, as long as nobody has changed the database's default in between.
- "Changing the collation of a database or individual columns does not modify the underlying data already stored"
  (Learn, Set or change the database collation). Nothing is dropped or narrowed.
- MigrationTests.cs:56-66 checks this on a database with 100 products:
  - After Up: the rows are unchanged, Products.Name is Turkish, and the new index exists and is not unique (:58-61).
    TurkishTextTests.cs:127-137 checks all seven collations, on the fixture's database.
  - After Down, it compares with the state before Up: the collation of every text column and the name and uniqueness of
    every index (:65), and the Code, Name and RowVersion of every row (:66). Since RowVersion stays, no client's
    concurrency token goes stale.

**3. Migration :13-88: a table with rows, a unique index on a changed column, and the server's own statistics. Every way
it can fail is safe. Data risk: none.**
- **Rows.** No row changes, RowVersion included (MigrationTests.cs:61, :66).
- **The unique indexes.**
  - SQL Server does not change the collation of a column that an index is on (Learn, ALTER TABLE).
  - So the generator has to drop IX_Products_Code, IX_UnitOfMeasures_Code and IX_Warehouses_Code around their ALTERs and
    create them again (plan:175-177). In Up it must also leave alone IX_Products_Name_Code, which does not exist yet.
  - The file shows that the new index is created at :90-93, after both of its columns have changed. It also shows that
    Down drops the index at :99-101, before any ALTER.
  - The file does not show the generator's own DROP and CREATE of the three unique indexes. They are added when the SQL
    is written.
  - That the generator gets this right is UNVERIFIED by me. The test passing and the owner's run say that it does.
  - `dotnet ef migrations script InitialSchema TextCollationsAndProductNameIndex -p src/Envanex.Infrastructure -s
    src/Envanex.Web --context EnvanexDbContext` shows the DROP, ALTER and CREATE UNIQUE INDEX of each code column. The
    same command with the two names swapped shows Down's.
- **The gap without a unique index.** Between that DROP and that CREATE, nothing keeps the codes unique. No writer can get
  into the gap.
  - The DDL holds a schema-modification lock on the table until the migration's transaction ends.
  - EF Core wraps each migration in a transaction of its own. EF Core 9 had one transaction span all pending
    migrations, and EF Core 10 went back to one for each (Learn, Managing Migrations; EF Core 9 breaking changes).
  - This migration has no `suppressTransaction`, so all of it is one transaction.
  - UNVERIFIED at runtime: run the script inside an open transaction. A second session then sees `Sch-M` on Products in
    `sys.dm_tran_locks`.
- **If two codes became equal.**
  - CREATE UNIQUE INDEX fails, and the whole migration rolls back. Nothing changes.
  - Down can fail the same way if codes saved after Up are equal under the database's default. In that case the
    database stays migrated, and the older code runs on it (plan:430-431).
- **The server's own statistics.**
  - Learn's two pages disagree here.
    - ALTER TABLE says that a collation change drops the statistics that the server created automatically.
    - "Set or change the column collation" lists them among what blocks the change, beside statistics made by CREATE
      STATISTICS.
  - MigrationTests.cs:46-47 makes the server create such statistics, on Name and ListPrice_Currency, two of the changed
    columns. :52-54 checks that it made at least one.
  - Since the caller reports that the test passed, Up on SQL Server 2022 drops them, as the ALTER TABLE page says.
  - That Azure SQL Database does the same is UNVERIFIED. It matters only on a database in use there, and none exists yet
    (plan:180). Down is not tested with them (O1).
- **What would block the ALTER instead.** These would make the migration roll back:
  - statistics made by CREATE STATISTICS;
  - an index outside the model;
  - a CHECK or FOREIGN KEY constraint, a computed column, a schema-bound view or a full-text index on one of the seven
    columns.
  - None of these exists. The model has none, and db/ is empty. See O1 and O8.
- The tables stay locked until the migration is done (plan:180). No database is in use yet, so that is accepted.

**4. The two collations cannot hurt a unique index, an order or a join. No query meets a conflict today. Data risk:
none.**
- **Every equality on a code uses the column's rules,** whatever the database's default is. A parameter or a literal is
  Coercible-default, and a column's Implicit collation takes precedence over it (Learn, Collation precedence). This holds
  for:
  - the checks before an insert: ProductRepository.cs:29 and UnitOfMeasureRepository.cs:28;
  - the unit filter: ProductReadRepository.cs:80;
  - the seeder's reads: SampleCatalogueSeeder.cs:44 and :56;
  - the filters of the datasource.
  - So the check and the unique index agree on what counts as the same code.
- **The search's Latin1_General_100_CI_AI is used only in a WHERE** (ProductReadRepository.cs:54-56).
  - Under it, two codes that the unique index keeps apart can be equal: VİDA-8 and VIDA-8, or ÇFT and CFT.
  - That only widens a filter. It decides no uniqueness, no order and no join.
  - VİDA-8 and VIDA-8 count as two codes by ADR 0011's decision (:73-74), and they did before this branch too. If that
    ever has to change, the domain should fold İ into I where it writes a code. A collation is the wrong tool for it.
- **Names have no unique index,** and every order by a name ends on the code.
- **Nothing compares, joins, unions or concatenates a code with a name.**
  - Joins are on uniqueidentifier keys: ProductReadRepository.cs:29-33, :72-76 and :152-155, and
    UnitOfMeasureReadRepository.cs:43-47.
  - The datasource compares a field with a value, and it groups by one column.
  - The runtime evidence is the suite that the caller reports. If the server's default is the one that point 8 expects,
    it is neither of the two collations, so a conflict would have shown there.
- **7b2's O1 is met.** No order names a collation (ProductReadRepository.cs:90-102, UnitOfMeasureReadRepository.cs:25-26,
  DataSourceGuard.cs:196 and :209). So the last key compares by the collation of its unique index.

**5. Every order is still total. IX_Products_Name_Code serves what the plan says it serves, and the loader's order too.
Data risk: none.**
- **The list** (ProductReadRepository.cs:90-102, :120-124).
  - Every key takes the query's direction, the code included.
  - IX_Products_Code is unique under the collation that the ORDER BY uses. So no two rows tie, in either direction, and
    each order is exactly the reverse of its opposite.
- **The units** (UnitOfMeasureReadRepository.cs:25-27).
  - They are ordered by name and then by code before a fixed bound.
  - IX_UnitOfMeasures_Code is unique, so the bound cuts off the same rows on every read.
- **The datasource** (DataSourceGuard.cs:192-210).
  - With no sort, the order is the code alone.
  - A sort that names the code anywhere is kept as it is. It is total because the code is unique.
  - Any other sort gets the code after its last key, in that key's direction.
  - With one level of groups, which is never expanded, the groups are paged by GROUP BY and ORDER BY over one column,
    under one collation (plan:396-402). So each key comes once, and that paging is total too.
- **What IX_Products_Name_Code serves.**
  - It is not unique, so SQL Server appends the clustered key, Id, to its key columns (Learn, index architecture guide:
    "Nonunique | Clustered index keys added to key columns").
    - That assumes PK_Products is clustered, which is SQL Server's default for a primary key (InitialSchema.cs:68).
    - So its key order is (Name, Code, Id).
  - It serves `ORDER BY Name, Code` read forward, and the same order with both keys DESC read backward.
    - That is the plan's claim, and ProductListVolumeTests.cs:36-51 finds it in the server's plan.
  - It also serves the loader's `ORDER BY [p].[Name] DESC, [p].[Code] DESC, [p].[Id] DESC` (plan:420).
    - That is the same key read backward, so no sort is needed. This holds even if the optimizer never notices that the
      Id adds nothing after a unique code.
    - That answers F18, by reading. No test reads that plan (O4).
  - A unique index would hold the Id only as an included column. Leaving this one not unique is the better choice.
- **The datasource's default order, `ORDER BY Code, Id`.**
  - IX_Products_Code is unique, so there the Id is only an included column (the same table on Learn).
  - The index serves that order only if the optimizer uses the uniqueness of the code. UNVERIFIED (O4).

**6. ProductReadRepository.cs:54-56: what COLLATE changes in the search's result, cost and plan. Data risk: none, because
it only reads.**
- **Result.**
  - Both columns ignore capitals and marks: "celik" finds "Çelik", and ı, i, I and İ count as one letter.
    TurkishTextTests.cs:70-93 tests 17 spellings.
  - The count (:83) and the page (:102-116) both come from the same `rows`, so they agree.
  - The order after the filter uses the columns' own collations, so the page stays total.
  - O5 has the one case left over.
- **Cost.**
  - A pattern that starts with % cannot seek any index. So the COLLATE gives up no index (Decision 2).
  - On nvarchar, a COLLATE converts no data. Each row still costs one comparison per column.
  - The count can read IX_Products_Name_Code alone (plan:195), because that index holds the name, the code and the id.
    The join to the units can be removed, because the foreign key is required and trusted, and the migration does not
    touch it. UNVERIFIED as a plan.
- **Plan.**
  - `column COLLATE other` is an expression, not the column. I expect the optimizer to estimate it by a guess rather than
    from the column's statistics. UNVERIFIED: compare EstimateRows with ActualRows for a search page under `SET
    STATISTICS XML ON`.
  - That guess and the row goal of OFFSET/FETCH would explain the plan's own worst case (plan:141). At 100,000 products,
    a page by code with no hits reads IX_Products_Code in order and looks up every row to test its name: 319,000 pages.
  - The plan and the roadmap accept that case (docs/roadmap.md:214). See O6.
- **The parameter.**
  - I expect EF Core to give the pattern's parameter the type of the column that it meets, nvarchar(50) or
    nvarchar(200), and to send a longer value in a larger parameter instead of cutting it off. UNVERIFIED: with
    EnableSensitiveDataLogging, the SQL log of ProductPageTests' search of 77 characters shows the parameter's Size.
  - That test finds the whole name on SQL Server, as the caller reports. It could not do that if the pattern were cut
    to 50 characters.
- **7b2's O3 and O4.** The 77-character search is one of the O3 tests. The other two are the search for `\` and the boot
  that fails in SampleCatalogueSeederTests, so O3 is met. O4 is met at SampleCatalogueSeeder.cs:43.

**7. UnitOfMeasureReadRepository.cs:12, :25-27: MaxUnits. Data risk: none.**
- It is a fixed bound of 1,000 after a total order.
- Its only caller is UnitOfMeasuresController.cs:49-53. No write path reads the list, so the bound cannot make the app
  miss a unit when it writes.
- Without an index on the name, the read is a scan with a sort that keeps the first thousand. That is trivial at dozens of
  units and cheap at thousands.
- UnitOfMeasuresApiTests.cs:196-212 checks the bound with 1,001 rows. :176-193 checks the order with five equal names.
  See O7.

**8. The tests in the shared container. Data risk: none.**
- **LargeCatalogue** (ProductListVolumeTests.cs:133-156).
  - It empties the tables before and after, and it makes the 12,000 products in one INSERT … SELECT.
  - It then refreshes the statistics of both tables and marks the plans of Products for recompilation (:150-152). So the
    plan that :88-113 reads is made for this volume.
  - What it leaves behind is statistics and plans for 12,000 products. They change no result, and the server renews
    them.
  - Its names are all different. 7919 shares no factor with 12,000, so `(value * 7919) % 12000` takes each value once.
    So the test checks the index, not ties. The 21 equal names of ProductPageTests.cs:154-174 check the ties.
  - It checks the plan's operators, not page counts. So it does not matter how full the pages are, which the random
    NEWID() keys leave to chance.
- **MigrationTests** (MigrationTests.cs:29-95).
  - It works in a database of its own and drops it in `finally` (:70). That database takes the server's collation.
  - The container is new for every run (SqlServerFixture.cs:42), so a crash cannot leave EnvanexInUse behind for the
    next run.
  - The fixture names no collation for the server (SqlServerFixture.cs:42), so the image's default applies. I expect
    SQL_Latin1_General_CP1_CI_AS, which ADR 0011:7-8 names as the default of a new Azure SQL database. UNVERIFIED:
    `SELECT SERVERPROPERTY('Collation')` on the container.
- The code review's F12 covers the rest of how these tests are isolated. I have nothing to add.

**9. Checklist. Data risk: none.**
- **Types.** Money stays decimal(18,4) (snapshot :63-65), and quantity stays decimal(18,6) (:47-49, :101-103). There is no
  float, real or money.
- **RowVersion.** All three roots have it (snapshot :51-54, :114-117, :150-153).
- **Nullability.** The seven columns stay NOT NULL in the model, the snapshot and the migration.
- **Unique codes.** The unique indexes on the product, unit and warehouse codes stay, and are rebuilt under the new
  collation (point 3).
- **Foreign keys.** They stay Restrict, with no cascade, and the migration does not touch them (snapshot :163-178).
- **Immutability.** There is no ledger yet, and the diff adds no update path.
- **Migration.** It matches the model, it can be reversed, and it destroys nothing.
- **Indexes.** Every query that the phase changes has an index or a reason for a scan: points 5 to 7, and the plan's
  Queries table.
- **N+1.** None. There are no navigations, and every join is explicit.
- **IQueryable.** Only `GetAll()` returns one, for the datasource, and it is unchanged (ProductReadRepository.cs:25-44).
- **AsNoTracking.** It is on every read that the phase touches: ProductReadRepository.cs:50, UnitOfMeasureReadRepository.cs:24
  and SampleCatalogueSeeder.cs:43.
- **DataSourceLoader.**
  - The guard now refuses an expanded last group, `select` and `totalSummary` (DataSourceGuard.cs:121-125, :149-159).
  - Through those, the loader read every filtered row into the app, or built on members of converted values.
  - Two levels of groups still have their groups paged in memory. The groups come from one GROUP BY in SQL, at most two
    for each unit name (plan:406-407).
- **Transactions.** There is no outbox, and no transaction around an external call.

**Observations** (no change asked):
- **O1. MigrationTests.cs:56-63: Down runs without the server's own statistics.** Low.
  - Nothing between Up and Down creates any, so only Up is tested with them.
  - On a database in use, Down will meet them, for example on ListPrice_Currency. Learn's pages disagree (point 3), so
    for Down only the documentation predicts what happens.
  - Running the statement of :46-47 again after :56 would cover Down as well.
- **O2. A code and a name in one SQL expression: for PR 8 to 10.** From Learn's Collation precedence page:
  - Concatenation and UNION are collation-sensitive. Two columns of different collations in one is an error at compile
    time.
  - CASE and UNION ALL give a result without a collation, and such a result cannot stand in a select list (Msg 451).
  - So a LINQ `p.Code + " – " + p.Name` fails wherever EF Core sends it to the server: in a projection, in a sort, or in
    a search over the two together.
    - The stock screens and their product pickers are the likely place for one.
    - That EF sends a concatenation in the final projection to the server is UNVERIFIED. Logging the SQL of one settles
      it.
  - To avoid it, join the two in C# after the rows are read, or name a collation for one side:
    `EF.Functions.Collate(p.Code, Collations.Names)`.
  - ADR 0011:65-67 states the rule. This is how it will show up in practice.
- **O3. Other places where a column's collation meets a default one.**
  - A #temp table's columns take tempdb's collation (Learn, Set or change the column collation). A column without
    COLLATE in a table of the database takes the database's default (Learn, ALTER TABLE). On the expected default,
    neither is one of the two collations here.
    - So raw T-SQL in db/ that keeps codes in such a table and compares them with Products.Code needs `COLLATE
      Latin1_General_100_CI_AS` on that column.
    - `COLLATE DATABASE_DEFAULT` would not be enough.
  - The Identity tables keep the database's default (ADR 0011:75-76).
    - A ledger column that keeps a user's name or e-mail and is compared with auth.AspNetUsers would need a COLLATE.
    - Keeping the user's Guid, the Identity key, avoids that.
  - By default, EF Core 10 sends a parameterized collection as separate scalar parameters (Learn, EF Core 10 breaking
    changes). Those never conflict, and the seeder uses that default.
  - EF Core 8 and 9 sent it through OPENJSON. That form comes back with
    `UseParameterizedCollectionMode(ParameterTranslationMode.Parameter)` or `EF.Parameter(list)`, and it compares the
    code with a column of OPENJSON.
    - Learn does not say which collation such a column has under an explicit schema. UNVERIFIED.
    - `context.Products.Where(p => EF.Parameter(codes).Contains(p.Code)).ToListAsync()` on the test container settles it.
- **O4. No test reads the datasource's plans.**
  - By point 5, the index serves the order by name, code and the loader's id in either direction.
  - The order by code and id is served only if the optimizer uses the uniqueness of the code.
  - To settle both, run `DataSourceLoader.LoadAsync(new ProductReadRepository(context).GetAll(), …)` on LargeCatalogue
    with those two sorts, Skip 0 and Take 20. Read each plan with PlanAsync's DMV query (ProductListVolumeTests.cs:96-101).
    Neither plan may contain a "Sort".
  - A client can still send `[{"selector":"Name"},{"selector":"Code","desc":true}]`, and the guard keeps it as it is
    (DataSourceGuardTests, "Name -Code").
    - That order sorts the whole table.
    - maxSkip and maxTake bound it, and nothing reads the datasource today (Decision 8).
- **O5. GetProductListQueryHandler.cs:54-55 drops Format characters only.** Low.
  - Under CI_AI, a mark on its own probably has no weight. So a search that contains nothing but nonspacing marks
    (category Mn, such as U+0301) probably finds every product. A lone soft hyphen did the same before Decision 10.
  - It costs what any search costs, and no data is at risk.
  - UNVERIFIED: `SELECT COUNT(*) FROM Products WHERE Name COLLATE Latin1_General_100_CI_AI LIKE N'%' + NCHAR(769) + N'%'`.
- **O6. The search's worst case is a page by code with no hits (point 6).** If a catalogue ever gets that large, there are
  two ways out:
  - `INCLUDE (Name)` on IX_Products_Code, so that the page can test the name inside that index.
  - Or read a search's page through IX_Products_Name_Code, which holds both columns, and sort only the hits.
- **O7. UnitOfMeasuresController.cs:49-53: the bound is silent on REST as well.**
  - A client that mirrors the units cannot tell 1,000 of 1,000 from 1,000 of more.
  - Decision 9 chose that. It is a point for whoever writes the first such client.
- **O8. For any later collation change.** Point 3 lists what makes ALTER COLUMN fail. In practice:
  - an index that Azure SQL's automatic tuning creates when its CREATE_INDEX option is on;
  - statistics made by hand;
  - a schema-bound view in db/views.
  - The migration would roll back, but the deploy that runs it would stop.
  - Before such a migration, check for them: `sys.stats` with `user_created = 1`, `sys.indexes`, and
    `sys.sql_expression_dependencies` for the columns in question.
- **O9. A datasource filter on a Turkish column, if the loader lowercases.** Low.
  - The app never sets DevExtreme's `StringToLower`: there is no match in src or tests.
  - I expect the loader to lowercase only for LINQ to Objects. For EF Core, the column's case-insensitive collation then
    does the work. UNVERIFIED.
  - If the loader did send LOWER, SQL Server would lower Products.Name by Turkish rules, where the small letter of I is
    ı. A filter `["name","contains","IRGAT"]` would then miss the product IRGAT.
  - The datasource's tests filter on names without a capital I (ProductsDatasourceTests.cs:396, :711), so they would not
    notice.
  - The SQL log of such a filter settles it: it must show no LOWER.

## Required changes

None. O1 to O9 are observations. O2 and O3 are for PR 8. O4 and O9 can come with the next change to the datasource.
