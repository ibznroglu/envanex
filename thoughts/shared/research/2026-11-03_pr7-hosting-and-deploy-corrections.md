# Research: corrections to PR 7 topic 1 (hosting and deployment), C1 to C3

## Scope

This file corrects `thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md` ("the topic 1
file") on items C1 to C3 and collects the facts topic 2 needs. Where the two files conflict, this
file prevails.

## Corrections

**Evidence conventions.** `path:line` is a committed file at HEAD b6b6453 (branch
chore/pr7-research, per the session's git status; the researcher has no shell). "Topic 1 file:N" is
line N of the topic 1 file at HEAD. A Learn fact carries its URL; Learn "Last updated" dates are
not visible through the tools and are not marked. ADVISOR = provided by the human's advisor and
not verified by the researcher. UNVERIFIED = not established here; each says what would settle it.
No prices are stated.

### C1. WebSockets on Linux and Windows, and the platform's 429

**Statements in the topic 1 file that C1 affects (verbatim).**

- Topic 1 file:147-150: "**WebSockets setting.** The app's "Web sockets" setting defaults to **Off**;
  Blazor requires it **On** for the WebSockets transport; session affinity defaults to **On** [L10].
  Sticky sessions are not needed for a single server in a single process [L11]. The setting follows
  the content across a slot swap [L32]."
- Topic 1 file:172-176: "WebSockets cap: F1 allows 5 concurrent WebSocket connections per instance on
  both OSes [L1]; B1 Windows 350; Linux B1/S1 ~50K. One interactive page holding a circuit over
  WebSockets uses one connection. What SignalR does when the platform refuses a WebSocket beyond the
  cap (fallback to Long Polling or failure) is not documented: UNVERIFIED. SignalR uses Long Polling
  "when WebSockets isn't available" [L10]."
- Topic 1 file:177: "WebSockets setting default Off [L10]: with it Off, circuits run over Long Polling."
- Topic 1 file:638-640: "All transports are enabled by default [L12]; Long Polling is used when
  WebSockets is unavailable [L10] — e.g. the WebSockets setting Off (its default) [L10]; at the F1 cap
  of 5 per instance [L1] the behaviour is UNVERIFIED."
- Not affected: the table rows at topic 1 file:130-131 match the limits table (below). The topic 1
  file cites the Linux FAQ as [L41] (topic 1 file:940) for other facts but did not use its WebSockets
  answer.

**C1.1 Linux (code and custom container).** Learn's App Service on Linux FAQ, "Are WebSockets
supported?": "WebSockets are supported on Linux apps. The `webSocketsEnabled` ARM setting doesn't
apply to Linux apps since WebSockets are always enabled for Linux." and "WebSockets are now supported
for Linux apps on Free App Service plans. You can have up to five WebSocket connections. Exceeding
this limit results in an **HTTP 429 (Too Many Requests)** error."
(https://learn.microsoft.com/troubleshoot/azure/app-service/faqs-app-service-linux-new). Verified
this session. The limits table states "WebSockets per instance (Linux)": Free 5, Basic ~50K,
Standard ~50K, and footnote 7: "Linux apps are limited 5 concurrent WebSocket connections on Free
SKU and ~50k concurrent WebSocket connections per instance on all other SKUs."
(https://learn.microsoft.com/azure/azure-resource-manager/management/azure-subscription-service-limits#azure-app-service-limits).
A Microsoft Q&A answer agrees that the toggle is absent on Linux (https://learn.microsoft.com/answers/a/12471575;
community answer, lower authority).

**C1.2 Windows (code).** Learn documents a "Web sockets" general setting, set in the portal, with
`az webapp config set --web-sockets-enabled [true|false]` or `Set-AzWebApp -WebSocketsEnabled`
(https://learn.microsoft.com/azure/app-service/configure-common); that page states no default. The
Blazor host page and the SignalR publish page both say "The default setting is **Off**" and "Set
**Web sockets** to **On**", with no OS named
(https://learn.microsoft.com/aspnet/core/blazor/host-and-deploy/server/?view=aspnetcore-10.0#azure-app-service,
https://learn.microsoft.com/aspnet/core/signalr/publish-to-azure-web-app?view=aspnetcore-10.0#configure-the-app-in-azure-app-service).
Because the setting does not apply to Linux (C1.1), the default-Off statement can only bear on
Windows apps; Learn does not state a Windows default separately, so the Windows default rests on
those unqualified statements. Windows limits per instance: Free 5, Shared 35, Basic 350, Standard and
up Unlimited, bounded by `maxConcurrentRequestsPerCpu` (7,500 per small VM) (limits table above).
`WEBSOCKET_CONCURRENT_REQUEST_LIMIT` is a read-only app environment value, "Limit for concurrent
WebSocket requests", -1 for Standard and up with a per-VM limit; the page does not split it by OS
(https://learn.microsoft.com/azure/app-service/reference-app-settings#app-environment). What a Windows
app's front end returns beyond the Windows limit, or to an upgrade while the setting is Off, is not
documented on the pages read: UNVERIFIED (settle by opening one more concurrent WebSocket than the
limit against a Windows F1 app, and one with the setting Off, and recording the upgrade response).

**C1.3 The platform's 429 is not the application limiter's 429.**

- As stated in the brief: a platform 429 is answered before the request reaches the application, so
  it is not the application limiter's 429. Evidence status: the Linux FAQ attributes the 429 to
  exceeding the platform's WebSocket limit but does not name the component that answers it or say
  whether the request reaches the app. UNVERIFIED as a Learn statement; settled on the target by
  correlating a client-observed 429 on a `/_blazor` upgrade with the app's own request log (no
  entry means the app never saw it) and by reading the response against the body below.
- What the application limiter's 429 carries (src/Envanex.Web/Program.cs:74-99): status 429
  (:74, :78); `Content-Type: application/problem+json` (:79); a `Retry-After` header in whole
  seconds, rounded up, invariant culture, written only when the lease carries
  `MetadataName.RetryAfter` (:81-85); a ProblemDetails body with `Status` 429, `Title` "Çok fazla
  istek gönderildi.", `Detail` "İstek sınırı aşıldı. Lütfen bir süre bekleyip tekrar deneyin.",
  `Type` "https://httpstatuses.io/429" (:87-98). Tests assert problem+json, status, type and a
  positive `Retry-After` for the global limiter (tests/Envanex.IntegrationTests/Api/RateLimiterTests.cs:45-98)
  and the login policy (tests/Envanex.IntegrationTests/Api/LoginRateLimiterTests.cs:57-93); the
  researcher did not run them. `SecurityHeadersMiddleware` runs before the limiter (Program.cs:165,
  :169) and sets `X-Content-Type-Options`, `X-Frame-Options` and `Referrer-Policy` before calling
  the next middleware (src/Envanex.Web/Middleware/SecurityHeadersMiddleware.cs:16-21), so by code
  reading those headers are on the app's 429.
- The platform 429's body and headers are not documented on Learn: UNVERIFIED.
- Both sources can answer a `/_blazor` request: every request, `/_blazor` included, passes
  `UseRateLimiter` (Program.cs:169) in the one `"global"` partition (Program.cs:101-109; topic 1
  file:624-629, :635-640). A 429 on a circuit request is therefore not by itself the platform's;
  the ProblemDetails body above identifies the app's.

**C1.4 The Blazor/SignalR client when the WebSocket upgrade is refused.** Learn documents: "Long
Polling is used by SignalR when WebSockets isn't available or when the app is explicitly configured
to use Long Polling", and a console warning "Failed to connect via WebSockets, using the Long Polling
fallback transport. This may be due to a VPN or proxy blocking the connection."
(https://learn.microsoft.com/aspnet/core/blazor/host-and-deploy/server/?view=aspnetcore-10.0#signalr-configuration).
Learn does not document what the client does when App Service answers the upgrade with 429 (fall
back to Long Polling, or fail): UNVERIFIED. The observation that settles it: on Linux F1 with five
WebSocket circuits held open, open a sixth tab on an interactive page and record the sixth tab's
network log (status of the `/_blazor` upgrade; any later negotiate or Long Polling requests), the
browser console (the documented warning or an error) and whether the page becomes interactive,
alongside the app's request log. It cannot be observed yet: no component declares a render mode
(no `@rendermode` in src, re-checked; topic 1 file:185-187). Two further points, both UNVERIFIED:
the "All transports are enabled by default" sentence that topic 1 file:638 cites from [L12] sits in
the client-options section shown for the .NET client, and whether the Blazor client script also
tries Server-Sent Events is not established; whether Long Polling requests count against the
platform's WebSocket limit is not documented (they do pass the app's global limiter, topic 1
file:635-640).

**C1.5 What "5" counts.** The limit is on concurrent WebSocket connections per instance (limits
table row "WebSockets per instance"; footnote "5 concurrent WebSocket connections on Free SKU").
It is not a number of users or circuits. Learn states "Each browser tab requires a separate circuit"
(https://learn.microsoft.com/aspnet/core/blazor/security/?view=aspnetcore-10.0#server-side-blazor-authentication);
topic 1 file:173-174's "One interactive page holding a circuit over WebSockets uses one connection"
carries no source and is not stated on the pages read: UNVERIFIED. Because the behaviour beyond the
cap is not established (C1.4), neither the number of usable circuits nor the number of users served
can be derived from the figure 5.

**Corrected statements.**
- Replaces topic 1 file:147-150: On **Windows** apps the "Web sockets" setting exists, defaults to
  Off per Learn's OS-unqualified statement, and must be On for the WebSockets transport. On **Linux**
  apps (code and custom container) the setting does not apply and WebSockets are always enabled.
  Session affinity defaults to On and sticky sessions are not needed for a single process
  (unchanged). That the setting follows the content in a slot swap [L32] can only concern Windows
  apps, by the same reasoning (inference).
- Replaces topic 1 file:172-177: The per-instance WebSocket cap is 5 on F1 on both OSes; Windows
  Shared 35, Basic 350, Standard and up unlimited within `maxConcurrentRequestsPerCpu`; Linux ~50K on
  every non-Free tier. On Linux F1 a connection beyond 5 gets HTTP 429 from the platform; on Windows
  the response beyond the cap is not documented. The client's behaviour after a refused upgrade is
  UNVERIFIED (C1.4). On Windows with the setting Off, Learn's general rule is that SignalR uses Long
  Polling when WebSockets isn't available; on Linux the setting cannot be Off.
- Replaces topic 1 file:638-640: Long Polling is used when WebSockets is unavailable [L10], for
  example on a Windows app with the setting Off (its documented default). On Linux F1 beyond 5
  concurrent WebSocket connections the platform returns 429; whether the client then falls back or
  fails is UNVERIFIED.

### C2. Revalidation and the database

**Statements in the topic 1 file that C2 affects (verbatim).**

- Topic 1 file:92-93: "src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs:35 —
  30-minute revalidation interval (a DB read per connected circuit per interval)."
- Topic 1 file:242-244: "Once interactive components exist (topic 3), each connected circuit reads
  the security stamp every 30 minutes (RevalidatingIdentityAuthenticationStateProvider.cs:35). An
  open tab with a live circuit therefore queries the database every 30 minutes for as long as it
  stays connected."
- Topic 1 file:222-225 (table rows): "T ≈ 0 (one query), minimum billing | 820-1,352 | ~74-121"; "T =
  300 s (a five-minute visit), minimum billing | 1,025-1,557 | ~64-97"; "T = 300 s, billed at the
  2-vCore maximum the whole time | 4,560 (upper bound, 1,980 s tail) | ~21"; "Database never pauses
  (a session or query at least every 15 min) | 0.683 per second | allowance gone after ~146,400 s ≈
  **40.7 hours** (≈ 13.9 h at 2 vCores)".
- Topic 1 file:346: "keeping sessions open burns the allowance in ~41 h (H2)".
- Topic 1 file:842-844: "A database-touching health check or any always-open session exhausts the
  free allowance in about 41 hours (H2); after exhaustion under AutoPause the whole app, login
  included, is down until the 1st of the month."

**C2.1 The framework's revalidation loop (ADVISOR).** Provided by the human's advisor, who read
https://github.com/dotnet/aspnetcore/blob/v10.0.0/src/Components/Server/src/Circuits/RevalidatingServerAuthenticationStateProvider.cs:
in `RevalidationLoop` (lines 59-100) the `try` inside the loop handles only a
`TaskCanceledException`; for the loop's own token it ends the loop, otherwise it rethrows. Any other
exception from `ValidateAuthenticationStateAsync` leaves the loop and reaches the outer `catch`
(lines 95-99), which logs the error and calls `ForceSignOut`, so that circuit's revalidation ends.
The researcher's tools cannot read that source; this is recorded as provided, not verified. Learn
documents only the `false` path: returning `false` "flips the circuit's state to unauthenticated",
"doesn't affect the underlying authentication cookie", and "the next full navigation that occurs
before the cookie expires or is invalidated recreates the principal from the cookie"
(https://learn.microsoft.com/aspnet/core/blazor/security/?view=aspnetcore-10.0#server-side-blazor-authentication).
Learn does not describe the exception path.

**C2.2 Repository trace of the override.**

- src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs:37-80 contains no
  `try`, `catch` or exception filter (file read in full). The only exceptions the file raises itself
  are `ArgumentNullException` at :41 and :57 and `OperationCanceledException` at :60. The
  `await using` scope at :62 disposes on every exit and catches nothing. `ValidateAuthenticationStateAsync`
  returns the inner task directly (:43), so anything thrown in :55-80 reaches the base class's loop.
- First database call: :65, `userManager.GetUserAsync(principal)`. `UserManager<EnvanexUser>` is backed
  by the EF stores on `EnvanexIdentityDbContext` (src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs:39-57),
  so it reads `auth.AspNetUsers`; the exact SQL is framework-internal (UNVERIFIED). Whether
  `GetSecurityStampAsync(user)` at :77 issues a query or reads the loaded entity is framework
  behaviour: UNVERIFIED (settle with EF Core command logging).
- No retrying execution strategy on the identity context: plain `UseSqlServer`
  (src/Envanex.Infrastructure/DependencyInjection.cs:34-35; src/Envanex.Infrastructure/Identity/IdentityDbContextOptionsExtensions.cs:21-25).
- What :65 raises on a paused database, from the topic 1 file's facts: the first connection to a
  paused database triggers the resume and fails with error 40613 (topic 1 file:198); resume takes
  "generally about one minute", or "30 to 60 seconds or more" (topic 1 file:197); SqlClient's built-in
  open retry defaults to `Connect Retry Count` 1, `Connect Retry Interval` 10 s, `Connect Timeout` 15 s,
  with Learn inconsistent on the Azure-specific values (topic 1 file:304-310); a client-side timeout
  surfaces as error -2 and is not retried (topic 1 file:311). Topic 1 file:319-321 infers for the
  boot path that those retries "are likely to end before the resume completes"; the same reasoning
  applies to :65 and is equally UNVERIFIED at run time. The call therefore raises a `SqlException`
  (40613, or -2 on a client timeout). Whether EF Core's default, non-retrying SQL Server strategy
  surfaces it as is or wrapped in another exception type is not documented on the Learn pages read:
  UNVERIFIED. Neither form is a `TaskCanceledException`.
- Under C2.1, such an exception leaves the loop, is logged by the base class and ends in
  `ForceSignOut`. The same holds for an unreachable database (for example a reconfiguration, C3).

**C2.3 The `ThrowIfCancellationRequested` call at :60.** `CancellationToken.ThrowIfCancellationRequested`
throws `OperationCanceledException`
(https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken.throwifcancellationrequested?view=net-10.0),
and `TaskCanceledException` derives from `OperationCanceledException`, not the reverse
(https://learn.microsoft.com/dotnet/api/system.operationcanceledexception?view=net-10.0). A
`catch (TaskCanceledException)` as described in C2.1 therefore does not match it; under the
advisor's description it reaches the outer `catch`, which logs an error and calls `ForceSignOut`,
rather than the branch that ends the loop quietly. Whether the token passed in at :39 is the loop's
own token is not part of the advisor's description: UNVERIFIED (settle by reading the base class at
the tag). The window in which this can occur at run time is UNVERIFIED; its severity is not judged
here. Tests: tests/Envanex.IntegrationTests/Blazor/SecurityStampRevalidationTests.cs:40-62 call
`ValidateSecurityStampAsync` with `CancellationToken.None` and cover the stamp comparison only; no
file under tests/ references `ForceSignOut`, `RevalidationInterval`, or a failing or cancelled
revalidation (grep).

**C2.4 Consequence (fact; runtime sequence UNVERIFIED).** A revalidation that fails on a paused or
unreachable database signs that circuit out and ends its revalidation (C2.1 with C2.2). The topic 1
file's pattern, a database query every 30 minutes for as long as a tab stays connected, holds only
while every revalidation succeeds. Arithmetic on the topic 1 file's own figures, not a prediction:
the free serverless database pauses about S + D + P = 20-33 minutes after its last query (topic 1
file:210-217, :315-317) and the interval is 30 minutes (RevalidatingIdentityAuthenticationStateProvider.cs:35),
so with no other traffic a circuit's next revalidation can find the database already paused; and a
30-minute revalidation alone does not meet the "never pauses" row's condition of "a session or query
at least every 15 min" (topic 1 file:225). What the user then sees, and whether a later full
navigation re-creates the principal from the cookie as Learn documents for the `false` path, is
UNVERIFIED. On a database without auto-pause (C3) the paused case does not arise; the unreachable
case does.

**C2.5 The H2 figures are scenarios.** The figures at topic 1 file:222-225 (about 64 to 121 isolated
visits; about 41 hours, 40.7 hours exactly, for a database that never pauses), repeated at :346 and
:842-844, are scenario calculations under the assumptions stated at topic 1 file:210-217 (isolated
visits, minimum billing, a 0.5-2 vCore configuration, pooled-connection idle time S of 4-8 minutes
documented as implementation behaviour, pause latency P of 1-10 minutes), with the inputs listed as
UNVERIFIED at topic 1 file:229-237. They are not predictions of visits or hours.

**Corrected statements.**
- Replaces topic 1 file:92-93: RevalidatingIdentityAuthenticationStateProvider.cs:35, 30-minute
  revalidation interval: one security-stamp read per connected circuit per interval while each
  revalidation succeeds; a revalidation that throws signs the circuit out and ends its revalidation
  (C2.1, ADVISOR).
- Replaces topic 1 file:242-244: Once interactive components exist (topic 3), each connected,
  authenticated circuit reads the user every 30 minutes (:35, first query at :65). The provider
  catches nothing (:37-80). If a revalidation fails because the database is paused or unreachable,
  the base class logs the error, signs that circuit out and stops revalidating it (ADVISOR), so the
  every-30-minutes pattern lasts only while every revalidation succeeds. Runtime sequence UNVERIFIED.

### C3. Azure SQL Basic in the DTU model

**Statements in the topic 1 file that C3 affects (verbatim).** The topic 1 file covers the free
offer and serverless only; these statements stay correct for what they describe, and the DTU model
is an addition.

- Topic 1 file:189: "### H2. Azure SQL free offer" (no DTU section exists).
- Topic 1 file:346: "outside the free tier, `--auto-pause-delay -1` disables pausing [L19] (paid)".
- Topic 1 file:760: "| Azure SQL outside the free offer | Serverless compute (vCore-s, min-billing
  rule), data storage, backup storage redundancy | [L16], [L17] |" (lists serverless only).
- Topic 1 file:825-827: "**The free SQL offer's auto-pause delay is fixed at 15 minutes** [L13], and
  the first connection to a paused database always fails with 40613 [L15]: with the current boot path
  (no retry, H3) a cold start against a paused free database can fail on every App Service tier."
  (A Basic database does not auto-pause, below.)

**C3.1 Basic tier limits** (https://learn.microsoft.com/azure/azure-sql/database/resource-limits-dtu-single-databases?view=azuresql):

| Item | Basic |
|---|---|
| Max DTUs | 5 |
| Included storage | 2 GB |
| Max storage | 2 GB |
| Max concurrent workers | 30 |
| Max concurrent logins | 30 |
| Max concurrent sessions | 300 |
| Max concurrent external connections | 3 (connections made through `sp_invoke_external_rest_endpoint`) |
| tempdb max data size | 13.9 GB |

Same page: "The Basic service tier provides less than one vCore (CPU)"; Basic is "placed on Standard
Page Blobs", HDD-based, "best suited for development, testing, and other infrequently accessed
workloads that are less sensitive to performance variability"; restores "may require a service
objective of S3 or greater". The DTU overview lists Basic's target workload as "Development and
production" (https://learn.microsoft.com/azure/azure-sql/database/service-tiers-dtu?view=azuresql#compare-service-tiers).
DTU utilisation is `MAX(avg_cpu_percent, avg_data_io_percent, avg_log_write_percent)`
(https://learn.microsoft.com/azure/azure-sql/database/service-tiers-dtu?view=azuresql#determine-dtu-utilization).
The same overview notes "You can get a free database in Azure SQL Database at the Basic service tier
with an Azure free account"; the terms and eligibility were not read: UNVERIFIED.

**C3.2 Auto-pause.** None in the DTU model. Serverless is supported only in the vCore model and "not
available in the DTU purchasing model"
(https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-overview?view=azuresql#purchasing-model-and-service-tier,
https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-faq?view=azuresql#general);
auto-pause and auto-resume are serverless features available in General Purpose (and in preview in
Hyperscale) (https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-auto-pause-resume?view=azuresql).
The DTU model "provides just the provisioned compute tier", compute "continuously provisioned
independent of workload activity"
(https://learn.microsoft.com/azure/azure-sql/database/sql-database-paas-overview?view=azuresql#compute-tiers).

**C3.3 Backup retention.** Basic: point-in-time restore retention 1-7 days, default 7; long-term
retention available up to 10 years
(https://learn.microsoft.com/azure/azure-sql/database/service-tiers-dtu?view=azuresql#compare-service-tiers;
https://learn.microsoft.com/azure/azure-sql/database/automated-backups-overview?view=azuresql#backup-retention).
In the DTU model differential backups default to once every 24 hours (same backup page). For Basic,
backup storage redundancy "is set at creation and can't be changed afterward"
(https://learn.microsoft.com/azure/azure-sql/database/modifiable-configuration-reference?view=azuresql#backup-and-restore).
In the DTU model, PITR backup storage for the default retention is part of the database price and
LTR storage is charged by consumption (automated-backups page, "Backup storage costs"; no amounts
stated here).

**C3.4 Transient faults and retry logic (Azure SQL Database, all tiers).**
- Reconfiguration events cause transient faults; "Most of these reconfiguration events finish in less
  than 60 seconds"; applications "should be built to expect these transient errors" and "implement
  retry logic in their code instead of surfacing them to users as application errors". A transient
  error during a connection attempt: retry the connection after a delay of several seconds. During a
  query command: do not retry immediately; after a delay, establish a fresh connection, then retry
  the command. Wait 5 seconds before the first retry, grow the delay exponentially up to 60 seconds,
  and consider a maximum number of retries
  (https://learn.microsoft.com/azure/azure-sql/database/troubleshoot-common-connectivity-issues?view=azuresql).
- Transient error codes include 40197, 40501 ("The service is currently busy. Retry the request after
  10 seconds"), 40613, 4060, 4221 and 615; a transient condition lasting over 60 seconds or recurring
  daily is a support case
  (https://learn.microsoft.com/azure/azure-sql/database/troubleshoot-common-errors-issues?view=azuresql).
- When worker or session limits are reached, "New requests are rejected ... and clients receive an
  error message"; error 10928 with Resource ID 1 is the worker limit, Resource ID 2 the session limit
  (https://learn.microsoft.com/azure/azure-sql/database/resource-limits-logical-server?view=azuresql#what-happens-when-resource-limits-are-reached;
  troubleshoot-common-errors-issues page above).
- SqlClient's configurable retry logic has a built-in list of 20 transient numbers (233, 997, 10060,
  4060, 4221, 1204, 1205, 1222, 10928, 10929, 40501, 49918, 49919, 49920, 40143, 40197, 40540, 40613,
  42108, 42109) (https://learn.microsoft.com/sql/connect/ado-net/internal-retry-logic-providers-sqlclient?view=sql-server-ver17#built-in-transient-error-list);
  a client timeout (-2) is not in it (topic 1 file:311).
- Pooling: `Max Pool Size` defaults to 100; each process has its own pools; server connections can
  reach `Max Pool Size` times the pools per process times the application instances
  (https://learn.microsoft.com/sql/connect/ado-net/connection-strings?view=sql-server-ver17#use-connection-pooling).
  Both contexts are built from the same `connectionString` value (DependencyInjection.cs:20, :31-35);
  overlapped restarts run two processes (topic 1 file:542-555).
- Repository: no application-level retry on either context (DependencyInjection.cs:31-35;
  IdentityDbContextOptionsExtensions.cs:21-25; topic 1 file:302-304).

**C3.5 Every place the application reaches the database on a normal path.** Authentication itself
reaches no database: JWT validation uses a symmetric key from configuration (topic 1 file:512-513)
and the cookie scheme has no `OnValidatePrincipal` (topic 1 file:247-248; no `OnValidatePrincipal`
or `OnTokenValidated` in src/Envanex.Web, grep). Which `UserManager`/`RoleManager` calls issue SQL,
and how many statements each issues, is framework behaviour: UNVERIFIED (settle with EF Core command
logging).

| Path | Trigger and entry | Database-reaching call sites |
|---|---|---|
| Boot seeding | Every host start: Program.cs:217 → src/Envanex.Web/Extensions/IdentitySeedingExtensions.cs:21 → src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs:49 | `Demo:Enabled=true` only: DemoAccountSeeder.cs:68 `FindByEmailAsync`; :74 `GetRolesAsync` when the user exists (:72). Always: :91 → src/Envanex.Infrastructure/Identity/IdentityRoleSeeder.cs:34 `RoleExistsAsync` per role, :43 `CreateAsync` when missing. `Demo:Enabled=true` only: DemoAccountSeeder.cs:104 `CreateAsync` (no user yet), :120 `AddToRoleAsync` (unless already Viewer, :113-116). The password check at :63 reaches no database (topic 1 file:281-282). Tables: `auth.AspNetRoles`; `auth.AspNetUsers`, `auth.AspNetUserRoles` with the demo on |
| Sign-in, REST | `POST /api/auth/login` (src/Envanex.Web/Controllers/AuthController.cs:47-51) → src/Envanex.Application/Authentication/Commands/LoginCommandHandler.cs:40 | src/Envanex.Infrastructure/Identity/IdentityService.cs:50 `FindByEmailAsync`; :61 `CheckPasswordAsync`; :63 `IsLockedOutAsync`; :75 `AccessFailedAsync` (wrong password); :90 `ResetAccessFailedCountAsync` and :96 `GetRolesAsync` (success); then LoginCommandHandler.cs:50 → src/Envanex.Infrastructure/Identity/RefreshTokenService.cs:62-63 insert into `auth.RefreshTokens` |
| Sign-in, Blazor form | `POST /login` (src/Envanex.Web/Components/Pages/Login.razor:29, :54-64) → src/Envanex.Web/Authentication/CookieSignInService.cs:58 | The same IdentityService.cs:50-96 calls; then CookieSignInService.cs:68 `FindByIdAsync`; :78 claims-principal factory `CreateAsync` (framework; its queries UNVERIFIED); :80 writes the cookie (no database) |
| Refresh-token rotation | `POST /api/auth/refresh` (AuthController.cs:55-58) → src/Envanex.Application/Authentication/Commands/RefreshTokenCommandHandler.cs:36 | RefreshTokenService.cs:84-91 select token joined to user; success: :155 one `SaveChangesAsync` (parent update with its RowVersion predicate plus child insert, :153-154), :181-188 select roles. Reuse (:113-129) or expiry (:132-142): `RevokeLiveFamilyRowsWithRetryAsync` (:238-280), per attempt :301-303 select and :310 save, then :259 → :287-289 existence check; up to `RevocationRetryLimit` = 3 attempts (:25, :244) plus a final read at :272. Lost race (:157-169): no further call |
| Circuit revalidation | Each connected authenticated circuit, every 30 minutes (RevalidatingIdentityAuthenticationStateProvider.cs:35); none today (no `@rendermode` in src) | :65 `GetUserAsync` (`auth.AspNetUsers`); :77 `GetSecurityStampAsync` (whether it queries: UNVERIFIED) |
| Product datasource | `GET /api/products/datasource`, policy `CanRead` (src/Envanex.Web/Controllers/ProductsController.cs:145-147); guard at :149 reaches no database | :160 `DataSourceLoader.LoadAsync` over src/Envanex.Infrastructure/Persistence/Repositories/ProductReadRepository.cs:19-38 (`dbo.Products` no-tracking join `dbo.UnitOfMeasures`, projected to `ProductListDto`). Sort and filter fields: `Code`, `Name`, `UnitOfMeasureName`, `ListPriceAmount`, `IsActive` (ProductsController.cs:34-35); group fields `UnitOfMeasureName`, `IsActive` (:42-43); default sort `Code`, default take 20, max take 100 (:45-50); max skip 10,000 (src/Envanex.Web/DataSource/DataSourceGuard.cs:23, :66-70); `Code` appended as tiebreaker (DataSourceGuard.cs:135, :149-167); `RequireGroupCount` and `GroupSummary` rejected (:106-116). Indexes: `IX_Products_Code`, `IX_Products_UnitOfMeasureId`, `IX_UnitOfMeasures_BaseUnitId`, `IX_UnitOfMeasures_Code`, `IX_Warehouses_Code` (src/Envanex.Infrastructure/Migrations/20260904115921_InitialSchema.cs:77-102); none on `Products.Name`, `Products.ListPrice_Amount`, `Products.IsActive` or `UnitOfMeasures.Name`. The number of statements per request (data, count when a total is requested, groups) is library behaviour: UNVERIFIED |

Outside the brief's list, also reaching the database: logout (AuthController.cs:62-65 →
src/Envanex.Application/Authentication/Commands/LogoutCommandHandler.cs:25 → RefreshTokenService.cs:206-209,
:216-220); product by id, create, update, activate, deactivate (ProductsController.cs:75-143);
unit-of-measure endpoints (src/Envanex.Web/Controllers/UnitOfMeasuresController.cs:31, :39, :47).

**C3.6 What would settle whether five DTUs suffice (not judged here).** Run, against a provisioned
Basic database, a load that reproduces the expected traffic on the paths in C3.5 (boot seeding on
start and overlapped restart; sign-ins through both doors; refreshes at the access-token cadence of
15 minutes, src/Envanex.Web/appsettings.json:19; datasource requests across the allowed sorts,
filters and groups; one revalidation per open circuit per 30 minutes once circuits exist), and record:
`avg_dtu_percent` = `MAX(avg_cpu_percent, avg_data_io_percent, avg_log_write_percent)` from
`sys.dm_db_resource_stats` (15-second rows, about one hour kept) or `sys.resource_stats` (5-minute
rows, about 14 days), with `max_worker_percent` and `max_session_percent`
(https://learn.microsoft.com/sql/relational-databases/system-dynamic-management-objects/sys-dm-db-resource-stats-azure-sql-database?view=fabric-sqldb,
https://learn.microsoft.com/sql/relational-databases/system-catalog-views/sys-resource-stats-azure-sql-database?view=azuresqldb-current);
the application-side count of errors 10928, 10929, 40501 and 40613; and per-statement duration from
EF Core command logging. The expected traffic profile (concurrent users, open circuits, request mix)
is not defined anywhere in the repository: UNVERIFIED, and an input the human supplies. The current
database size against the 2 GB maximum is also not known from the repository: UNVERIFIED.

## Inputs for topic 2

Facts only. "T1:N" = topic 1 file line N; "C-n" = section of this file.

**Session revalidation**
- Revalidation interval 30 minutes; first query per revalidation at :65 — src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs:35, :65.
- The provider is registered as the scoped `AuthenticationStateProvider` — src/Envanex.Web/Program.cs:54-55.
- The provider catches no exception on its path — RevalidatingIdentityAuthenticationStateProvider.cs:37-80 (C2.2).
- An exception from `ValidateAuthenticationStateAsync` other than the loop's own `TaskCanceledException` is logged and ends in `ForceSignOut`; that circuit's revalidation ends — ADVISOR, https://github.com/dotnet/aspnetcore/blob/v10.0.0/src/Components/Server/src/Circuits/RevalidatingServerAuthenticationStateProvider.cs lines 59-100, 95-99.
- :60 throws `OperationCanceledException`, which a `catch (TaskCanceledException)` does not match — RevalidatingIdentityAuthenticationStateProvider.cs:60; https://learn.microsoft.com/dotnet/api/system.operationcanceledexception?view=net-10.0.
- Returning `false` flips the circuit to unauthenticated and does not affect the cookie; the next full navigation re-creates the principal from the cookie — https://learn.microsoft.com/aspnet/core/blazor/security/?view=aspnetcore-10.0#server-side-blazor-authentication.
- Each browser tab requires a separate circuit — same Learn URL.
- The security stamp validator hooks `CookieAuthenticationEvents.OnValidatePrincipal` and queries the user store, default interval 30 minutes — same Learn URL.
- The cookie scheme has no `OnValidatePrincipal` — T1:247-248; grep of src/Envanex.Web.
- The cookie principal carries the security-stamp claim that the provider compares — src/Envanex.Web/Authentication/CookieSignInService.cs:76-78.
- Tests cover the stamp comparison only, with `CancellationToken.None` — tests/Envanex.IntegrationTests/Blazor/SecurityStampRevalidationTests.cs:40-62.
- No component declares a render mode, so no circuit exists today — grep of src; T1:185-187.
- Circuits live in the process and are lost on idle unload and on every restart; restarts cannot be avoided — T1:181-183, T1:564-565, T1:555.
- A Data Protection key-ring change signs cookie users out — T1:528-531.
- On the free serverless offer a single idle circuit's next revalidation can find the database paused (arithmetic) — C2.4; T1:210-217.

**Demo account lifecycle**
- Demo defaults: `Enabled` false, `Email` demo@envanex.local, `Password` "" — src/Envanex.Web/appsettings.json:23-27.
- Seeding runs between `Build` and `Run` and throws on failure — Program.cs:215-217; src/Envanex.Web/Extensions/IdentitySeedingExtensions.cs:17-28.
- Seeding's database calls — C3.5, "Boot seeding" row.
- The demo account may hold only the Viewer role; any other role refuses the boot — src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs:72-85, :120.
- Two overlapping processes first-seeding the demo can collide; the loser's boot fails and heals on restart — T1:558-563.
- Overlapped restarts run two processes on every tier — T1:542-555.
- Lockout: 5 failed attempts, 15 minutes, on for new users — src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs:52-54.
- Every credential failure, lockout included, returns the same error — src/Envanex.Infrastructure/Identity/IdentityService.cs:10-15.
- Access token 15 minutes; refresh idle 7 days, absolute 30 days — appsettings.json:19-21.
- Free offer under AutoPause: after exhaustion the database is inaccessible until the next month, login included — T1:199, T1:254-259.
- A Basic (DTU) database has no auto-pause — C3.2.

**Rate-limit design**
- Global limiter: one fixed-window partition `"global"`, 100 per 60 s — Program.cs:101-109; appsettings.json:5-8.
- Login policy: 5 POSTs per 300 s per `RemoteIpAddress` partition; non-POST unlimited under a fixed key — Program.cs:111-139; appsettings.json:9-13; src/Envanex.Web/RateLimiting/LoginRateLimitPartition.cs:27-32.
- The app limiter's 429: problem+json, ProblemDetails, `Retry-After` when the lease carries it — Program.cs:74-99 (C1.3).
- `UseRateLimiter` runs before every endpoint; static assets and `/_blazor` are not exempt — Program.cs:169, :193; T1:624-629.
- Limiter counters are per process; each restart resets them and an overlap runs two sets — T1:566-568.
- The value and form of `RemoteIpAddress` behind the App Service front end are UNVERIFIED — T1:577-581.
- `KnownProxies`/`KnownNetworks` cannot be pinned to a narrow documented list on App Service; the trust-model options are listed — T1:586-591, T1:615-621.
- Platform requests (Always On, Health check, readiness, warm-up) pass through the limiter — T1:641-646.
- Linux F1: beyond 5 concurrent WebSocket connections the platform returns 429 — C1.1.
- The platform's 429 is, per the brief, answered before the app; Learn does not name the component, and its body and headers are UNVERIFIED — C1.3.
- A 429 on a `/_blazor` request can come from either source — C1.3.
- The client's behaviour after a refused upgrade is UNVERIFIED — C1.4.
- Long Polling polls are held up to 90 s and client-to-server messages are separate requests — T1:637-638.
- F1 CPU quota exceeded: every request gets 403 until the quota resets — T1:124.

**Error pipeline**
- `UseExceptionHandler("/Error", createScopeForErrors: true)` and `UseHsts` outside Development only — Program.cs:150-155.
- `UseStatusCodePagesWithReExecute("/not-found")`; a 429 with a body is not re-executed — Program.cs:171; tests/Envanex.IntegrationTests/Api/RateLimiterTests.cs:70.
- When `ASPNETCORE_ENVIRONMENT` is unset on the host, the environment the app uses is UNVERIFIED — T1:492-495.
- Boot failure on a paused database: 500.30 on Windows, failed start and 503 on Linux — T1:318-329.
- A database-touching request on a paused database reaches `UseExceptionHandler`; the host survives — T1:330-333.
- The error a client gets from a database paused for exhaustion is undocumented — T1:258-259.
- A failed revalidation is logged by the base class inside the circuit, not by the HTTP pipeline — C2.1 (ADVISOR).
- No application-level retry on either context — DependencyInjection.cs:31-35; IdentityDbContextOptionsExtensions.cs:21-25.
- Azure SQL reconfiguration faults mostly finish under 60 s; Learn's retry guidance is 5 s first delay, exponential to 60 s — C3.4.
- Worker or session limit reached: new requests rejected with 10928 — C3.4.
- A client timeout surfaces as -2 and is not retried by SqlClient — T1:311.

**CSP and response headers**
- `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, before the limiter — src/Envanex.Web/Middleware/SecurityHeadersMiddleware.cs:16-21; Program.cs:165.
- No `Content-Security-Policy` header exists in src — grep.
- A page load requests bootstrap CSS, `app.css`, `Envanex.Web.styles.css`, `favicon.png` and `_framework/blazor.web.js`; `<ResourcePreloader />` and `<ImportMap />` effects are UNVERIFIED — T1:630-634.
- The circuit endpoints live under `/_blazor` and are exempted from the fallback policy by route pattern — Program.cs:197-213.
- Circuit transports: WebSockets or Long Polling; Linux WebSockets always on; Windows setting default Off — C1.1, C1.2, C1.4.
- Radzen assets arrive with topic 3 — T1:634.
- TLS terminates at the front end and the app sees `http`; whether HSTS is emitted on such a request is UNVERIFIED — T1:575-576, T1:606.

## Open questions for the human

1. C1.4 can only be observed once an interactive component exists, and topic 1 file:693 lists
   circuits and WebSockets as not validated by an early restricted deploy. Should the client's
   behaviour at the WebSocket cap be an explicit observation on the target OS and tier, and when?
2. C1.3: is the premise that the platform's 429 never reaches the application accepted as given, or
   to be confirmed on the target by the log correlation described there?
3. C2.1 and C2.3 rest on the advisor's reading of `RevalidatingServerAuthenticationStateProvider` at
   v10.0.0, which the researcher cannot read. Who confirms it, including which token the loop passes
   to `ValidateAuthenticationStateAsync`?
4. C2.3: is the severity of the `OperationCanceledException` path at :60 assessed in topic 2, or
   recorded elsewhere?
5. C3: is Azure SQL Basic (DTU, a paid resource under decision 4) now a candidate alongside the free
   serverless offer, so that topic 2 treats both the pausing and the non-pausing database?
6. C3.6: the five-DTU measurement needs a provisioned Basic database and a traffic profile that the
   repository does not define. Who supplies the profile, and is provisioning that database for the
   measurement approved?
