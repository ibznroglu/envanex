Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 74000fcb875f19aaf13aa007e642f25cd9bc966e..21c6a6b3f682fef28e4ef0bf94de6c687529236a
Head: 21c6a6b3f682fef28e4ef0bf94de6c687529236a

## Findings

Paths are relative to the repository root. "plan" is thoughts/shared/plans/2026-12-27_pr7b3-turkish-text-and-datasource.md. The working tree was clean at the head, so line numbers are the head's. I had no shell, so nothing was built, run or queried. Every claim about DevExtreme.AspNet.Data, Radzen, SQL Server or runtime is marked UNVERIFIED. The build, format check and test counts (155/186/956/77) come from the caller's report, not from evidence of mine.

### The plan review's required changes

- **R1: met.** tests/Envanex.IntegrationTests/Api/ProductsDatasourceTests.cs:406 sends `filter=["Code","like","A"]`.
  - On main, `Code` passed the ordinal allowlist (src/Envanex.Web/Controllers/ProductsController.cs:34-35). It then reached the loader with an operation the loader does not know, so it was a 500 by reading (UNVERIFIED: library).
  - With :404, :405, :407 and :408, that makes the row "Five mistakes of a client that were a 500" (plan:266) true.
  - Answer: plan:369.
- **R2: met.**
  - plan:140-141 adds up the two statements from plan:137-138:
    - 12,000 products: 41–49 + 45–53 ms ≈ 0.1 s.
    - 100,000 products: 364 + <5 ms ≈ 0.4 s, and 364 + 650 ms ≈ 1 s.
  - docs/roadmap.md:213 gives the same three figures.
  - Answer: plan:370.
- **R3: met.**
  - The guard's test asks with fields of the allowlist (DataSourceGuardTests.cs:152, :154) beside RowVersion (:153, :155).
  - The endpoint has a theory of its own for the two options (ProductsDatasourceTests.cs:419-429). That keeps the record of the five 500s true, because main answered both of these.
  - DataSourceGuard.cs:149-159 refuses both options by length, whatever they name. So a guard that allowlisted the selectors instead would fail both tests.
  - Row: plan:60 and :267.
  - Counts:
    - plan:264: 68, counted from the file as 2+3+4+6+5+3+6+9+4+19+1+6.
    - plan:320-322: 134, as 68+35+21+3+2+2+1+1+1.
    - plan:336: 956.
  - Answer: plan:371.
- **R4: met.**
  - Decision 7 records how the loader lowers an operation (plan:92-95).
  - The guard matches the ten operations with constant patterns, which are ordinal and case-sensitive (DataSourceGuard.cs:260, :263, :265).
  - `["Code","CONTAINS","A"]` and `["Name","NotContains","a"]` are refused (DataSourceGuardTests.cs:111-112). `notcontains` passes (:88).
  - A word in small letters lowers to itself under every culture, so nothing that passes the guard can change in the loader. "and" and "or" contain no i.
  - The 500 under tr-TR on main is the author's observation and UNVERIFIED here. No test of the branch runs under tr-TR, and with this guard none is needed.
  - Answer: plan:372.

### DataSourceGuard

- **F1. tests/Envanex.IntegrationTests/Api/ProductsDatasourceTests.cs:336: "The groups are paged in the database." UNVERIFIED, probably false. Required change 1.**
  - My reading of DevExtreme.AspNet.Data (`DataSourceLoaderImpl`, from memory, not checked against 5.1.0):
    - With remote grouping and a closed last group, the loader runs one GROUP BY statement without OFFSET/FETCH.
    - It builds the groups in memory and applies skip and take to that list (`Paginate`).
    - `totalCount` and `groupCount` are taken from the same list, and those need every group.
  - If that is right, a request for two groups reads one row for each unit that has products. The group allowlist bounds this today (ProductsController.cs:42-43: a unit's name or IsActive), so the cost grows with the number of units, not with the number of products.
  - The cost is acceptable, and the plan's goal of never loading the whole table for one page still holds. But the one test about group paging tells its reader the opposite of what happens.
  - The comment's second sentence, about an expanded group, agrees with Decision 7 and with DataSourceGuard.cs:119-120.
  - How to settle it: log `Microsoft.EntityFrameworkCore.Database.Command` at Information for the test's second request (`group=[{"selector":"unitOfMeasureName","isExpanded":false}]&skip=2&take=2`), then look for OFFSET in the GROUP BY statement. The db-review reads this SQL anyway.
- **F2. DataSourceGuard.cs:121-125, with :137-141: what a DevExtreme grid can still group by. Observation.**
  - The guard refuses a last group that is expanded, and one that does not say. The package's XML documentation says `GroupingInfo.GetIsExpanded` returns true for null.
  - A DevExtreme DataGrid with remote grouping asks for an expanded last group under its default `grouping.autoExpandAll: true`. With `remoteOperations.groupPaging` it sends `requireGroupCount`, which main already refuses. Both are UNVERIFIED client behaviour.
  - So a DevExtreme client can group through this endpoint only with `autoExpandAll: false` and without group paging.
  - Decision 7 decides this and gives its reason. But nothing that a client's author would read says which settings work: not the controller's remarks, not ADR 0011, not the roadmap. One sentence would do once a client of the datasource is scheduled.
- **F3. What else the guard lets through or refuses. No finding.** I checked each form the caller named by reading.
  - **An operation and its value.**
    - There are ten operations, in small letters.
    - The four on texts take a string only (:260), so the loader's culture never turns a number or a null into text.
    - The six comparisons take null or an IConvertible (:263), so a list or an object is refused.
    - The endpoint shows 14 allowed forms being read, among them `>=` on a bool and `contains` on a decimal (ProductsDatasourceTests.cs:364-377).
  - **A filter in a filter.**
    - A group nests groups (:228-230, :302), and a negation nests any filter (:233-236).
    - Each condition must have 2 or 3 parts and a field of the allowlist (:238-246).
    - An empty list anywhere is refused (:223-226).
  - **A word between two conditions.**
    - Exactly one "and" or "or", in any case, may stand between two filters. No word means "and" (:290-291).
    - A group keeps one word throughout (:293-296), and no word may follow its last filter (:308).
    - A non-string, a null or a second word is refused (:279).
  - **A null anywhere.**
    - Refused as a sort entry or its selector (:93) and as a group entry or its selector (:105).
    - Refused as a field (:238), an operation (:265) or a member of a group (:279).
    - Allowed only as a comparison's value, which the loader reads: `isActive = null` returns 0 rows (:374).
  - **The direction of the last key.**
    - The appended code takes the direction of `sort[^1].Desc` (:209).
    - A sort that already names the code, in any case, is kept as sent (:199-205). That order is total, and it is the client's own.
  - **Reading more than a page.** Skip is at most 10,000, take at most 100, and `requireTotalCount` counts the filter. The only other excess is the groups of F1.
  - **Refused although a grid may send it.** An expanded group (F2). As far as I know (UNVERIFIED), no DevExtreme client sends an operation in capitals or a number for a text operation.
- **F4. DataSourceGuard.cs:278: "The loader takes any word that is not "and" for an "or"". Observation, UNVERIFIED.**
  - From memory, the loader matches the word against `and|&`, ignoring case. So "&", and any word that contains "and", also count as "and".
  - The guard lets only "and" and "or" through, so the difference cannot be reached.

### ProductReadRepository and GetProductListQueryHandler

- **F5. Every order is total in both directions. No finding.**
  - The list's orders are: code; name, code; currency, amount, code; unit name, code; reorder point, code (ProductReadRepository.cs:90-102).
  - Every key takes the query's direction (:120-124).
  - The code is unique in its own collation, and no order names another collation.
  - Both lists of units go by name, then by code (ProductReadRepository.cs:132-133; UnitOfMeasureReadRepository.cs:25-27).
- **F6. GetProductListQueryHandler.cs:36 and :54-55, against Product.cs:84 and :153: a search drops what nobody sees, but a saved text keeps it. Observation.**
  - Typed searches mean the same to the reader and to the database:
    - Case and marks: both columns are compared under CI_AI (ProductReadRepository.cs:54-56).
    - `%`, `_`, `[` and `\` are escaped (ProductPageTests.cs:91 and its cases).
  - The gap is in saved data:
    - The handler removes category-Format characters from the search only.
    - A name or code is saved trimmed and nothing else. So one pasted with a zero-width space inside it keeps that character, and the collation looks for it (plan:114-116).
    - Before this branch, a copy of such a product's own name found the product. Now the copy is stripped, and it finds nothing.
  - If this matters, the domain could drop the same characters when it saves, in a later PR.
- **F7. GetProductListQueryHandler.cs:55 works char by char. Observation, low.**
  - Format characters outside the BMP are surrogate pairs, and `char.GetUnicodeCategory` returns Surrogate for each half. Examples are the tag characters U+E0001 and U+E0020–U+E007F. They stay in the search.
  - plan:117 says "the characters of the Unicode category Format", which holds only for the BMP.
  - `CharUnicodeInfo.GetUnicodeCategory(string, int)` or runes would catch them.

### The pager and page 501

- **F8. AddressedDataGrid.cs:37-38, ProductListAddress.cs:33-36, ProductList.razor:67, :101-104 and :165. No bug.**
  - **Shorter (10,010 products).** The count is 10,010, so there are 501 pages. Page 501 shows 10,001–10,010, and there is no sentence (−10).
  - **Exactly as long (10,020).** 501 pages, page 501 shows 10,001–10,020, and there is no sentence (0).
  - **Longer (12,000).** The count is capped at 10,020, so there are 501 pages and "next" is disabled. The sentence says 1,980.
  - A page above 501 in the address is clamped to 501 (ProductListAddress.cs:95-97). Page 501 is Skip 10,000, which equals MaxSkip.
  - The sentence cannot be wrong: TotalCount − 10,020 is exactly the number of products that no page reaches.
  - It cannot stand on another page either. It follows `_shownPage`, which only `Show` sets (:277). So while the next page's rows load, it stays with the rows it describes.
  - Why the second `CalculatePager` call is needed is up to Radzen (UNVERIFIED). ProductPagesTests.cs:118-121 holds its effect on a near, a middle and the last page of the first HTML.
- **F9. ProductListVolumeTests.cs:66-79 leaves two edges untested. Observation.**
  - No test covers a list exactly as long as the pages hold. A mutation of ProductList.razor:101 to `BeyondTheLastPage >= 0` would survive and print "Kalan 0 ürünü".
  - The mark on page 501 is not asserted; only the numbers are.
  - One case with 10,020 rows would cover both.
- **F10. ProductList.razor:101-104: the sentence is not announced. Observation.**
  - It is a plain paragraph after the pager. A screen-reader user who opens page 501 hears nothing of it unless they read on.
  - The count already has `role="status"` (:41). The same role here would announce the sentence on arrival.
  - I do not count this as a fault, because the sentence follows the pager in reading order.

### Tests

- **F11. Would each test fail if the behaviour in its name broke? Yes, with two weak spots: F9 and the one below.**
  - **DataSourceGuardTests.** Each of the twelve tests checks an error code or a success on options parsed as the endpoint parses them. `EveryOptionThatTheLibraryReads_…` fails if the parser starts reading a new option.
  - **The five 500s.** By reading, every case of `Datasource_WithAnOptionThatTheLoaderCannotRead_…` was a 500 on main.
  - **TurkishTextTests.** They fail under any of three wrong rules:
    - Latin rules, through the order.
    - The column's own collation, through the searches.
    - Turkish rules for codes, through `ACode_…`.
  - They also fail on a text column without its collation, because the list of seven is exact.
  - **APageByName_….** It fails without the index, with the code going one way only, or with a collation in the order. Its control fails if every plan reads as sorted.
  - **Weak spot: UnitOfMeasuresApiTests.cs:175.** The two "çift" units are seeded in the reverse order of their codes. But ids are version 7 (UnitOfMeasure.cs:90), and SQL Server sorts a uniqueidentifier by its last, random bytes first (UNVERIFIED). Without `ThenBy(Code)`, the two would come in either order, so about half of all runs would notice. Three or four units of the same name would make it near certain.
- **F12. ProductListVolumeTests and MigrationTests on another machine, and what they leave behind. Observation.**
  - **Isolation holds.**
    - Every class that touches the server is in DatabaseCollection (DatabaseCollection.cs:5-10; checked with a grep for `[Collection(`), so they run one after another.
    - The container is new for each run, without reuse (SqlServerFixture.cs:42).
    - The DMV query's own text holds `FROM [[]Products]`, which its pattern does not match.
    - LargeCatalogue empties the tables before and after (ProductListVolumeTests.cs:133, :154).
    - MigrationTests works in a database of its own and drops it in `finally` (MigrationTests.cs:31, :66-69).
  - **What could fail without a fault in the code.** None of these applies in this suite:
    - Another cumulative update of `2022-latest` could choose another plan.
    - `sys.dm_exec_query_stats` is server-wide, so any other client of the same instance running a `FROM [Products] … FETCH NEXT` statement during the test could be read instead.
    - A login without VIEW SERVER STATE would fail; the fixture uses sa.
  - **What stays behind is harmless.**
    - Statistics and plans made for 12,000 products. They are stale once the rows are deleted, and the server makes them again.
    - The volume test's Viewer user, because ResetAsync (SqlServerFixture.cs:185-195) empties the domain tables only.
    - EnsureDeletedAsync clears every SqlClient pool (UNVERIFIED EF Core behaviour), but connections in use are not affected.
- **F13. MigrationTests.cs:58 and :63 check one column of seven, and not the index. Observation, for the db-review.**
  - Up and Down are checked on `Products.Name` only.
  - After Up, EveryTextColumn and APageByName hold the other six columns and the index on the shared database. Nothing holds that Down restores the six or drops `IX_Products_Name_Code`.
  - The migration is the generator's (plan:162), so the risk is small.

### Documents

- **F14. docs/roadmap.md:98-99: "closes the gaps of the REST datasource". Observation.**
  - One gap stays open: docs/roadmap.md:214 moves currency and reorder point to "not scheduled" (Decision 8).
  - The table right there is exact, so nobody is misled for long. "Closes all of its gaps but one (Decision 8)" would be true.
- **F15. docs/roadmap.md:213: the row on indexes that was taken out named more than the order by name. Observation.**
  - By Decision 3, these stay scans:
    - The list's orders by price, unit and reorder point: 0.2–0.4 s for a first page out of 100,000 (plan:133-135).
    - The datasource's orders other than by name.
  - The new row carries the search's cost and the end of the list, but not this decision. It now lives in the plan alone.
  - The old row promised "measured on a volume made for that", and the measurement was done, so the gap is closed. What is lost is the reason to revisit it.
- **F16. CLAUDE.md:74-75: "every text column names its collation". Observation.**
  - It is true of EnvanexDbContext. The Identity context's text columns (auth schema, src/Envanex.Infrastructure/Identity/EnvanexIdentityDbContext.cs:30) name none, as ADR 0011:75-76 decides.
  - The bullet's other conventions are also about the domain model, so that reading holds. "Every text column of EnvanexDbContext" would say it outright.
- **F17. TurkishTextTests.cs:95: "the rules that every culture shares". Observation, wording.** These are the invariant culture's rules. The Turkish culture does not share them, which is the point of the test. ADR 0011:15-16 says it correctly.
- **F18. Every gap that part 2 takes out of the roadmap is closed by code and by a test.**
  - **The unit list.** UnitOfMeasureReadRepository.cs:25-27; UnitOfMeasuresApiTests.cs:175 and :191.
  - **Indexes.** ProductConfiguration.cs:72 and the migration; ProductListVolumeTests.cs:36. The other orders were measured, as the row promised (F15).
  - **Collation.** The three configurations and the Currency convention in EnvanexDbContext; TurkishTextTests.
  - **10,020 products.** ProductList.razor:67 and :101-104; ProductListVolumeTests.cs:54.
  - **camelCase selectors.** DataSourceGuard.cs:45-46; ProductsDatasourceTests.cs:226, :256 and :291, and the guard's cases.
  - **A sort entry without a selector.** DataSourceGuard.cs:93; DataSourceGuardTests.cs:65 with `[{"desc":true}]` and `[null]`; ProductsDatasourceTests.cs:404.
  - **Grouped paging.** ProductsDatasourceTests.cs:338, but see F1.
  - **The guard's tests and its constructor.** DataSourceGuardTests.cs:24.
  - **Not tested: the datasource's own order by name.** The guard's direction is tested (DataSourceGuardTests.cs:56), but no plan of the datasource's statement is read. Whether the `Id` that the loader adds goes the same way (plan:194) is the db-review's to settle.
- **F19. Whole branch: no seam found.**
  - The four commits agree.
  - Nothing of the test that counted pages is left. `PagesReadAsync`, `logical_reads` and "counts pages" no longer occur outside the plan's account of the runs (plan:238-244).
  - The plan's rows on the volume test, its Measured note and "What checks it" all describe the test that reads the plan (ProductListVolumeTests.cs:86-111).
  - The plan review is answered at plan:363-381.
  - The changed files match plan:273-305, and nothing outside that list changed.
  - I found the other comments and statements true, apart from F1, F4, F14, F16 and F17. I checked:
    - In the code: DataSourceGuard.cs, ProductReadRepository.cs, Collations.cs, AddressedDataGrid.cs, ProductListAddress.cs and GetProductListQuery.cs.
    - In the documents: the plan's Migration section, and ADR 0011's Decision and Consequences.

## Required changes

1. **tests/Envanex.IntegrationTests/Api/ProductsDatasourceTests.cs:336 (F1).** Settle where the groups of a closed last group are paged: log the SQL of the test's second request, or read `DataSourceLoaderImpl` at 5.1.0.
   - If the GROUP BY statement has no OFFSET/FETCH, rewrite the comment's first sentence to say what happens: the database makes the groups, one row each, and the loader pages them.
   - If it has OFFSET/FETCH, nothing changes and this item falls away.
