Verdict: DB_APPROVED
Reviewer: db-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 2
Range: 10fc45f6e871705b3ca606ae6c74a07426ee999f..8f79e2a0aa0b91a655207b520601588c7c5220df
Head: 8f79e2a0aa0b91a655207b520601588c7c5220df

## Findings

### How this review was done

- **What the plan asks.**
  - The Phase 2 row of the DB review (plan:561) adds no query.
  - It asks for "Frequency and fan-out on every cookie-carrying request" of Phase 1's read.
  - The caller names two cases, parallel requests and re-executed requests, to be measured against the baseline.
- **Citations.**
  - `plan:N` is line N of the plan at HEAD (blob 9425486a, per the caller).
  - file:line is that file at HEAD as I read it. The caller's `git status --short` printed nothing, so the working tree
    is HEAD.
- **Read in full:**
  - the path: SessionCookieValidator.cs, EnvanexAuthenticationEvents.cs, SessionVerdictService.cs,
    JwtAuthenticationExtensions.cs, SessionStateReader.cs, IdentityInfrastructureExtensions.cs, DependencyInjection.cs,
    IdentityDbContextOptionsExtensions.cs and Program.cs;
  - the configuration and inputs: appsettings.json, appsettings.Development.json, App.razor, Directory.Packages.props
    and global.json;
  - the three DBR-1 records: process-1/facts.txt, process-2/facts.txt and plan-1.sqlplan. Their SHA-256s are the
    caller's and equal plan:586-596;
  - the Phase 1 db-review and Phase 2 code re-review r2;
  - SessionReaderControl.cs, ControllableSessionStateReader.cs and SessionTestHost.cs.
- **Read in part:**
  - the plan: :1-160, :259-299 (H17), :362-487 (H18 to H27), :491-827, :826-1063 (Phase 1, C1 to C11), :1141-1341
    (fixtures and the two session-host rules), :1359-1642 (Phase 2 in full), :2686-2731 and :2751-2841;
  - CookieSessionRevalidationTests.cs:1-160, :255-334 and :500-700;
  - CookieAuthHelper.cs:51-65 and :172-215, and EnvanexWebApplicationFactory.cs:20-64;
  - the DBR-1 harness, Dbr1Measurement.cs.txt:265-294 and :470-510;
  - the plan review of 2026-11-08 at :110-139 and :390-414 (Q5).
- **Grep over src:**
  - `EnableRetryOnFailure|CommandTimeout|AddDbContextPool|AddPooledDbContextFactory`: no hit.
  - `SetCommandTimeout|ExecutionStrategy|AddInterceptors|QuerySplittingBehavior|AsSplitQuery|UseLazyLoadingProxies|MaxConcurrentConnections|AddRequestTimeouts|DisableRateLimiting|EnableRateLimiting`:
    only the login policy's two `[EnableRateLimiting]` uses.
  - `ISessionStateReader|PersistKeys|AddDataProtection|SessionStore|ITicketStore`: only the reader's interface, its
    registration (IdentityInfrastructureExtensions.cs:60) and its one resolver (SessionVerdictService.cs:253).
  - Glob finds no file under `db/`.
- **Learn pages:**
  - EF Core, "Advanced Performance Topics": EF "generally opens connections just before each operation (e.g. query),
    and closes it right afterwards, causing it to be returned to the pool".
  - EF Core API, `RelationalDatabaseFacadeExtensions.SetCommandTimeout` (efcore-10.0): with no value set, the
    provider's default applies.
  - Microsoft.Data.SqlClient, "SQL Server connection pooling", "Connection strings" and "Connection options":
    - one pool per exact connection string, per process;
    - `Max Pool Size` 100;
    - `Connect Timeout` 15 s, which includes the wait for a pooled connection;
    - `Command Timeout` 30 s;
    - `Pool Blocking Period` Auto, which turns blocking off for Azure SQL endpoints;
    - idle connections cleaned up after about four to eight minutes, as implementation behaviour.
  - "SQL Server connection pooling (ADO.NET)": the blocking period after a timeout or login error.
  - "Asynchronous programming" and "Execute a command":
    - "Cancellation is best effort";
    - `Connect Timeout` covers pool waits, and `CommandTimeout` covers execution and network-read waits.
  - "Event counters in SqlClient": the counters, and the `dotnet-counters` command.
  - ASP.NET Core, "Handle errors" (the aspnetcore-11.0 view): a status-code re-execution "runs routing again, followed
    only by the middleware registered after the status code pages middleware", with `UseRateLimiter` as the example.
  - The API pages of `UseStatusCodePagesWithReExecute` and `UseExceptionHandler(IApplicationBuilder, String, Boolean)`:
    the flag "Whether or not to create a new IServiceProvider scope", and "reset the request path, and re-execute the
    request".
  - ASP.NET Core, "Serve static files": fingerprinted assets are cached `immutable`, "the browser never requesting
    the asset again until it changes".
  - "What's new in ASP.NET Core in .NET 10": framework static assets are preloaded through `Link` headers.
- **No shell.**
  - I ran no test, query, git, docker or dotnet command, and I captured nothing.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.
  - The commits, blobs, name-status, diffs, hashes and `git ls-files` output are the caller's, taken as given.
- **Decisions.**
  - H1 to H27 bind as recorded. H8 (plan:88) is the human's decision, and this review does not re-decide it.
  - Out of scope: Phase 3's circuit and its frequency (H22), Phase 4's query, and every deploy question.
- No connection string, password, password hash or security stamp is quoted here.

### What Phase 2 changes for the database

- **Nothing in the schema or the data.**
  - Phase 2 adds no query, schema, migration, transaction or write.
  - The caller's name-status lists three src files, all under src/Envanex.Web. None is under `Migrations/`,
    `Persistence/` or `db/`.
- **One new call path.**
  - The cookie scheme's `OnValidatePrincipal` (EnvanexAuthenticationEvents.cs:59, :83-84) calls
    `SessionCookieValidator.ValidatePrincipalAsync`.
  - On a due pass, that calls `CheckAsync` (SessionCookieValidator.cs:79). `CheckAsync` reads through
    `ReadInOwnScopeAsync` and `SessionStateReader.ReadAsync` (SessionVerdictService.cs:151, :252-255).
- **What reaches the database, per authentication pass, by reading.**
  - A pass that is not due: nothing (SessionCookieValidator.cs:71-75).
  - A pass rejected by the local check, unreadable or at or past the cap: nothing (:63-69).
  - A due pass: one `ReadAsync`. The only exception is `CheckAsync` returning before the read, when the cap has
    come or the deadline has already passed (SessionVerdictService.cs:113-132).
  - The renewal (SessionCookieValidator.cs:85-91) and the rejection (:107-116) add no database I/O:
    - the cookie scheme has no `SessionStore` (JwtAuthenticationExtensions.cs:76-102; Grep);
    - Data Protection is not persisted to the database (Grep).
- **Which requests can make a read.**
  - Every path outside `/api` goes to the cookie scheme (JwtAuthenticationExtensions.cs:71-74).
  - `UseAuthentication` (Program.cs:186) runs before every endpoint, static assets included (:193; plan:1279).
  - `/api/*` is bearer-only, and bearer validation reads no user (plan:755). So the REST and grid data endpoints make
    no session read.
  - A request with no auth cookie never reaches the validator.
  - An expired cookie never reaches it either. That rests on the idle case, pending /gate.
  - A cookie the handler cannot unprotect is UNVERIFIED, as code re-review r2 records.

### The read at HEAD, by reading

- **Own scope, own context.**
  - `SessionVerdictService` is a singleton (JwtAuthenticationExtensions.cs:48), so its scope factory is the root one.
  - Each read gets one async scope (SessionVerdictService.cs:252). The reader is scoped
    (IdentityInfrastructureExtensions.cs:60), so each read has a DbContext of its own, never the request's.
- **The context.**
  - `AddDbContext`, not pooled, on `ConnectionStrings:EnvanexDb`, the same string `EnvanexDbContext` uses
    (DependencyInjection.cs:20, :31-35).
  - Its options set only the migrations history table (IdentityDbContextOptionsExtensions.cs:21-25). There is no
    command timeout, no retrying strategy and no interceptor (Grep).
- **The connection.**
  - EF opens it just before the query and closes it right after, back to the pool (Learn).
  - So a read holds one pooled connection from the open to the end of `FirstOrDefaultAsync`
    (SessionStateReader.cs:40).
- **The pool.**
  - It is one per exact connection string per process (Learn). Session reads therefore share one pool with every
    query the host makes.
  - Learn's defaults: `Max Pool Size` 100, `Connect Timeout` 15 s, `Command Timeout` 30 s.
  - The deployed string is not in the repository (appsettings.json:3 is empty). The values that apply on the target
    are UNVERIFIED.
- **The deadline.**
  - `ApplyBefore` is `min(t_c + ValidationDeadline, cap)` (SessionVerdictService.cs:108-111): 15 s with H17's values
    (appsettings.json:31).
  - The wait ends there (:157).
  - The read keeps its scope and its sources until it ends (:244-262), and its token is cancelled at the deadline
    (:134, :139, :255). That is Phase 1's C6 (plan:1027-1046).
- **Async throughout.** Nothing on the path blocks, so an in-flight read holds no request thread while it waits.

### The per-call evidence: DBR-1, under H20 and H27

- **Two results, kept apart.**
  - process-1, under the original criterion: INVALID. Its one unmet condition is the command-plan match
    (process-1/facts.txt:135-138, :158-164).
  - process-2, under the criterion the human approved on 2026-11-23: VALID, with exactly one counted command
    (process-2/facts.txt:195-205, :230-236, :275-278).
- **What the measured call shows.**
  - One `sp_executesql` RPC (process-1/facts.txt:111-113). It declares `@userId` as `uniqueidentifier`, and the
    matched plan compiles it so (process-2/facts.txt:241).
  - The plan has Clustered Index Seeks on `PK_AspNetUsers`, on `PK_AspNetUserRoles` (prefix `UserId`) and on
    `PK_AspNetRoles`, joined by Nested Loops. It has no Key Lookup and no Warnings element (process-2/facts.txt:248-254).
  - From plan-1.sqlplan:
    - `DegreeOfParallelism` 1 and `GrantedMemory` 0;
    - `StatementSubTreeCost` 0.00987713;
    - `QueryTimeStats` `ElapsedTime` 0 and `CpuTime` 0 (ms), and `CompileTime` 4;
    - every statistic at `SamplingPercent` 100 with `ModificationCount` 0;
    - `QueryHash` 0xA250BEE95468E339.
  - The three primary keys are CLUSTERED in the measurement database (process-1/facts.txt:34-40). That settles the
    Phase 1 review's clustering question for that database only.
- **Its scope, exactly as recorded.**
  - **H20** (plan:391-399, :600-606) covers only the measured call:
    - the reader as at 27c0088, blob `1c351241`;
    - EF Core 10.0.11;
    - SQL Server 16.0.4265.3 at compatibility level 160 (process-1/facts.txt:23-24);
    - 10,000 users, 10,000 user-role rows and 2 roles (:25-33), with FULLSCAN statistics.
  - **H27** (plan:478-480, :607-611): `Microsoft.EntityFrameworkCore` resolved to 10.0.11 for
    `Envanex.IntegrationTests` at 10fc45f. It says nothing about any other project or commit.
- **What carries to HEAD, and what does not.**
  - The caller's output shows that the reader's blob at HEAD is `1c351241bc176a2f4714d43a89d70b97d0216bdb`, the
    measured one.
  - The caller's output also shows that `git diff --name-only 27c0088 8f79e2a` printed nothing over `*.csproj`,
    `*.props`, `*.targets`, `global.json`, `*packages.lock.json` and `nuget.config`. So the package inputs tracked in
    Git are the same at both commits.
  - That is all it shows. It does not show that EF Core, its SQL Server provider and Microsoft.Data.SqlClient resolve
    to the same versions at HEAD:
    - no lock file and no `nuget.config` is tracked (the caller's `git ls-files`);
    - `Microsoft.Data.SqlClient` is not pinned. Directory.Packages.props:17-18 pin EF Core's packages, and :53-54
      record that central transitive pinning is off;
    - global.json:3-4 lets the SDK roll forward (`latestFeature`).
  - The resolved versions are therefore UNVERIFIED. The list at the end names what settles them.
  - DBR-1 measures neither frequency nor concurrency (H22, plan:441-443). Every frequency judgement below is mine,
    by reading.
  - The target's server version, size, statistics and isolation are not measured. Hosting is not decided
    (plan:728), and DBR-2 stays open (plan:617-618).
- **The Phase 1 review.** Its single-command expectation holds for the measured call, and its `-r1` rule is not
  triggered (plan:612-613).

### The scale this review judges against

- **The plan states no session count, request rate or traffic profile.**
  - The traffic profile is the human's input to 7c's limiter (plan:60).
  - H17 calls the values "the starting configuration of PR 7's demo, not as values for a pilot" (plan:267-268).
  - The one recorded size is DBR-1's (plan:391-393).
- **HEAD ships one host-wide limiter.**
  - It is a fixed window of 100 requests per 60 s, shared by all clients in one partition (appsettings.json:5-8;
    Program.cs:101-109).
  - It runs before `UseAuthentication` (Program.cs:169, :186), so it caps every original pass.
  - The test hosts switch it off (EnvanexWebApplicationFactory.cs:49), so no Phase 2 case runs under it.
  - 7c redesigns its partitions and exemptions (plan:60, :62).
- **The judgement.** I judge "acceptable" at that scale, by reading. Whether the target carries the load is
  UNVERIFIED; H17 requires that it be measured on the real host.

### Baseline

- **Code.**
  - A pass that is not due returns before any read (SessionCookieValidator.cs:71-75).
  - The first due pass renews with `ValidatedAt = ⌊t_c⌋` of its own check (:85-91).
  - A client that stores that cookie is not due again for `RevalidationInterval`.
- **Cases (pending /gate).**
  - `Cookie_BeforeTheIntervalElapses_ShouldNotReadTheStoreOrRenewTheCookie` (CookieSessionRevalidationTests.cs:102-123):
    zero reads, and no auth `Set-Cookie`.
  - `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce` (:515-543): one read for four
    requests on one cookie container.
- **Frequency.**
  - For a client that stores renewals, there is at most one burst of reads per cookie jar per 15 minutes of
    activity. An idle session reads nothing.
  - Across the host, the steady state is about (active cookie jars × burst size k) / 900 s.
  - The plan states no count of active jars.

### Case 1: parallel requests carrying one due cookie

**What the code at HEAD does.**
- Each pass decides "due" from its own request's ticket and its own clock read (SessionCookieValidator.cs:62, :71).
  Nothing is shared between passes (H8).
- So k passes that carry one due cookie each run `CheckAsync` (:79):
  - each with its own `t_c` and its own `ApplyBefore` (SessionVerdictService.cs:97, :108-111);
  - each in its own scope with its own DbContext (:252).
- Each `Valid` renews its own response (SessionCookieValidator.cs:85-91; plan:1442-1443).

**What the case pins.**
`Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore` (CookieSessionRevalidationTests.cs:545-599). All
of it is pending /gate.
- **Its setup.**
  - Four clients that never store a renewal (CookieAuthHelper.cs:200-215, `HandleCookies = false`). Each sends one
    request after the interval.
  - Each reader call runs under `SnapshotAndHold`, which (SessionReaderControl.cs:301-329; plan:1219):
    - reads the real store at once, with `CancellationToken.None` (:311);
    - signals only after that read (:317-322);
    - is then held (:324).
- **Its assertions.**
  - `WaitForCallAsync(4)`, then a check that no call has completed (CookieSessionRevalidationTests.cs:570-571).
  - Four 200s, each renewing its response (:577-581).
  - Exactly four calls (:583).
- **What that pins.** Four due passes make four reader calls, and the four calls are alive at once in four scopes.
  Each pass renews.
- **What it does not pin.** It does not show four SQL commands running at once, or four connections open at once.
  - Each held call's SQL read had returned before its signal.
  - By Learn's EF rule, that read's connection was back in the pool during the hold.
  - "Four reads in flight" (:569; plan:1560) is true of reader calls, which is the fixture's unit. It is not a claim
    about the server.

**Concurrent SQL commands, by reading.**
- **One command per read.** That holds for the measured call (DBR-1), and each read uses a connection of its own. So
  k reads that overlap in time are up to k concurrent `sp_executesql` requests on the server.
- **They do not contend with each other.**
  - The measured plan runs at DOP 1 with no memory grant, so concurrent executions do not queue for a grant.
  - Readers of one user's rows take compatible shared locks under locking READ COMMITTED, and none with RCSI. They
    never block each other on locks.
- **Whether they overlap on the server** is a matter of timing. The measured call's server time was recorded as
  0 ms. It is UNVERIFIED.

**Open connections, by reading.**
- **One per read.** Each read checks out one pooled connection for the length of its query, so k overlapping reads
  hold up to k at once. They come from the pool that every query on the host shares.
- **Physical connections.**
  - The pool opens a physical connection only when no idle one is free (Learn).
  - After an idle spell the pool cleans up its idle connections (about four to eight minutes, Learn). A burst at a
    due moment may then need up to k new physical connections, each a full login on the target.
  - This is UNVERIFIED.
- **The request's own scope** holds no connection for the read, because the read runs in a separate scope.

**The burst a page load can make, by reading.**
- **Normally one read.**
  - The navigation request is normally the due one. Its renewal is a `Set-Cookie` header, which reaches the browser
    before the HTML that names the subresources. So the subresources carry the renewed cookie, and k = 1.
  - UNVERIFIED: whether the browser stores that cookie before it sends the requests the same response triggers. That
    includes .NET 10's `Link` preload headers for framework assets (Learn; App.razor:8).
- **When k > 1.**
  - Requests must already be in flight, or be sent, with the old cookie at the due moment. The plan review gives the
    examples (Q5, :123-128):
    - a page and its assets, when the page itself was not yet due;
    - an enhanced navigation beside a `/_blazor` reconnect;
    - several tabs.
  - k is bounded by the number of requests the cookie jar has in flight at that moment, not by time.
- **The count at HEAD.**
  - App.razor names five cookie-carrying static URLs (:9-13, :20). Four go through `@Assets`, which are fingerprinted,
    and Learn says the browser never requests them again until they change. The fifth is `favicon.png`.
  - The circuit's negotiate and transport requests follow the script's download, so they usually carry a renewed
    cookie.
  - So for one page on a cold cache, k is at most about five, and fewer on a warm cache.
  - 7b's Radzen assets raise this number (plan:60).
- **After the burst.** Once the first renewal is stored, the jar reads nothing until the next interval. Every renewal
  stamps the `t_c` of its own check, so the next due moment moves by no more than the burst's own spread.

**Against the baseline.** The baseline makes one read per due moment per jar, and a burst makes k. The interval
between due moments stays at 15 minutes.

**ValidationDeadline and the fail-closed policy.**
- **No shared deadline.**
  - k passes have k deadlines. Each is `min(t_c + 15 s, cap)` from its own `t_c`, with H17's values (plan:267-276,
    :1422-1424).
  - No pass waits longer than 15 s, and no pass retries. Each is decided once, fail-closed (plan:1438-1439).
- **When the store answers in time,** each pass renews its own response.
- **When it does not,** each pass rejects on its own:
  - it rejects as `DeadlineExceeded` (SessionCookieValidator.cs:94-101), clears the cookie (:113) and logs 3101;
  - the k reads keep running in their own scopes after their deadlines (C6);
  - so a slow store meets up to k abandoned reads per jar at once. Each may hold a pooled connection until its
    cancellation takes effect or SqlClient's own timeouts end it;
  - when that happens is UNVERIFIED (Learn, "Cancellation is best effort"; plan:1039-1043).
- **Mixed outcomes are possible.**
  - One pass may fail while a sibling's read succeeds. The session then survives or ends with whichever response the
    browser processes last (plan:1442-1443).
  - That follows from H8 and is a matter of session semantics, not a data risk. I record it and do not re-decide it.

**Where DBR-2 matters.**
- **Reads against each other: no.** Concurrent reads of one user's rows never block each other, whether RCSI is on or
  off.
- **Reads against writers: yes.**
  - With locking READ COMMITTED (RCSI off, the SQL Server default), all k reads wait behind any uncommitted write to
    that user's row or role rows.
  - A write held past 15 s turns all k passes into `DeadlineExceeded` rejections, and leaves k reads waiting on the
    lock.
  - With RCSI on, the reads see the last committed version and do not wait.
- **Who writes.**
  - Phase 2 adds no writer.
  - The long writer is Phase 4's lifecycle transaction on the demo account (the Phase 1 review, DBR-3).
  - Every demo visitor shares that account (plan:786). So under locking READ COMMITTED, one such transaction meets
    every demo session that falls due while it runs.
- Whether RCSI is on in the target database is UNVERIFIED (DBR-2).

**Acceptable at the stated scale? Yes, by reading.**
- k is a burst per due moment, bounded by the browser's requests in flight, not a rate. After it, the jar reads
  nothing for 15 minutes.
- Each read is one statement. Its measured plan is three single-row seeks, at DOP 1 with no memory grant (H20's
  scope).
- At HEAD, the limiter caps original passes host-wide at 100 per 60 s.
- Three things are not measured: the target's capacity, the real k, and the connections used. H17's measurement
  covers them.

### Case 2: re-executed requests

**What the code at HEAD does.**
- **Where the two re-executions sit.**
  - `UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true)` is at Program.cs:171.
  - `UseExceptionHandler("/Error", createScopeForErrors: true)` is at :152. It is registered only outside Development
    (:150-155).
  - Both run before `UseAuthentication` (:186).
- **What Learn says.**
  - A status-code re-execution runs only the middleware registered after it.
  - Both overloads can create a new `IServiceProvider` scope.
  - The exception handler resets the path and re-executes.
- **So each re-execution is one more pass.**
  - It runs `UseAuthentication` again, in a new scope, with the same request cookie.
  - The plan reads that a new scope resolves a new authentication handler, so the pass is not answered from the first
    pass's result (plan:1446-1447). That is UNVERIFIED until the cases are green.
  - If the first pass was due and accepted, the second pass reads the same cookie on a later clock. So it is due, and
    it reads again (SessionCookieValidator.cs:62-79).
- **After a rejected first pass.**
  - On the two tested paths, a rejected first pass turns the request into the cookie challenge's 302. Both paths sit
    behind the fallback policy (Program.cs:35-44), and a 302 is not re-executed. There, the extra read follows only an
    accepted pass.
  - On an anonymous-open endpoint (static assets, `/login`, `/Error`, `/not-found`, `/_blazor`), a failure after a
    rejection is re-executed. The re-execution reads again and rejects again. That is still one read per pass.
- **Sequential.** The re-execution starts after the first pass's read has returned and the endpoint has set its
  status. So one request never holds two session-read connections at once from these passes. This is by reading.
- **The limiter.**
  - The limiter (:169) runs before the status-code pages (:171). By Learn's rule, a status-code re-execution is not
    limited again.
  - The exception handler runs before the limiter, so by reading its re-execution passes the limiter again. That is
    UNVERIFIED, and the decision does not depend on it.

**What the cases pin.** Each case runs on a host of its own (plan:1563-1570), and both are pending /gate.
- `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass`
  (CookieSessionRevalidationTests.cs:601-617): one due request to an unmatched page path answers 404 with the
  not-found page, and makes two reads (:616).
- `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass` (:619-634): one due
  request to `/session-test/throw` answers 500 with `/Error`'s body, and makes two reads (:633). That host is not in
  Development, because the case asserts `/Error`'s body (:632).

**The three-read count.**
- Three reads, for a status-code re-execution that throws, is the plan's inference (plan:1446).
- No case combines the two re-executions, so the count stays UNVERIFIED even when both cases are green.
  plan:1447-1448's "the two re-execution tests settle them" covers the two-read counts only.
- The database does not care which count is right. On any reading it is a small constant per request, on a path that
  runs only when the not-found page itself fails.

**Against the baseline.**
- A re-executed due request makes two reads (three by inference) where a plain one makes one.
- The next due moment does not move, because both passes stamp the `t_c` of checks inside the same request.

**Acceptable? Yes, by reading.**
- The factor is two, or three by inference, on the subset of due requests that end in a bodiless 4xx or an exception
  on a non-`/api` path. Most of those are 404s from mistyped or stale links.
- The extra read is sequential, so it adds no concurrency within a request.
- In Development there is no exception re-execution (Program.cs:150-155), so that path reads once there.

### When the store is slow or down

- **Fail-closed limits the count.**
  - A rejection clears the cookie (SessionCookieValidator.cs:113).
  - A browser that processes that response sends no due cookie until a new sign-in. A new sign-in's cookie is not due
    for 15 minutes, because `ValidatedAt` starts at the sign-in (plan:649-650).
  - So during an outage, each jar contributes its burst k, plus one read for each request it starts before the
    clearing response arrives.
  - A reload is one such request. It aborts the earlier request, whose pass propagates the cancellation and rejects
    nothing (plan:1435).
  - The result is a bounded burst, not a stream of one read per request. DBR-4 covers the exception.
- **Abandoned reads.**
  - Learn documents two driver bounds that hold whether or not the token takes effect:
    - `Connect Timeout`, default 15 s, for a pool wait;
    - `Command Timeout`, default 30 s, for execution and network-read waits.
  - src sets neither, so the deployed string's values apply. They are UNVERIFIED.
- **A saturated pool fails closed either way.**
  - `ValidationDeadline` (15 s) equals the default `Connect Timeout`.
  - If the check's deadline fires first, the verdict is `DeadlineExceeded`: C7 classifies by the deadline
    (SessionVerdictService.cs:178-187).
  - If the pool's timeout throws first, the verdict is `StoreFailed` (:189-194).
- **The pool is shared.** See DBR-5.

### Checklist

- **Schema and types: not applicable.**
  - No entity, configuration, migration or `db/` change: see the caller's name-status, and Glob finds no `db/` file.
  - No money column, quantity column, `RowVersion`, unique constraint or FK changes.
- **Immutability: not applicable.** The path only reads. It touches no `StockMovement` and no append-only table.
- **Migrations: none.**
- **Queries and indexes.**
  - **No new query.** The path's one query is Phase 1's.
  - **Index cover.** All three primary keys cover it: by schema (the Phase 1 review, item 3), and, for the measured
    call, by the actual plan (DBR-1).
  - **N+1: none.** Each due pass makes one read. No navigation is iterated, and nothing configures lazy loading
    (Grep).
  - **`IQueryable` escape: none.** The reader returns a materialised `SessionUserState` (SessionStateReader.cs:42).
  - **`AsNoTracking`: present** (:28).
  - **`DataSourceLoader`: not involved.** `/api/*` is bearer-only (JwtAuthenticationExtensions.cs:71-74), so grid
    endpoints make no session read.
- **Transactions: none.**
  - The read is an autocommit statement in its own scope.
  - There is no outbox, and no external call inside a transaction.

### Observations (no change required)

**DBR-4. The per-interval bound needs a client that stores the renewal. At HEAD, only the limiter caps a client that
does not. Info, an input to 7c.**
- **The bound's premise.** The baseline, one burst per jar per 15 minutes, holds only for a client that stores the
  renewing `Set-Cookie`.
- **A client that replays one cookie.** The fixture's own `CreateClientWithAuthCookie` is such a client
  (CookieAuthHelper.cs:200-215).
  - Every request it sends after `V + I` is due, reads once (SessionCookieValidator.cs:71-79), and renews a response
    the client ignores.
  - During an outage it ignores the clearing cookie as well.
- **The window ends** at whichever comes first:
  - the cookie's own expiry, `IdleTimeout` (8 h) after its issue (JwtAuthenticationExtensions.cs:90). The idle case
    shows the end (CookieSessionRevalidationTests.cs:258-291), pending /gate;
  - the cap, where the local check rejects with no read.
- **The rate.**
  - For such a client, the read rate is its request rate on non-`/api` paths.
  - The read adds at most one cheap statement per request, no more than any database-backed page costs.
  - What is new: static assets and the hub's negotiate touched no database before Phase 2. For a due cookie they now
    do.
- **At HEAD: bounded, and acceptable.**
  - The host-wide limiter admits 100 requests per 60 s for everyone, before `UseAuthentication` (appsettings.json:5-8;
    Program.cs:101-109).
  - So session reads stay within a small multiple of that, whoever sends the requests.
- **After 7c: possibly unbounded.**
  - 7c redesigns the limiter's partitions and exemptions, including a 429 class for the hub and assets (plan:60, :62).
  - If 7c exempts or loosens paths the validator runs on, nothing else caps this rate.
- **What would keep it bounded.**
  - Any cap on cookie-carrying requests that reach `UseAuthentication` on those paths. Or the human accepts the
    uncapped rate explicitly.
  - A rate cap shares no verdict and no read. Whether H8 bears on it, and which choice to make, are the human's
    decisions.
- **Suggested routing, the human's call.** Add "a session read per due cookie-carrying request" to the inputs that
  plan:60 lists for 7c's limiter.

**DBR-5. Session reads share one pool with every other query. Measure on the real host. Info.**
- **One pool.** Both contexts use one connection string (DependencyInjection.cs:20, :31-35), so they share one pool per
  process (Learn).
- **Saturation becomes rejections.**
  - A saturated pool, whatever saturates it, makes due checks wait.
  - Past 15 s those checks fail closed, so the saturation becomes session rejections. That is G = 0 as decided, and no
    data risk.
  - In the other direction, abandoned session reads hold pool slots until they end.
- **The blocking period.**
  - Learn: with pooling on, a timeout or login error makes subsequent connection attempts fail for a "blocking period"
    of 5 s, doubling up to a minute.
  - `Pool Blocking Period` defaults to Auto, which turns blocking off for Azure SQL endpoints.
  - On an endpoint where blocking applies, one failed open can fail the due checks of every session that falls due
    in that period. That is one of H17's "occasions on which a transient database error ends a fail-closed session".
  - Which opens it covers, and which endpoint the target uses, are UNVERIFIED. Hosting is not decided.
- **At HEAD's scale,** session reads alone saturating 100 slots is implausible by reading. It is not measured.
- **If 7c adds a retrying execution strategy** (plan:64):
  - one read could become up to 1 + retries commands on transient errors, where the measured call is one command;
  - the strategy's delays would count against the 15 s deadline;
  - that is an input for 7c's retry design.

### UNVERIFIED claims and what settles each

- **The counts the cases pin.** That is zero reads before the interval, one for sequential requests, four for the
  parallel case, and two for each re-execution case. The tester's /gate record settles them.
- **The mechanism behind the two-read counts.**
  - The claim: each re-execution resolves a new authentication handler in its new scope, and Learn's aspnetcore-11.0
    text on re-execution holds for the ASP.NET Core 10 shared framework the host runs.
  - Either settles it: the two re-execution cases green in /gate, or the framework's source at the resolved version.
- **Three reads for a status-code re-execution that throws.** No case covers it. Either settles it:
  - a case on a host of its own, whose `/not-found` throws for an accepted principal, counting the user's reads for
    one due request to an unmatched path;
  - on a host where that happens, the EF Core command log for that one request. That is EventId 20101, which
    appsettings.json:36-41 leaves at Information.
- **That the exception handler's re-execution passes the global limiter again.** Either settles it: the framework
  source at the resolved version, or a test on a rate-limited host. The decision does not depend on it.
- **SQL-level concurrency of k parallel due reads, and the pooled and physical connections they use.** On the real
  host, during k parallel due requests, both of these settle it:
  - an Extended Events session that records `rpc_completed` (timestamps and `session_id`) and login events;
  - SqlClient's event counters `number-of-active-connections`, `active-hard-connections` and
    `number-of-free-connections`, through `dotnet-counters monitor --counters Microsoft.Data.SqlClient.EventSource -p <pid>`.
- **When an abandoned read's command and connection end after its deadline.** C6's own steps settle it
  (plan:1039-1043). Either:
  - read Microsoft.Data.SqlClient's cancellation path at the resolved version;
  - or, on the target, observe a real-store read blocked past its deadline (`sys.dm_exec_requests`), with the counters
    above for the connection.
- **Whether EF Core passes the read's token to `SqlConnection.OpenAsync`,** so that a pool wait ends at the deadline.
  EF Core's relational connection source at the pinned version settles it (plan:1036-1039).
- **The deployed connection string's settings.** These are `Max Pool Size`, `Connect Timeout`, `Command Timeout` and
  `Pool Blocking Period`; Learn's defaults are 100, 15 s, 30 s and Auto. Reading the host's configuration settles it:
  read those keywords only, with credentials [redacted].
- **That the target keeps the shipped limiter,** `RateLimiting:Enabled` true at 100 per 60 s. The host's effective
  configuration settles it.
- **The resolved versions at HEAD.**
  - The packages: `Microsoft.EntityFrameworkCore`, `.Relational`, `.SqlServer` and `Microsoft.Data.SqlClient`.
  - The projects: `Envanex.Web` and `Envanex.IntegrationTests`.
  - Either settles it:
    - after a restore at HEAD, `dotnet package list --project <csproj> --include-transitive --no-restore` (H27's form,
      plan:608);
    - or each project's `obj/project.assets.json`.
- **The page-load burst k.** That includes whether the browser stores a due navigation's renewal before it sends the
  requests that response triggers, `Link` preloads included.
  - What settles it: a browser network trace of a page load at a due moment, with the reads counted for the same
    window through the EF Core command log or Extended Events.
  - It should be taken at HEAD, and again after 7b's Radzen assets.
- **Whether `READ_COMMITTED_SNAPSHOT` is on in the target database (DBR-2).**
  `SELECT is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()` settles it.
- **The target's capacity for this read rate, per-read latency there, and plan reuse across user ids.**
  - H17's measurement on the real host settles them, for example through Query Store runtime statistics for the
    reader's statement.
  - That statement can be found by the `QueryHash` plan-1.sqlplan records, if the target compiles the same text. That
    the text is the same is itself UNVERIFIED.
  - DBR-1's two instants (process-1/facts.txt:65, :67) bracket one call by the harness, on its read string's first
    use (Dbr1Measurement.cs.txt:278-282, :493-494). They are not a latency of the app's path.
- **That no read is made for an expired cookie.** The idle case, green in /gate, settles it.
- **That no read is made for a cookie the handler cannot unprotect.** Still UNVERIFIED, as code re-review r2 records.
- **That `db/` is unchanged in the range.** Glob finds no file under `db/` at HEAD.
  `git diff --name-only 10fc45f 8f79e2a -- db` settles it.

## Required changes

None.

- **What Phase 2 adds.** No query, schema, migration, transaction or write. It adds one call path, and every pass on
  it reads at most once.
- **Case 1.** A burst of k reads per due moment per cookie jar, with k normally 1, and at most about five for one
  page at HEAD.
- **Case 2.** Two sequential reads per re-executed due request, three by inference.
- **Clients that store renewals** make one burst per 15 minutes of activity.
- **Clients that do not** are capped at HEAD by the host-wide limiter. That cap is a 7c input (DBR-4).
- **Each read** is one statement. For the measured call (H20) it is three clustered seeks at DOP 1 with no memory
  grant.
- **Acceptable at the demo scale, by reading.**
  - The target's capacity, the connections used, and when an abandoned read ends are UNVERIFIED.
  - H17's measurement on the real host settles them.
- **The rule for re-running.** The verdict rests on the counts the four cases pin. If /gate shows another count, or
  the coder reports one, this review is re-run as `-r1`.
- **Deploy.** This verdict approves no deploy and loosens no deploy gate, #16 included.
