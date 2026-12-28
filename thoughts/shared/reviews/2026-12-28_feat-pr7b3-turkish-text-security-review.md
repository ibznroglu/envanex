Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: 74000fcb875f19aaf13aa007e642f25cd9bc966e..e26d21902f2d4fa8a537186bc4325425153e3b50
Head: e26d21902f2d4fa8a537186bc4325425153e3b50

# Security review: feat/pr7b3-turkish-text

Range: `74000fcb875f19aaf13aa007e642f25cd9bc966e..e26d21902f2d4fa8a537186bc4325425153e3b50`

**No HIGH or MEDIUM vulnerabilities found.** Nothing reached the reporting threshold, so there are no findings to score.

I read the complete diff (all 3,203 lines) and the surrounding code at HEAD. This was a read-only review: nothing was built, run or queried. Library and runtime behaviour that I could not confirm from the repository is marked UNVERIFIED.

## What was examined, and why it is safe

### SQL injection: the product search
- The search text comes from the address (`ProductListAddress.cs:84`). It loses its invisible characters and is capped at the name's maximum length (`GetProductListQueryHandler.cs:36-42`). It then goes into a LINQ `Contains` (`ProductReadRepository.cs:52-57`).
- The collation given to `EF.Functions.Collate` is a compile-time constant (`Collations.cs`), never user input. This matters because a collation name is written into the SQL text and cannot be a parameter.
- The sort field is an enum mapped by a closed `switch` (`ProductReadRepository.cs:90-98`), so no column name comes from the client.
- A search for `src` uses of `FromSql`, `ExecuteSql` and `SqlQuery` found none. The raw SQL that this PR adds is in tests only, and is fixed text.
- UNVERIFIED (EF Core): that `Contains` over a collated column sends the value as a parameter and escapes the `LIKE` wildcards. `ProductPageTests` has cases for `%`, `_`, `[a-z]` and `\`. A failure to escape would only widen a search over products that the user may already read.

### Allowlist of the REST datasource (`DataSourceGuard.cs`)
This is the most security-relevant change. The guard is stricter than before in every respect but one: it now ignores the case of field names.
- **Case-insensitive names (`:45-46`).** `ProductListDto` has no two properties that differ only by case, so another spelling cannot reach a different field. The comparison is ordinal, so host culture does not affect it. Dotted paths such as `Name.Length` still do not match.
- **Sort and group (`:89-126`).** Null entries, missing selectors, group intervals and an expanded last group are refused. Every selector is checked.
- **Filter (`:221-309`).** The old walk let through some forms without checking them. The new one is recursive and refuses by default:
  - Every condition must have an allowlisted field, a known operation and a scalar value.
  - Negations and nested groups are walked to the bottom.
  - I looked for a form that the guard and the loader could read differently, and so carry an unchecked field through. I found none.
- **`select` and `totalSummary` (`:149-159`).** They used to pass unchecked and are now refused outright. This closes a way to name fields outside the allowlist.
- **Appended tiebreaker (`:192-210`).** Its selector is a server constant that the constructor checks against the allowlist (`:48`). Only its direction follows the client.
- **Data in reach.** The loader works on the `ProductListDto` projection (`ProductReadRepository.cs:25-44`), not on entities. Its rows already contain all eight fields for any caller with `CanRead`, including the two that cannot be sorted or filtered. A bypass of the allowlist would therefore disclose nothing new.
- UNVERIFIED (DevExtreme.AspNet.Data 5.1.0): how the loader reads each filter form, and that the parser reads no option the guard ignores. `EveryOptionThatTheLibraryReads_ShouldBeServedOrRefused` is there to hold the second point.

### Authentication and authorization
- No policy, route, authentication or rate-limit code is in the diff.
- `CanRead` is still on the datasource (`ProductsController.cs:146`), the unit list (`UnitOfMeasuresController.cs:48`) and the product page (`ProductList.razor:11`). Write actions still require `CanWrite`, and the default-deny fallback policy stands (`Program.cs:47-49`).
- The page still reads through `UseCaseInvoker` (`ProductList.razor:241`).
- The new collations are set in `EnvanexDbContext` only. The migration alters `Products`, `UnitOfMeasures` and `Warehouses`, and no Identity table. User names, roles and tokens are therefore compared as before.

### Cross-site scripting
- The new markup prints one formatted integer through normal Razor encoding (`ProductList.razor:101-104`, `ProductText.cs:27`). Product names and codes are still rendered as encoded text.
- `src` contains no `MarkupString`.
- Guard errors repeat the client's selector (`DataSourceGuard.cs:96`, `:108`, `:245`). They are returned as the `detail` of a ProblemDetails response (`ProductsController.cs:152-155`), which is not HTML. The old code repeated it in the same way.

### Migration and data integrity
- The migration has only fixed `AlterColumn` and `CreateIndex` calls, with no raw SQL, seeded accounts or permission changes.
- Codes use `Latin1_General_100_CI_AS`, and the unique indexes on codes stay in the model. No authorization decision depends on comparing these columns.
- UNVERIFIED (SQL Server and EF Core): that the unique indexes are rebuilt during the column change. `MigrationTests` compares every index before the migration and after the rollback.

### Data exposure, secrets and unsafe deserialization
- No new logging, debug output or response fields in `src`.
- The unit list returns the same four fields as before, now ordered and limited to 1,000 rows (`UnitOfMeasureReadRepository.cs:23-35`).
- I saw no real credentials in the diff. The only password literal is a throwaway account in a test (`ProductListVolumeTests.cs`) [redacted], and test-only files are excluded.
- The model binder is unchanged. It fills a fixed options type and turns a parse failure into a generic model error (`DataSourceLoadOptionsModelBinder.cs:15-27`).
- The seeder's only change is `AsNoTracking` on a read (`SampleCatalogueSeeder.cs:43`). It still runs only when configuration enables it.

### Other categories
- The changed code runs no system commands, opens no files from user input, parses no XML in production code, makes no outbound requests and uses no cryptography.
- The changes to `CLAUDE.md`, `docs/` and `thoughts/` are documentation, which the brief excludes.

## Not reported
Resource-use questions, such as search scans, deeply nested filters and large skips, fall under the brief's denial-of-service exclusion and were not assessed as findings.
