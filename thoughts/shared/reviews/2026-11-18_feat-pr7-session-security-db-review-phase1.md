Verdict: DB_APPROVED
Reviewer: db-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1
Range: 503cd552d49056449f075a4ccda35f5adf807cce..6f4393125214c20a7afda01658c17ac63dddf8b1
Head: 6f4393125214c20a7afda01658c17ac63dddf8b1

## Findings

### How this review was done

- **What the plan asks.** The plan's DB review row for Phase 1 (plan:433) asks two things about
  `SessionStateReader.ReadAsync`: the emitted SQL, and whether it seeks on the user key and on
  `PK_AspNetUserRoles`.
  - `plan:N` is line N of the plan as read from the working tree.
  - The caller gives the plan's blob as `da84b6a`. I cannot check that.
    `git rev-parse 6f43931:thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md` settles it.
- **Read in full:**
  - the code: SessionStateReader.cs, ISessionStateReader.cs, SessionUserState.cs,
    IdentityInfrastructureExtensions.cs, IdentityDbContextOptionsExtensions.cs,
    EnvanexIdentityDbContext.cs, EnvanexUser.cs, IdentityRoleSeeder.cs, EnvanexRoles.cs and both
    appsettings files;
  - the schema: both Identity migrations and the Identity model snapshot;
  - the tests and fixtures: SessionStateReaderTests.cs, SqlServerFixture.cs and IdentitySchemaTests.cs;
  - both Phase 1 code reviews.
- **Read in part:**
  - the plan: :74-160, :259-280, :364-447 and :614-1175;
  - the code: SessionVerdictService.cs:88-262 and DependencyInjection.cs:15-39;
  - the fixtures: SessionTestHost.cs:60-115 and CapturingLoggerProvider.cs:1-60;
  - the coder's recorded patches under `TestResults/feat-pr7-session-security/`. These are records, not git.
- **Grep over src:**
  - `QuerySplittingBehavior|AsSplitQuery|AsSingleQuery|EnableRetryOnFailure|AddInterceptors|ExecutionStrategy|UseLazyLoadingProxies|LogTo(|EnableSensitiveDataLogging|ConfigureWarnings`
    finds nothing.
  - `ClearProviders|AddConsole|Serilog|builder.Logging` under src/Envanex.Web finds nothing.
  - I also searched for the callers of `ReadAsync(` and `CheckAsync(`, for `BeginTransaction` and
    `TransactionScope`, and for the writers of `auth.AspNetRoles`.
- **Grep over TestResults:** `AspNetUserRoles|Executed DbCommand|SELECT TOP\(1\)` matches only the source
  comment inside the coder's patches. No command log and no execution plan of this query exists in the
  repository.
- **Learn pages:**
  - CREATE TABLE: a PRIMARY KEY defaults to CLUSTERED.
  - EF Core "Single vs. Split Queries": single-query mode is the default; the data-duplication section.
  - What's New in EF Core 6.0: a filtered collection in a projection becomes a LEFT JOIN of a derived
    table, and the last ORDER BY column is dropped.
  - EF Core "Performance Diagnosis" and "Simple Logging": `RelationalEventId.CommandExecuted` (20101) in
    `Microsoft.EntityFrameworkCore.Database.Command`.
  - `SET STATISTICS XML`, Query Profiling Infrastructure, `sys.dm_exec_query_plan_stats`, and the Query Store
    defaults in SQL Server 2022.
  - EF Core 9 breaking change: `MigrateAsync` throws on pending model changes.
- **No shell.**
  - I ran no test, query, git or docker command, and I captured nothing.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.
  - I wrote nothing under `TestResults/`. I had no evidence output to put there, and my write hook allows
    only `thoughts/shared/reviews/`.
- **H1 to H17 bind as the plan records them.**
  - H5 is why this review runs although "Touches schema?" is No (plan:105, :421-425).
  - H17's 15-minute interval applies to this statement from Phase 2 on (plan:434-435).
  - Nothing in this phase's query bears on `I + δ`, the absolute lifetime or G = 0.

### The query under review

SessionStateReader.cs:27-40 matches the plan (plan:433, :651-654) and the code review's reading (code review
F4). The working-tree text also matches the coder's recorded hunk (patch `…503cd55-20261117T204121`:78-96).

- **The query:**
  - `_context.Users.AsNoTracking()` (:27-28), then `Where(user => user.Id == userId)` (:29).
  - It projects `SecurityStamp` (:32) and `Roles` (:33-38). `Roles` is `UserRoles` joined to `Roles` on
    `RoleId = Id`, with `userRole.UserId == user.Id && role.Name != null` (:36), then `ToList()`.
  - It ends with `FirstOrDefaultAsync(ct)` (:40). There is no `UserManager`.
- **The context:**
  - `AddDbContext<EnvanexIdentityDbContext>` with `UseEnvanexIdentitySqlServer` (DependencyInjection.cs:34-35).
  - That method configures only the migrations history table (IdentityDbContextOptionsExtensions.cs:21-25).
- **The lifetime:**
  - The reader is scoped (IdentityInfrastructureExtensions.cs:60).
  - Its only caller creates one async scope per read, so each read gets its own context
    (SessionVerdictService.cs:252-255).

### Evidence for the plan's two questions, kept apart

**1. What runs: the SQL text and the commands one call sends. NOT OBTAINED, so UNVERIFIED.**

- **Why there is none.**
  - No command log of this query exists in the repository (Grep above).
  - The reader tests build their context with no logger (SqlServerFixture.cs:69-77). A run of
    SessionStateReaderTests therefore prints no SQL anywhere.
- **What settles it.** I describe these steps; I did not take any of them.
  - **(a) In Phase 1, by reading a sink that already exists.**
    - On the shared session host, the real `SessionStateReader` is resolved from DI
      (SessionTestHost.cs:85-87). Its context therefore logs through the host's logger factory.
    - `CapturingLoggerProvider` keeps every record it is given (CapturingLoggerProvider.cs:5-9). The host
      adds it beside the default providers and does not replace them (SessionTestHost.cs:89).
    - `appsettings.json:37-39` raises only `Microsoft.AspNetCore` above Information, so
      `Microsoft.EntityFrameworkCore.Database.Command` stays at Information.
    - So, by reading, `host.Logs.WithEventId(20101)` taken around one `ReadAsync` call holds one "Executed
      DbCommand" record per command, with its SQL text.
    - Reading those records needs a test or a debugger. That is a source change for the planner and the
      coder, not something I did.
  - **(b) From Phase 2, with no source change.**
    - Run the app against the compose database. The host keeps its default logging providers: Program.cs
      and src/Envanex.Web change none (Grep).
    - Each due cookie request then logs the same record for every command. Count the records for one
      request.
  - **(c) On the server.**
    - Run an Extended Events session that captures `sqlserver.rpc_completed` and
      `sqlserver.sql_batch_completed` while exactly one call runs.
    - Each completed event is one command. A parameterised call also shows the parameter's declared type in
      its `sp_executesql` parameter list.
  - `ToQueryString()` would print the text without executing anything, so it cannot show the command count.
- **What I expect. This is a prediction, not evidence.**
  - It rests on Learn's documented translations (EF Core 6.0's filtered-collection example and the
    single-query default) and on the absence of any query-splitting configuration in src.
  - The expected statement is a single one with this shape:
    - a derived table `SELECT TOP(1) <SecurityStamp>, <Id> FROM [auth].[AspNetUsers] WHERE <Id> = @<guid parameter>`;
    - a `LEFT JOIN` to a derived table over
      `[auth].[AspNetUserRoles] INNER JOIN [auth].[AspNetRoles] ON <RoleId> = <role Id> WHERE <Name> IS NOT NULL`,
      joined `ON <user Id> = <UserId>`;
    - `ORDER BY <user Id>, <UserId>, <RoleId>`. Since EF Core 6.0 the last identifier is dropped.
  - EF chooses the aliases and the parameter name.
  - This is the code review's UNVERIFIED expectation, restated. It is not a finding.

**2. What the server chooses: the actual execution plan. NOT OBTAINED.**

UNVERIFIED: whether the statement seeks on `PK_AspNetUsers` and on `PK_AspNetUserRoles`.

- **How to capture it.**
  - Take the SQL text from item 1, and use SQL Server 2022 with both Identity migrations applied.
  - Run that text through `sp_executesql` with an existing user's id, between `SET STATISTICS XML ON` and
    `OFF`. Learn: STATISTICS XML executes the statement and returns the actual plan.
  - Or capture the plan of the application's own execution with the `query_post_execution_plan_profile`
    event (Learn, Query Profiling Infrastructure). That avoids a manual session compiling its own plan under
    different SET options.
  - `sys.dm_exec_query_plan_stats` is not enough on its own. Learn says it may return only the root SELECT
    node for a simple OLTP query.
- **What to record:**
  - for each of the three tables: the operator (Clustered Index Seek or Scan), the index, the Seek Keys and
    ActualRows;
  - `SELECT COUNT(*)` of the three tables at capture time.
- **The expected form:**
  - `PK_AspNetUsers`: a seek with `[Id] = @p`.
  - `PK_AspNetUserRoles`: a seek with the prefix `[UserId] = <outer Id>`, under a nested-loops left outer
    join.
  - `PK_AspNetRoles`: a seek on `[Id] = [RoleId]`, with `[Name] IS NOT NULL` as a residual predicate, or a
    scan.
  - No Key Lookup, and no conversion warning on the parameter.
  - The outcome the plan's question guards against is a scan of `PK_AspNetUserRoles` under a hash or merge
    join.
- **The size caveat.**
  - A plan captured on the Testcontainers database (SqlServerFixture.cs:42) or on a fresh compose database
    shows the choice at a few rows per table. That figure comes from reading the fixtures and
    IdentityRoleSeeder; the actual counts are UNVERIFIED.
  - Such a plan says nothing about the choice at scale.
  - SQL Server caches one parameterised plan and reuses it for every user id. A plan compiled on nearly
    empty tables stays in use until something recompiles it.
  - The capture that answers the plan's question for Phases 2 and 3 is one at a representative size, taken
    after a statistics update.

**3. What the schema allows. OBTAINED from the migrations and the snapshot.**

This shows only that a seek is possible. It does not show that the server chooses one.

| Table | Keys and indexes | Predicate in the query | What the schema allows |
|---|---|---|---|
| `auth.AspNetUsers` | `PK_AspNetUsers (Id)` (InitialIdentitySchema.cs:55; snapshot :79). Unique filtered nonclustered `EmailIndex (NormalizedEmail)` (:207-213) and `UserNameIndex (NormalizedUserName)` (:215-221) | `Id = @p` | An equality on the whole key, so a singleton seek. `Id` is `uniqueidentifier` (:37; snapshot :28-30). A clustered PK also holds `SecurityStamp` (:44), so no lookup is needed |
| `auth.AspNetUserRoles` | `PK_AspNetUserRoles (UserId, RoleId)` (:136; snapshot :269); `IX_AspNetUserRoles_RoleId (RoleId)` (:201-205; snapshot :271) | `UserId = <user Id>` in the join; `RoleId` is read | An equality on the PK's leading column, so a prefix seek. The PK holds both columns the query reads. `IX_AspNetUserRoles_RoleId` cannot seek on `UserId` |
| `auth.AspNetRoles` | `PK_AspNetRoles (Id)` (:29; snapshot :182); unique filtered `RoleNameIndex (NormalizedName)` (:181-187) | `Id = <RoleId>` in the join; `Name IS NOT NULL` | One seek per role row. `Name` (:23) has no index, so its test is residual |

- **Clustering.**
  - Neither the migration nor the snapshot puts a clustering annotation on these three keys.
    `auth.RefreshTokens` shows what an explicit choice looks like (AddRefreshTokens.cs:34-35, :50; snapshot
    :139, :151).
  - So SQL Server's default applies. Learn, CREATE TABLE: "If CLUSTERED or NONCLUSTERED isn't specified for
    a PRIMARY KEY constraint, CLUSTERED is used if there are no clustered indexes specified for UNIQUE
    constraints."
  - These tables' unique indexes are created separately, as nonclustered indexes, so nothing else claims the
    clustered index.
  - Two runtime facts here are UNVERIFIED:
    - That EF's DDL omits the keyword:
      `dotnet ef migrations script -p src/Envanex.Infrastructure -s src/Envanex.Web --context EnvanexIdentityDbContext`
      shows it.
    - That the live tables are clustered on their PKs:
      `SELECT OBJECT_NAME(object_id), name, type_desc FROM sys.indexes WHERE OBJECT_SCHEMA_NAME(object_id) = 'auth'`
      shows it. No existing test checks this: IdentitySchemaTests.cs checks only the tables' schema and
      `EmailIndex`.
- **Types.**
  - Each compared pair is `uniqueidentifier` on both sides:
    - `AspNetUsers.Id` (:37) with `AspNetUserRoles.UserId` (:131);
    - `AspNetUserRoles.RoleId` (:132) with `AspNetRoles.Id` (:22).
  - The model maps `Id` to `uniqueidentifier` (snapshot :28-30), so nothing in the schema forces a
    conversion in front of a seek.
  - The parameter's type at runtime is UNVERIFIED. The `sp_executesql` parameter list in (c), or the plan's
    parameter list in item 2, settles it.
- **The size of `AspNetRoles`.**
  - The only writer in src is IdentityRoleSeeder.cs:28-43. It loops over `EnvanexRoles.All`, which is
    `[Administrator, Viewer]` (EnvanexRoles.cs:21).
  - So, by code, the table holds two rows. Rows inserted outside the application are not excluded.
  - At that size a scan costs about what a seek costs, so whichever the server picks is acceptable.
- **Rows per call.**
  - `PK_AspNetUserRoles` allows each user and role pair once, and only two roles exist. The result is at
    most two rows, one per role.
  - A user in no role gives one row of NULLs. An unknown id gives no rows.
  - So the duplication of `SecurityStamp` that a single query causes (Learn, "Data duplication") is at most
    one extra copy.

### Does the verdict depend on items 1 and 2?

- **Item 2: no.**
  - Phase 1 adds no production path that runs this statement.
  - The reader's only caller is `SessionVerdictService.ReadInOwnScopeAsync` (SessionVerdictService.cs:252-255).
  - Nothing in src calls `CheckAsync`. Grep finds only its definition (:88), and code review r1 found the
    same.
  - So in this phase the statement runs only in tests.
  - The access path starts to matter in Phase 2, with one read per due cookie (plan:434), and in Phase 3,
    with one read per circuit check (plan:435). The plan already gates both phases with a db-review.
  - DBR-1 explains why the capture must be in hand by then, and who can make it.
- **Item 1: in one respect only.**
  - The verdict accepts the "One query" of SessionStateReader.cs:11 and plan:651 on reading:
    - EF Core uses single-query mode when nothing configures splitting (Learn);
    - src configures no query splitting, no interceptor and no retrying strategy (Grep).
  - If a capture shows more than one command per call, that sentence is wrong. This review should then be
    re-run as `-r1`.
- **Otherwise, the SQL text does not change the verdict.**
  - What the statement returns is tested against the real SQL Server by the five reader tests. Whether they
    pass is for the tester's run to show; it is UNVERIFIED here.
  - A LEFT JOIN rather than an INNER JOIN is settled by behaviour:
    `ReadAsync_ForAUserInNoRole_ShouldReturnAnEmptyRoleList` (SessionStateReaderTests.cs:44-55) expects a
    non-null state for a user with no role.
  - The correctness of a verdict does not rest on the read being one statement either (DBR-2).

### Checklist

- **Schema and types: not applicable.**
  - Phase 1 has no schema change and no migration (plan:411, :419).
  - The coder's recorded patch lists 33 paths in its `diff --git` lines, none under `Migrations/`,
    `Persistence/` or `db/` (`TestResults/feat-pr7-session-security/phase1-coder-503cd55-20261117T204121.patch`).
    This is a record, not git.
  - The later patch touches two Web files only (`…phase1-coder-1bcd140-20261117T213001.patch`).
  - The Identity migrations folder holds only the two migrations dated 2026-09-18 and the snapshot (Glob).
  - No money column, quantity column, `RowVersion`, unique constraint or FK changes in this phase.
  - `git diff --name-only 503cd55 6f43931 -- src/Envanex.Infrastructure/Migrations src/Envanex.Infrastructure/Persistence db`
    printing nothing settles it.
  - The nullability of what the query reads matches the model:
    - `SecurityStamp` is nullable in the database (InitialIdentitySchema.cs:44) and in `SessionUserState`
      (SessionUserState.cs:7). The verdict treats a null store stamp as a mismatch
      (SessionVerdictService.cs:221-225).
    - `Name` is nullable (:23). The query filters it with `IS NOT NULL` (SessionStateReader.cs:36) before
      `IReadOnlyList<string>` carries it.
  - The `Cascade` on the Identity FKs (InitialIdentitySchema.cs:137-150) is the framework's schema. This
    phase does not change it, and it sits on no ledger or transactional table. The cascading deletes belong
    to Phase 4's db-review (plan:436).
- **Immutability: not applicable.** The reader only reads. It touches no `StockMovement` and no append-only
  table.
- **Migrations: none in this phase.**
  - The phase changes no model file (see the path list above).
  - EF Core 9 and later throw from `MigrateAsync` when the model has pending changes (Learn). The fixture
    migrates the Identity context on every run (SqlServerFixture.cs:228-229).
  - So drift in the Identity model would fail the tester's run. UNVERIFIED until that run.
- **Queries and indexes:**
  - **Index cover.**
    - See item 3. By schema, every table access has an index whose leading key matches its predicate, and
      the clustered default makes each of them covering.
    - Whether the server uses those indexes is item 2.
    - Where the server might choose a scan, a scan is acceptable for `AspNetRoles` at any size (two rows by
      code). For `AspNetUserRoles` it is acceptable only at today's size (DBR-1).
  - **N+1: none, by reading.**
    - The role list is a correlated collection inside the projection. Single-query mode translates it into
      the same statement.
    - No navigation property is iterated, and no lazy loading is configured (Grep).
  - **`IQueryable` escape: none.**
    - `ReadAsync` returns a materialised `SessionUserState` (SessionStateReader.cs:42).
    - The Application interface exposes only that type (ISessionStateReader.cs:15).
  - **`AsNoTracking`: present** (:28). The projection contains no entity type, so nothing would be tracked
    without it either (code review O5).
  - **`DataSourceLoader`: not involved.**
  - **Cancellation.**
    - `ct` reaches `FirstOrDefaultAsync` (:40).
    - SessionStateReaderTests.cs:79-93 covers a token that is already cancelled.
    - Whether SqlClient abandons a command that is already running is UNVERIFIED. The design does not rely
      on it (C6, plan:846-867).
- **Transactions:**
  - There is no outbox and no transaction. The read runs in its own scope with its own context
    (SessionVerdictService.cs:252-255).
  - src has no `BeginTransaction` and no `TransactionScope` (Grep). Phase 4 will add the first one.
  - No external call happens inside a transaction.

### Observations (no change required)

**DBR-1. Capture items 1 and 2 before Phase 2's db-review, by a step that has a shell. Info.**

- **Why it matters from Phase 2.**
  - Phase 2 runs this statement once per due cookie on every cookie path (plan:434). Phase 3 runs it once
    per circuit check (plan:435). Both run at H17's 15-minute interval.
  - A scan of `PK_AspNetUserRoles` would cost in proportion to the whole table, not to the user's roles,
    and it would do so on every check. That is the case the plan's question targets.
  - The nearly empty test database cannot show it, so the useful capture is at a representative size.
- **Who can capture it.**
  - The plan assigns these runtime facts to the db-reviewer (plan:433, :654), and a db-reviewer has no
    shell. Phase 2's and Phase 3's db-reviews will hit the same gap.
  - The step needs someone with a shell: the human, or a planned capture in a coder's turn, written under
    `TestResults/`.
  - Route (a) is the cheapest durable form. As a test, it would also turn "One query" into a guarded
    claim.
  - How to route it is for the human and the planner. It is not a Phase 1 change.

**DBR-2. Isolation: why "one statement" is a cost property here, not a correctness one. Info.**

- The read runs under the connection's default isolation level, READ COMMITTED.
- Whether the target database has `READ_COMMITTED_SNAPSHOT` on is UNVERIFIED.
  `SELECT is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()` settles it.
- Under locking READ COMMITTED, one statement can read the stamp before a concurrent change commits and read
  the role rows after it.
- A `Valid` verdict still needs the stamp unchanged at its read and the roles unchanged at theirs.
- Both reads start after `t_c`, and `ValidatedAt` records `t_c` floored (C2, plan:835-836;
  SessionVerdictService.cs:97-98, :151).
- So a `Valid` claims only that nothing changed before `t_c`, whether or not the reads mixed states. The
  same holds if the read were two statements.

**DBR-3. Blocking, for Phase 4's db-review. Info.**

- Under locking READ COMMITTED, this read waits on any uncommitted write to the user's row or to its role
  rows.
- Phase 4 adds a boot transaction that writes the demo account's rows (plan:436).
- A check that meets that transaction waits until it commits or until `ApplyBefore` (C5-C7,
  plan:841-874). If the deadline comes first, the session ends fail-closed with `DeadlineExceeded`.
- That outcome is consistent with G = 0. Whether it occurs in practice belongs to Phase 4's review of that
  transaction.

### UNVERIFIED claims and what settles each

- **The SQL text, and one command per call:** route (a), (b) or (c) under item 1.
- **Seeks on `PK_AspNetUsers` and `PK_AspNetUserRoles`, with the row counts at capture time:** item 2's
  capture. The answer that matters is the one taken at a representative size.
- **The three PKs are clustered on the live database:** the `sys.indexes` query under item 3.
- **EF's DDL omits the clustering keyword:**
  `dotnet ef migrations script … --context EnvanexIdentityDbContext`.
- **The parameter is sent as `uniqueidentifier`:** the `sp_executesql` parameter list in (c), or the plan's
  parameter list.
- **The five reader tests pass, and the Identity model has no pending changes:** the tester's run.
- **The range changes no migration, `Persistence/` or `db/` path:**
  `git diff --name-only 503cd55 6f43931 -- src/Envanex.Infrastructure/Migrations src/Envanex.Infrastructure/Persistence db`.
- **No `src`, `tests` or `db` change follows 260cb61:** `git diff --name-only 260cb61 6f43931 -- src tests db`.
- **Whether READ_COMMITTED_SNAPSHOT is on in the target database:** the `sys.databases` query under DBR-2.

## Required changes

None.

- **The query.** Phase 1's query is one read by key. It is untracked and cancellable, and it is
  materialised inside the repository.
- **Indexes.** By the migrations, every table access it makes has a supporting, covering index.
- **Schema.** The phase changes no schema, migration, transaction or write path.
- **What stays open.**
  - The plan's two runtime questions are UNVERIFIED, not answered.
  - The verdict does not rest on the seek question.
  - It rests on the single-command expectation only as stated above. If a capture contradicts that
    expectation, this review is re-run as `-r1`.
  - DBR-1 asks for both answers to be captured, by a step that has a shell, before Phase 2's db-review.
