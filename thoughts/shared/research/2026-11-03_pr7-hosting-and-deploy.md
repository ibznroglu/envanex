# Research: PR 7 hosting and deployment (topic 1 of 3)

## Question

Roadmap PR 7 (docs/roadmap.md:62, :68-78) is the first public deploy. This file covers topic 1 of 3:
hosting and deployment on Azure App Service with Azure SQL, questions H1 to H12. Where a fact feeds
topic 2 (security architecture) or topic 3 (UI and data architecture), the fact is reported and the
topic is named; nothing is designed here. No option is chosen. No price is stated.

Repository facts are at HEAD 1286ea1 (branch chore/pr7-research adds no commits). Learn facts carry
a source ID from the "Sources" list at the end of this file.

**Evidence conventions used throughout**

- `path:line` = committed file at HEAD.
- `LOCAL` = an uncommitted build or restore output on this machine (`bin/`, `obj/`). Its freshness
  against HEAD is UNVERIFIED: the researcher has no shell and cannot run `git status`, `dotnet restore`
  or check timestamps. It is evidence of what the last local restore/build produced, nothing more.
- `[Lnn]` = Microsoft Learn page in the Sources list. **The Learn tools (search and fetch) do not
  expose the "Last updated" date of any page.** Every Learn date is therefore UNVERIFIED; it can be
  verified by opening the URL in a browser and reading the date in the page header. All pages were
  retrieved on 2026-11-03.
- `[Q&A]` = a Microsoft Q&A community answer hosted on learn.microsoft.com. Lower authority than
  product documentation; used only where flagged.
- UNVERIFIED = not established from the repository or Learn in this session; each says what would
  verify it.

## Constraints received

Decided by the human. Treat these as constraints, not questions:
1. (2026-10-23) #16's acceptance has two separate conditions, and the blocker stays. Before the first deploy, a restricted one included, locally or in CI: the final package graph; the contents of the publish artefact; the selected runtime compared with the versions that fix the advisories #16 addresses; and the artefact run on the target's operating system and runtime kind, observing the source and version of each loaded assembly. This uses the publish artefact, not `dotnet run` on a developer machine. Before the public opening, on the restricted target: confirmation that the same artefact and runtime assumptions hold there. The first deploy waits for the local/CI steps; the public opening waits for the target confirmation.
2. (2026-10-23) #16's evidence: no result is invented for an assembly that was not observed. The code paths related to the publish artefact are exercised. An assembly that does not load is recorded as "not loaded", which never becomes "no vulnerability" automatically. How the target runtime's equivalence to the local/CI runtime is established is tied to evidence. This does not mandate a container or self-contained deploy.
3. (2026-10-23) The global rate limiter is in PR 7's research, and its fix scope follows the research. This topic reports the platform facts it depends on (H10); its design is topic 2.
4. (2026-11-03) Hosting: Azure, App Service with Azure SQL, is the starting preference, not a confirmed choice. The plan and tier, capacity, cost and deploy method are research questions. Whether the Free plan is used depends on criteria, not on its being free. Every paid resource is the human's decision. This research covers App Service and Azure SQL only; other Azure services and other providers are out of scope unless the human widens it. If a documented App Service or Azure SQL limit blocks a requirement on every tier, report it under "## Risks and unknowns".
5. Recorded decisions: the UI stays Blazor Server (docs/roadmap.md:149-152), and Envanex.Web is the single deployable host (CLAUDE.md:55-56, "One host on purpose").

Agreed framework. Inputs to this research, settled only after it; report any fact that contradicts one:
- Sequence: a first deploy with restricted access (for example an IP restriction), then verification on the real path, then the public opening and switching the demo on.
- Observation on the real host uses logs; no new public diagnostic endpoint is added.
- If the platform needs a health endpoint, it is added as a named exemption with its own behaviour test.

Stale or unsupported records. Where they conflict with the decisions above, they are stale; do not treat them as constraints:
- docs/roadmap.md:68-69 and CLAUDE.md:55-56 state the Azure free tier, App Service and automatic deployment on merge to main as settled. Superseded by decision 4. Deploying on merge stands; its method is a question (H5; docs/roadmap.md:208).
- docs/roadmap.md:72-73 and :209 state #16's runtime verification as one condition "before the first deploy" that verifies "the deployed runtime". Superseded by decisions 1 and 2.
- docs/roadmap.md:173 and docs/adr/0007-jwt-access-tokens-and-rotated-refresh-tokens.md:267 say login stops for everyone "after three sign-ins". The code allows 5 login POSTs per 300 seconds per partition (src/Envanex.Web/Program.cs:111-139, src/Envanex.Web/appsettings.json:9-13). Do not repeat "three" as a fact.
Recording these corrections is planned work outside this research.

**Facts found that bear on the agreed framework** (reported, not resolved; detail in the H sections):

- Restricted first deploy: an App Service Managed Certificate for a root (apex) custom domain requires
  that the app has **no IP restrictions**, both at creation and at every renewal [L7]. A restricted
  phase that also binds an apex domain with a managed certificate conflicts with this. Subdomains are
  not named in that requirement.
- Restricted first deploy: the SCM (Kudu) site is both the deploy endpoint and the console [L5]. If
  the SCM site is restricted (or uses the main site's rules), the deploy client must be allowed.
  GitHub-hosted runner egress addresses are not documented on Learn: UNVERIFIED.
- Observation through logs: on Windows, "Application logging (Filesystem)" turns itself off after
  12 hours [L64]. Linux file-system logging has a quota and retention period [L64]. Console access
  (Kudu, SSH) is non-public but needs network access to the SCM endpoint [L39].
- Health endpoint: the platform does not require one. Linux start-up readiness uses a dummy path
  `/robots933456.txt` where a 404 counts as ready [L33]; slot-swap warm-up accepts "any HTTP
  response" from `/` [L32]. If the Health check feature is used, its path must allow anonymous access
  when the app has its own authentication [L4], which here means a named exemption from the fallback
  policy (src/Envanex.Web/Program.cs:42-44).

## Relevant files

- src/Envanex.Web/Program.cs — the whole host: rate limiter (:58-140), pipeline order (:150-213),
  boot-time seeding (:215-217). Every H3, H9, H10 fact traces here.
- src/Envanex.Web/appsettings.json — RateLimiting (:5-14), Jwt (:15-22), Demo (:23-27), empty
  `ConnectionStrings:EnvanexDb` (:2-4), `AllowedHosts: "*"` (:34).
- src/Envanex.Web/appsettings.Development.json:13-17 — `Auth:Cookie:SecurePolicy=SameAsRequest`,
  Development only.
- src/Envanex.Web/Extensions/IdentitySeedingExtensions.cs:17-28 — the one boot seeding call site;
  throws on failure.
- src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs:49-128, :135-166 — demo seeding and the
  password guard; concurrency limit documented at :19-26.
- src/Envanex.Infrastructure/Identity/IdentityRoleSeeder.cs:20-87 — role seeding, the only catch
  (2601/2627) at :45-57, :86-87.
- src/Envanex.Infrastructure/DependencyInjection.cs:13-46 — connection-string guard (:20-29), both
  DbContexts registered with `UseSqlServer` and no execution strategy (:31-35).
- src/Envanex.Infrastructure/Identity/IdentityDbContextOptionsExtensions.cs:12-26 — Identity context
  options; history table `auth.__EFMigrationsHistory`; no retry.
- src/Envanex.Infrastructure/Identity/AuthSchema.cs:10-11 — schema `auth`, history table name.
- src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs:15-64 — JWT guard call
  (:26), Identity options (:39-57).
- src/Envanex.Application/Authentication/JwtOptionsGuard.cs:15-61 and JwtOptions.cs:10, :16 —
  boot-time JWT validation, 32-byte minimum key.
- src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs:23-121 — second JWT guard call (:34),
  cookie scheme (:66-81), symmetric key from configuration (:96).
- src/Envanex.Web/Authentication/CookieSecurePolicyResolver.cs:21-42 — cookie Secure policy.
- src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs:35 —
  30-minute revalidation interval (a DB read per connected circuit per interval).
- src/Envanex.Web/RateLimiting/LoginRateLimitPartition.cs:27-32 — partition key = RemoteIpAddress.
- tests/Envanex.IntegrationTests/Api/LoginRateLimitPartitionTests.cs:33-56 — the PR 7 tripwire.
- src/Envanex.Web/Components/App.razor:8-20 — static assets a page load requests.
- src/Envanex.Infrastructure/Persistence/EnvanexDbContextFactory.cs:12-22 and
  src/Envanex.Infrastructure/Identity/EnvanexIdentityDbContextFactory.cs:12-24 — design-time
  factories read `ENVANEX_CONNECTION_STRING`.
- src/Envanex.Infrastructure/Migrations/** — business chain `20260904115921_InitialSchema`; Identity
  chain `Identity/20260918181955_InitialIdentitySchema` (creates schema `auth`, :14-15) and
  `Identity/20260918191955_AddRefreshTokens`.
- Envanex.slnx:1-15, src/Envanex.Web/Envanex.Web.csproj:7-11, src/Envanex.SoapApi/Envanex.SoapApi.csproj:1-10,
  src/Envanex.Worker/Envanex.Worker.csproj:1-16, src/Envanex.Worker/Program.cs:1-5,
  src/Envanex.Infrastructure/Envanex.Infrastructure.csproj:16-21, Directory.Packages.props:33-55,
  tests/Envanex.Domain.Tests/ArchitectureTests.cs:9-10, :36-42, :114-120, :163-187 — H12 package
  graph and shell deletion.
- Directory.Build.props:3, :7 — `net10.0`, `TreatWarningsAsErrors=true`.
- global.json:3-4 — SDK 10.0.400, `rollForward: latestFeature`.
- .github/workflows/ci.yml:11, :15-17 — CI on `ubuntu-latest` with `setup-dotnet 10.0.x`; no deploy job.
- docs/roadmap.md:173-175, :197, :205-209 — the blocker and deploy rows this topic touches.
- docs/adr/0008-…-demo-account.md:119-140, :156, :210-216 — seeding decision; hosted-service seeding
  rejected.

## Current behavior

### H1. App Service plans (F1, B1, S1)

All figures from the App Service limits table [L1] unless marked.

| Item | Free (F1) | Basic (B1) | Standard (S1) |
|---|---|---|---|
| Compute | Shared VM with other customers' apps [L60] | Dedicated [L1] | Dedicated [L1] |
| CPU quota | 3 min per 5 min; 60 min per day [L1]. Exceeding CPU (Short/Day) or Bandwidth stops the app until the quota resets; every request gets HTTP 403 [L2]. CPU (Day) resets at midnight UTC [L2] | No CPU quota [L1, L2] | No CPU quota [L1, L2] |
| Memory | 1,024 MB per plan ("Memory (1 hour)") [L1]; exceeding it stops the app temporarily [L2] | Size-based; the limits table says N/A. Per-size memory for B1/S1 is not on any Learn page found: UNVERIFIED (the App Service pricing page would settle it) | same as B1: UNVERIFIED |
| Process bitness | 32-bit only on Windows [L1, L9]. Linux runs 64-bit by default [L67] | 32/64-bit [L1] | 32/64-bit [L1] |
| Outbound bandwidth | 165 MB (per day per [L2]) | data-transfer meter [L1] | data-transfer meter [L1] |
| Storage | 1 GB | 10 GB | 50 GB [L1] |
| Always On | Not available [L1] | Available [L1] | Available [L1] |
| WebSockets per instance, Windows | 5 | 350 | Unlimited (bounded by `maxConcurrentRequestsPerCpu`, 7,500 per small VM) [L1] |
| WebSockets per instance, Linux | 5 | ~50K | ~50K [L1] |
| Max instances | 1 shared | 3 | 10; autoscale S+ [L1] |
| Deployment slots | none | none | 5 [L1] |
| Custom domains | Not supported; a paid tier is required [L8] | Yes | Yes |
| Certificates | F1 and D1 don't support custom TLS/SSL bindings [L70] | App Service Managed Certificate, Basic and up [L1, L7] | Same; IP-based SSL Standard and up [L59] |
| Linux code and Linux containers | Yes [L1] | Yes | Yes |
| Windows containers | No (Premium and Isolated only) [L1] | No | No |
| SLA | none | 99.95% | 99.95% [L1] |
| Access restrictions | 512 rules per app, all tiers [L1] | same | same |

**Always On and idle apps.** Always On is off by default; with it off "the app is unloaded after 20
minutes without any incoming requests", and the next request pays the warm-up. With it on, the front
end sends `GET /` every five minutes [L3]. The page does not split this by OS. A [Q&A] answer states
that Linux App Service has no idle unload; that conflicts with [L3]'s unqualified statement. Linux
idle unload: UNVERIFIED; only the real host (logs of process start) can settle it.

**WebSockets setting.** The app's "Web sockets" setting defaults to **Off**; Blazor requires it **On**
for the WebSockets transport; session affinity defaults to **On** [L10]. Sticky sessions are not
needed for a single server in a single process [L11]. The setting follows the content across a slot
swap [L32].

**Health check feature** [L4]. Pings a chosen path on every instance once a minute; 200-299 is
healthy; after 10 failures (configurable 2-10, `WEBSITE_HEALTHCHECK_MAXPINGFAILURES` [L30]) an
instance is removed from the load balancer; an instance unhealthy for one hour is replaced (at most
one per hour, three per day per plan). It does not follow 302 redirects. A 307 appears when HTTPS
redirect is on but "HTTPS Only" is off. Requests go over HTTPS only if "HTTPS Only" is on. With one
instance, an unhealthy instance is not removed, only replaced after an hour. With the app's own
authentication, the path must allow anonymous access; App Service offers a header check
(`x-ms-auth-internal-token` = SHA256 of `WEBSITE_AUTH_ENCRYPTION_KEY`) to authenticate the ping.
Health check requests do not appear in web server logs. Availability of Health check by tier
(specifically F1): UNVERIFIED; the limits table does not list it.

**Access restrictions for the restricted first deploy** [L5, L6]. Rules are evaluated in priority
order with a configurable "unmatched rule action" (Allow/Deny,
`siteConfig.ipSecurityRestrictionsDefaultAction`). The main site and the SCM (advanced tools) site
each have a rule set; "Use main site rules" (`scmIpSecurityRestrictionsUseMain`) makes the SCM site
reuse the main site's rules. Restrictions apply to inbound traffic only and not to private endpoints.
IP restrictions are slot-specific and are not swapped [L32].

**What constrains a Blazor Server app whose interactive pages each hold a circuit.**

- WebSockets cap: F1 allows 5 concurrent WebSocket connections per instance on both OSes [L1]; B1
  Windows 350; Linux B1/S1 ~50K. One interactive page holding a circuit over WebSockets uses one
  connection. What SignalR does when the platform refuses a WebSocket beyond the cap (fallback to
  Long Polling or failure) is not documented: UNVERIFIED. SignalR uses Long Polling "when WebSockets
  isn't available" [L10].
- WebSockets setting default Off [L10]: with it Off, circuits run over Long Polling.
- F1 CPU quota: circuit work counts against 60 CPU-minutes per day; exceeding it returns 403 to every
  request until midnight UTC [L1, L2].
- F1 32-bit on Windows, 1 GB memory per plan [L1, L9].
- Idle unload (no Always On on F1, off by default elsewhere) ends the process; circuits live in the
  process (`AddInteractiveServerComponents`, src/Envanex.Web/Program.cs:22-23) and are lost.
- Restarts cannot be avoided on any tier [L31]; each restart ends in-process circuits.
- Scale-out beyond one instance needs session affinity (on by default) [L10, L11].
- Repository fact: **no component declares a render mode today** (no `@rendermode` in src; also
  docs/roadmap.md:175 and docs/adr/0008-…:190-193). There are no circuits until topic 3 adds
  interactive components; the login page is a static form (src/Envanex.Web/Program.cs:120-123).

### H2. Azure SQL free offer

| Item | Fact | Source |
|---|---|---|
| Monthly allowance | 100,000 vCore-seconds, 32 GB data, 32 GB backup storage per database per month, for the life of the subscription; up to 10 free databases per subscription; unused seconds do not carry over | [L13], [L14] |
| Auto-pause delay | **15 minutes, fixed**, cannot be changed whatever the limit behaviour. (General Purpose serverless outside the free tier: default 60, minimum 15, or disabled with -1 [L15, L17].) | [L13] |
| Pause condition | sessions = 0 and user CPU = 0 for the whole delay; open sessions are the most common reason a database does not pause | [L15] |
| Pause latency | "generally … 1-10 minutes to auto-pause after the criteria … is met"; can be as low as ~1 s | [L15] |
| Resume latency | "generally about one minute"; the SqlClient page says "30 to 60 seconds or more" | [L15], [L25] |
| First connection to a paused DB | the login attempt triggers resume and **fails with error 40613** ("Database … is not currently available. Please retry the connection later"); retry once resumed | [L15], [L69] |
| Limit reached, AutoPause | "Auto-pause the database until next month": no charges; **database inaccessible until the next calendar month**. Limited to 4 vCores and 32 GB; PITR 7 days; LRS backups | [L13], [L14] |
| Limit reached, BillOverUsage | "Continue using database for additional charges": stays online, overage billed at General Purpose serverless rates; **cannot switch back** to auto-pause | [L13] |
| Default by creation route | Portal "Start free": created "with default settings, including the option to pause the database when the free limits are reached". CLI: `--use-free-limit true` plus `--free-limit-exhaustion-behavior AutoPause\|BillOverUsage`; the CLI reference lists **no default** for the behaviour [L19]. PowerShell `-FreeLimitExhaustionBehavior`: "Default value: None" [L20]. **Server-side default when CLI/PowerShell/ARM omit it: UNVERIFIED** (create one and read `freeLimitExhaustionBehavior` with `az sql db show`). Without `--use-free-limit`, the CLI creates a billable serverless database [L13] | [L13], [L19], [L20] |
| Change later | AutoPause → BillOverUsage: yes, on "Compute + Storage" [L14] or `az sql db update --free-limit-exhaustion-behavior` [L19]. BillOverUsage → AutoPause: no [L13]. Removing the free offer is permanent [L21] | [L13], [L14], [L19], [L21] |
| vCore range | Serverless Gen5 SLOs `GP_S_Gen5_1/2/4` have min-max vCores 0.5-1, 0.5-2, 0.5-4 and min-max memory 2.02-3, 2.05-6, 2.10-12 GB; the free AutoPause option caps at 4 vCores; Learn's CLI example uses capacity 2. Default min vCores for serverless: 0.5 [L17]; whether the free tier lets min vCores be raised: UNVERIFIED | [L18], [L14], [L13], [L17] |
| Compute billed while online but idle | max(min vCores, vCores used, min memory GB/3, memory used GB/3) per second; nothing while paused. For 0.5-2 vCores: max(0.5, 2.05/3) = **0.683 vCore** minimum; for 0.5-1: 0.673; for 0.5-4: 0.70. Metric `app_cpu_billed`; free metrics "Free amount remaining/consumed" | [L16], [L18], [L13] |
| SLA | None for the free amount; no downtime credits | [L13], [L14] |
| Other limits | No Data Sync, Elastic Jobs, DNS aliases, elastic pools, failover groups; free tier only for new databases; no restore into, no copy of, a free database | [L14], [L13] |

**Consumption of separate demo visits, from documented figures only.**

Inputs: A = 100,000 vCore-s [L13]; D = 900 s fixed delay [L13]; P = 60-600 s pause latency [L15];
m = 0.683 vCore minimum while online for a 0.5-2 vCore database [L16, L18]; S = time pooled idle
SqlClient connections stay open after the last query, "about four to eight minutes" (240-480 s),
documented as implementation behaviour, not a guarantee [L26]. Open sessions block pause [L15].
T = the span in which a visit issues queries.

Per isolated visit (the database paused before it and pauses after it):
online ≈ T + S + D + P, so between T + 1,200 s and T + 1,980 s;
billed ≥ m × online ≈ 0.683·T + 820 to 0.683·T + 1,352 vCore-s.

| Pattern | vCore-s per visit | Visits per month before exhaustion |
|---|---|---|
| T ≈ 0 (one query), minimum billing | 820-1,352 | ~74-121 |
| T = 300 s (a five-minute visit), minimum billing | 1,025-1,557 | ~64-97 |
| T = 300 s, billed at the 2-vCore maximum the whole time | 4,560 (upper bound, 1,980 s tail) | ~21 |
| Database never pauses (a session or query at least every 15 min) | 0.683 per second | allowance gone after ~146,400 s ≈ **40.7 hours** (≈ 13.9 h at 2 vCores) |

Visits that arrive before the database pauses share one online period and do not add a second tail.

UNVERIFIED inputs, and what would verify each:
- Whether the resume minute and the pause latency are billed: read `app_cpu_billed` [L16] around one
  observed pause/resume.
- The real billed rate for this database: memory used above the minimum raises billing; Learn
  documents no figure for a small database. Measure with `app_cpu_billed` and "Free amount consumed".
- S on Microsoft.Data.SqlClient 6.1.6 (the resolved version, LOCAL src/Envanex.Web/obj/project.assets.json:502):
  the 4-8 minute figure is described as implementation behaviour; the 7.1 `Connection Idle Timeout`
  switch does not apply to 6.1.6 [L26].
- The free-tier default min vCores (0.5 assumed from the serverless default [L17]).

Repository facts that change the pattern:
- Every host start queries the identity database (H3), so every cold start, restart, deploy and
  overlapped restart opens a session and, if paused, resumes the database.
- Once interactive components exist (topic 3), each connected circuit reads the security stamp every
  30 minutes (RevalidatingIdentityAuthenticationStateProvider.cs:35). An open tab with a live circuit
  therefore queries the database every 30 minutes for as long as it stays connected.
- Always On's `GET /` every five minutes [L3]: an anonymous `GET /` meets the fallback policy
  (Program.cs:42-44) and the cookie scheme's challenge, a 302 to `/login`
  (JwtAuthenticationExtensions.cs:66-68). The cookie scheme has no `OnValidatePrincipal`
  (docs/roadmap.md:175). By code reading the ping reaches no database code; runtime confirmation
  (`app_cpu_billed` flat while Always On pings) is UNVERIFIED.
- A Health check path that queries the database once a minute [L4] would keep it online permanently:
  the "never pauses" row.

What the demo does once the allowance runs out:
- **AutoPause:** the database is inaccessible until the 1st of the next month [L13, L14]. A host
  start fails at seeding (H3): 500.30 on Windows [L29], a failed container start and 503 on Linux
  [L30]. A running host fails every database-touching request (login included, since Identity is in
  the same database) through `UseExceptionHandler("/Error")` (Program.cs:152); the error experience
  is topic 2. The error number a client receives from a database paused for exhaustion is not
  documented on Learn: UNVERIFIED.
- **BillOverUsage:** the demo keeps working and the overage is billed [L13]; this is a paid resource
  (decision 4) and cannot be reverted to AutoPause [L13].

Learn inconsistency: the CLI help for `--use-free-limit` says "Allowed on one database in a
subscription" [L19]; the free-tier page says up to 10 per subscription [L13].

### H3. The cold path

**What reaches the database before the first request is served** (trace in execution order):

1. `builder.Services.AddInfrastructure(...)` (Program.cs:31): throws `InvalidOperationException` if
   `ConnectionStrings:EnvanexDb` is blank (DependencyInjection.cs:20-29). No database call. Both
   contexts registered with plain `UseSqlServer` (DependencyInjection.cs:31-35,
   IdentityDbContextOptionsExtensions.cs:21-25).
2. `AddEnvanexIdentity` → `JwtOptionsGuard.ThrowIfInvalid` (IdentityInfrastructureExtensions.cs:22-26).
   No database call.
3. `AddEnvanexJwtBearer` → guard again (JwtAuthenticationExtensions.cs:30-34) and
   `CookieSecurePolicyResolver.Resolve` (:38-39). No database call.
4. `builder.Build()` (Program.cs:147). No database call.
5. `await app.SeedIdentityAsync()` (Program.cs:217) → `DemoAccountSeeder.SeedAsync(app.Services)`
   (IdentitySeedingExtensions.cs:21):
   - `Demo:Enabled=true` only: password checked first, no database (DemoAccountSeeder.cs:61-63,
     :135-166); then `FindByEmailAsync` (:68) and `GetRolesAsync` (:74), both queries on `auth`.
   - always: `IdentityRoleSeeder.EnsureRolesAsync` (DemoAccountSeeder.cs:91) → for each of the two
     roles in `EnvanexRoles.All` (src/Envanex.Application/Authentication/EnvanexRoles.cs:21)
     `RoleExistsAsync` (IdentityRoleSeeder.cs:34) and, if missing, `CreateAsync` (:43).
   - `Demo:Enabled=true` only: `CreateAsync(user, password)` (DemoAccountSeeder.cs:104),
     `AddToRoleAsync` (:120).
6. `app.Run()` (Program.cs:219).

Only `EnvanexIdentityDbContext` (schema `auth`) is touched at boot; `EnvanexDbContext` is not. No
`Migrate()`/`EnsureCreated()` exists anywhere in `src/` (grep for "Migrate" in src: no hits).
The boot-time queries project every mapped column (docs/roadmap.md:205), so the identity schema must
match the build that boots (H6).

**Does a connection failure fail the host?** Yes. The only catch on the path is
`IsLostSeedRace` (IdentityRoleSeeder.cs:45, :86-87), which catches only a `DbUpdateException` wrapping
`SqlException` 2601/2627. A `SqlException` from opening the connection (40613, timeout) propagates out
of `SeedAsync`, out of `SeedIdentityAsync` (no try/catch, IdentitySeedingExtensions.cs:17-28) and out
of the top-level `await` (Program.cs:217): the process ends before `Run`. A `Result` failure is turned
into `InvalidOperationException` deliberately (IdentitySeedingExtensions.cs:23-27, ADR 0008:126-130).

**Is there any retry?** No application-level retry: no `EnableRetryOnFailure` on either context
(DependencyInjection.cs:31-35, IdentityDbContextOptionsExtensions.cs:21-25), matching
docs/roadmap.md:205. What remains is SqlClient's built-in open retry: `Connect Retry Count` default 1,
`Connect Retry Interval` 10 s, `Connect Timeout` 15 s, and the connect timeout must cover all attempts
[L22, L24]. Learn is inconsistent on Azure endpoints: [L22] says the Azure-specific raise (to 2, or 5
for serverless/Synapse) applies only when restoring a broken idle connection and "the first open uses
the value as set"; the API reference [L23] says the default for Azure SQL is 2 and, since 5.x, 5 for
"Azure SQL serverless or on demand endpoints". Which applies to a first open from 6.1.6 against a free
serverless database: UNVERIFIED (observe on the target: timestamps of the 40613 log lines at boot).
A client-side timeout surfaces as error -2 and is not retried [L25].

**What a first visitor sees when the app has been unloaded and the database has paused** (H1 + H2):

- Timing: the app unloads 20 minutes after its last request (where unload applies, H1); the database
  pauses roughly 20-33 minutes after its last query (S + D + P, H2). A visitor arriving more than
  ~35 minutes after the previous one can find both cold.
- **F1 (no Always On), and B1/S1 with Always On off:** the request starts the process; seeding opens
  a connection; the database answers 40613 and starts resuming (~1 min [L15]); SqlClient's one or few
  retries 10 s apart within a 15 s connect timeout [L22, L24] are likely to end before the resume
  completes, so the host start fails. Windows: the ASP.NET Core Module reports **HTTP 500.30**
  "In-Process Startup Failure" [L29]; its default `startupTimeLimit` is 120 s [L29]. Linux: the
  platform pings the container until it is ready or `WEBSITES_CONTAINER_START_TIME_LIMIT` (default
  230 s, range 10-1800) expires, "fails the startup attempt and retries, which results in 503 errors"
  [L30]. Because the failed attempt itself triggered the resume, a later start attempt can succeed;
  whether and when the platform retries on its own on Windows outside maintenance is not documented
  (the maintenance page says the platform "keeps attempting to start the application until
  successful" [L31], in the maintenance context only): UNVERIFIED. Linux unload itself: UNVERIFIED
  (H1).
- **B1/S1 with Always On on:** the process stays loaded, so boot is off the visitor's path. The first
  database-touching request after a pause (login POST, any data page) gets the same 40613 path; the
  exception reaches `UseExceptionHandler("/Error")` (Program.cs:150-152): an error page for that
  request, the host survives. The error experience is topic 2.
- On F1, the 60 CPU-minutes per day also apply to every start [L1].

**Options for a resilient boot path** (options only, no choice):

| Option | What it covers | Trade-offs (documented or traced) |
|---|---|---|
| EF Core retrying execution strategy (`EnableRetryOnFailure`; defaults 6 retries, 30 s max delay) on the contexts | connection and command transient errors; the strategy is "pre-configured with error numbers for transient errors" for SQL Server/Azure SQL [L27]; whether 40613 is in that list: UNVERIFIED (the overload with `errorNumbersToAdd` can add it [L27]) | Buffers result sets [L28]; boot then blocks up to the retry budget, which must fit inside 120 s (Windows ANCM [L29]) or the Linux start limit [L30]; user-initiated transactions under a retrying strategy need wrapping (EF documentation on execution strategies; not fetched: UNVERIFIED); interaction with `RotateAsync`'s concurrency/unique-violation branch (docs/roadmap.md:182): UNVERIFIED; touches Infrastructure (DependencyInjection.cs:31-35, IdentityDbContextOptionsExtensions.cs:21-25) |
| Connection-string resilience (`Connect Retry Count`/`Interval`, `Connect Timeout` ≥ 60 s for auto-pause) | opening the connection only | Configuration only, no code; commands are not retried; a client timeout (-2) is not retried [L22, L25]; Learn defaults inconsistent (above) |
| SqlClient configurable retry logic (`SqlRetryLogicProvider`) | open and, optionally, idempotent commands | Code in Infrastructure; interplay with an EF execution strategy: UNVERIFIED [L25] |
| Bounded wait-for-database gate before `SeedIdentityAsync` | the boot only | Keeps the "fail at boot" contract (IdentitySeedingExtensions.cs:13-16) once the bound is exceeded; bound must fit the platform start limits [L29, L30] |
| Deferred seeding (after `Run`, e.g. hosted service with a readiness gate) | boot no longer depends on the database | ADR 0008 rejected "Seed through a hosted service" (ADR 0008:156) and chose "a misconfigured host never starts serving" (Program.cs:215-216); changing it reopens ADR 0008 and needs a defined behaviour while roles are absent |
| Rely on platform start retries | nothing in code | First visitor sees 500.30/503 (above); Windows retry outside maintenance UNVERIFIED |
| Keep the database online | avoids the pause | Free tier delay is fixed at 15 min [L13]; keeping sessions open burns the allowance in ~41 h (H2); outside the free tier, `--auto-pause-delay -1` disables pausing [L19] (paid) |

### H4. Deploy mechanism

Repository facts first:
- The host targets `net10.0` (Directory.Build.props:3). LOCAL
  src/Envanex.Web/bin/Debug/net10.0/Envanex.Web.runtimeconfig.json:4-12 lists frameworks
  `Microsoft.NETCore.App` 10.0.0 and `Microsoft.AspNetCore.App` 10.0.0 (minimums) and
  `System.GC.Server: true`.
- LOCAL src/Envanex.Web/bin/Debug/net10.0/Envanex.Web.deps.json contains no
  `System.Security.Cryptography.Pkcs` or `.Xml` entry (grep: no match), and the Web bin folder holds
  no such DLL (only `System.Security.Cryptography.ProtectedData.dll`). This matches
  docs/roadmap.md:209.
- LOCAL src/Envanex.Web/obj/project.assets.json: `System.Security.Cryptography.Xml` is in Web's
  `packagesToPrune` with range `(,10.0.32767]` (:4039, :4423), so it is removed from Web's graph;
  `System.Security.Cryptography.Pkcs/9.0.21` is present in Web's restore graph (:1224-1244, via
  Infrastructure) but absent from deps.json. Learn: package pruning is on by default for net10.0 and
  is based only on **direct** framework references [L61, L63]; at build time the SDK's conflict
  resolution prefers the newer of a package assembly and a shared-framework assembly [L62]. Inference,
  UNVERIFIED: a shared framework that Web references directly carries a `System.Security.Cryptography.Pkcs`
  assembly newer than the 9.0.0.0 package assembly. Contrast: LOCAL
  src/Envanex.Worker/bin/Debug/net10.0/ carries `System.Security.Cryptography.Pkcs.dll` 9.0.21
  (assemblyVersion 9.0.0.0, fileVersion 9.0.2126.50404; Envanex.Worker.deps.json:887-892); the Worker
  references only `Microsoft.NETCore.App`. Which framework supplies Pkcs to Web would be settled by
  listing the files of the shared framework directories on the CI and target machines.
- CI builds on `ubuntu-latest` with `setup-dotnet` `10.0.x` (ci.yml:11, :15-17); global.json pins SDK
  10.0.400 with `rollForward: latestFeature` (global.json:3-4). No publish step, no deploy job.

| | Framework-dependent (code on App Service) | Self-contained (code on App Service) | Custom container on App Service |
|---|---|---|---|
| Who controls the runtime patch | **The platform.** .NET patch updates are applied by overwriting the installed runtime [L34]; "the platform controls minor and patch versions" [L35]; the app's host picks the latest installed patch [L36, L65]. Linux only: the **Platform Release Channel** (Latest / Standard (default) / Extended) sets the cadence, Extended typically one release behind Standard [L34]. A [Q&A] answer reports an app seeing only 10.0.0 installed while 10.0.2/10.0.3 were out | **The publisher.** Runtime chosen at publish: the latest patch known to the SDK on the publishing machine, or exactly `RuntimeFrameworkVersion` [L36, L37]; no roll-forward; new patch means republish [L38] | **The image.** The base image chosen by the human fixes OS and runtime; "if you need a specific minor or patch version, use a custom container" [L35]; a custom runtime "remains unchanged unless you manually upgrade it" [L34] |
| How it is pinned or observed | Not pinnable by the app (`RuntimeFrameworkVersion` is only a minimum for FDD [L36]). Observed: Windows Kudu console `dotnet --info` / `dotnet --version` [L33, L34]; Linux `az webapp config show --query linuxFxVersion` (major.minor only) [L33] and SSH into the container [L33, L39] (the command to list runtimes there: UNVERIFIED) | Pinned by `RuntimeFrameworkVersion` or by the SDK version in CI [L36]; observable in the artefact itself before deploy | Pinned by image tag/digest; observable in the image |
| Publish artefact contains | App and non-framework package assemblies, `deps.json`, `runtimeconfig.json`, static web assets; **no runtime**, and per LOCAL evidence no Pkcs/Xml DLL | App + .NET runtime + framework libraries for one RID [L38]; RID must match the platform bitness (F1 Windows is 32-bit [L1, L9]; mismatch is trapped by the SDK for self-contained [L29 errors reference]) | Image layers: OS, runtime, app |
| Observing Pkcs/Xml path and version locally/CI on the target OS and runtime kind | Run the publish output with `dotnet <app>.dll` on the same OS and bitness; the assemblies resolve from the shared framework directory of that machine. Learn documents no built-in switch that logs each loaded assembly's path; mechanisms such as startup logging of `Assembly.Location` and file version, or host tracing: UNVERIFIED (not established on Learn in this session) | Same, but the files are in the artefact; their file versions can be read before running | Run the image locally/CI; same mechanisms inside the container |
| Observing on the target without a public endpoint | Logs (Windows filesystem application logging turns off after 12 h [L64]; Linux file-system logging with quota/retention [L64]; `az webapp log tail` [L33]); Windows Kudu Debug Console [L34]; Linux SSH browser terminal / `az webapp exec` [L33, L39]. Console access requires network access to the SCM endpoint [L39] | Same consoles | Linux container: browser SSH and `az webapp exec` via Kudu proxy, no sshd needed, image needs `/bin/bash` (browser) or a named shell [L39, L40]; the SCM site runs in a separate container and cannot see the app container's files or processes [L41]. Windows containers have browser SSH [L39] but need Premium (H1) |
| Evidencing CI-runtime equivalence to the target | Requires two observations: the runtime version string on CI and on the target. They can differ: CI takes whatever `10.0.x` setup-dotnet installs; the target takes the platform's (and on Linux the channel's) patch. Equivalence is not structural | Structural: the same artefact bytes (a hash) carry the runtime; the remaining dependency is the OS (native libraries are not included [L38]) | Structural: the same image digest; the remaining dependency is the host kernel |

Facts specific to this repository:
- If F1 on Windows is used, the process is 32-bit [L1, L9]; CI on ubuntu-latest x64 is a different OS
  and runtime kind (decision 1 asks for the artefact on "the target's operating system and runtime
  kind").
- A container option needs an image registry. A registry is another Azure service or another
  provider, which decision 4 puts out of scope unless widened.
- The runtime version Web runs on is only a minimum in runtimeconfig (LOCAL, above); the GHSA IDs #16
  addresses are listed at Directory.Packages.props:49-51 (Xml) and
  src/Envanex.Infrastructure/Envanex.Infrastructure.csproj:16-20 (Pkcs). The runtime versions that fix
  those advisories are not in the repository and not on Learn: UNVERIFIED (the advisory database
  would settle it).

### H5. Deploy on merge to main

Methods documented for GitHub Actions [L42] (all deploy with `azure/webapps-deploy@v3`; the package is
a folder or zip):

| Method | Authentication | Basic auth needed | Permissions |
|---|---|---|---|
| OpenID Connect, Entra app/service principal + federated credential | `azure/login@v2` with `client-id`, `tenant-id`, `subscription-id`; workflow `permissions: id-token: write`; short-lived tokens; Learn's recommendation | No | Role assignment "Website Contributor" scoped to the app (`az role assignment create … --scope …/sites/<app>`) [L42] |
| OpenID Connect, user-assigned managed identity (Deployment Center or the create wizard) | Same login action; Deployment Center can create the identity and the federated credential and commit a workflow | No | Creating it needs rights to assign roles and configure federated credentials; otherwise an existing identity with Website Contributor [L42] |
| Publish profile | App-level credential in a GitHub secret (`AZURE_WEBAPP_PUBLISH_PROFILE`) | **Yes**; Linux additionally needs `WEBSITE_WEBDEPLOY_USE_SCM=true` before downloading the profile [L42] | Contributor-level on the app to obtain app-level credentials [L43] |
| Service principal secret | `az ad sp create-for-rbac --role "Website Contributor"` JSON in a secret | No | Website Contributor [L42] |

- **Basic authentication is disabled by default for new apps** [L43]; the create wizard picks OIDC
  with a user-assigned identity when basic auth is disabled, basic auth when enabled [L42]. Disabling
  FTP basic auth requires owner-level access; SCM basic auth is controlled separately; attempts are
  logged to `AppServiceAuditLogs` [L44].
- A migration step in the same workflow (H6) additionally needs database credentials or an Entra
  identity in the database and network access from the runner to Azure SQL. GitHub-hosted runner
  egress IPs are not documented on Learn, and whether the server firewall exception "Allow Azure
  services and resources to access this server" covers them is UNVERIFIED.
- Today: ci.yml has no deploy job and triggers on `pull_request` and `push` to main (ci.yml:3-7).

**Setting and lifting the restricted first deploy's access restriction** [L5, L6]:
- Main site: allow rules for the human's addresses, unmatched rule action Deny
  (`ipSecurityRestrictionsDefaultAction=Deny`); lifting = set it to Allow or remove the rules
  (`az resource update … --set properties.siteConfig.ipSecurityRestrictionsDefaultAction=Allow`).
- SCM site: either "Use main site rules" (then the deploy client must match the main rules) or its own
  rule set (`-TargetScmSite` in PowerShell, `scmIpSecurityRestrictions` in ARM/Bicep). The deploy
  action talks to the SCM site [L5]; runner addresses: UNVERIFIED (above).
- Restrictions are per slot and do not move in a swap [L32].
- Whether changing access restrictions restarts the app: UNVERIFIED.
- Conflicts: apex domain + managed certificate needs no IP restrictions [L7] (see "Facts found…").
  Whether Always On pings and Health check pings are subject to access restrictions: UNVERIFIED
  (Health check requests are "sent to your site internally" [L4]).

### H6. Migrations and database identity

Repository facts: two chains, each with its own history table: business `dbo.__EFMigrationsHistory`
(default) and Identity `auth.__EFMigrationsHistory` (AuthSchema.cs:10-11,
IdentityDbContextOptionsExtensions.cs:19-25). Commands need `--context` (CLAUDE.md:24-27). The
Identity chain creates schema `auth` (InitialIdentitySchema.cs:14-15). Design-time factories read
`ENVANEX_CONNECTION_STRING`, not configuration (EnvanexDbContextFactory.cs:12-19,
EnvanexIdentityDbContextFactory.cs:12-19). EF Core is 10.0.11 (Directory.Packages.props:17-18), so the
EF Core 11 `--context "*"` wildcard [L45 What's new 11] does not apply: two contexts mean two scripts
or two bundles or two runtime calls.

| Mechanism | Facts [L45, L46] |
|---|---|
| Migration bundle (`dotnet ef migrations bundle --context …`) | Built in CI, run later without SDK, EF tools or source; `--self-contained`, `--target-runtime <RID>`; applies only missing migrations; uses EF migration locking (EF 9+); runs `UseSeeding`; cannot be inspected for SQL; `--connection` overrides the connection string; set `ASPNETCORE_ENVIRONMENT` explicitly when building and running (design-time defaults to Development and can load user secrets). Whether `--connection` overrides a connection set inside this project's `IDesignTimeDbContextFactory` (which throws when `ENVANEX_CONNECTION_STRING` is unset, EnvanexDbContextFactory.cs:14-19): UNVERIFIED |
| Idempotent SQL script (`dotnet ef migrations script --idempotent --context …`) | Reviewable artefact; checks the history table; **not** covered by EF migration locking; needs a separate tool to execute |
| At startup (`Database.MigrateAsync()`) | EF 9+ takes a database-wide lock; throws on pending model changes; Learn lists trade-offs: the app needs schema permissions, rollback is harder, SQL is not reviewed; "prefer a migration bundle for automation or a SQL script when review and approval are required". Not present in src today |

**Order relative to the new build starting.** The boot-time queries project every mapped column
(docs/roadmap.md:205; H3 step 5), so a new Identity column must exist before the build that maps it
boots. Without slots, a deploy step that migrates before the new code starts leaves the old code
running against the new schema in between; with slots (S1), the staging slot warms up against the
database while production still serves (H9), so both builds meet the new schema. Whether the old
build tolerates a given migration depends on the migration (additive nullable columns vs. non-null
columns without defaults); no rule for this exists in the repository: UNVERIFIED as a policy.
`dotnet ef migrations has-pending-model-changes` can run in CI [L45].

**Identity.**

| | SQL authentication | Microsoft Entra + managed identity |
|---|---|---|
| App connection | Login/password inside `ConnectionStrings:EnvanexDb` (a secret, H7) | `Authentication=Active Directory Managed Identity` in the connection string; `CREATE USER [<identity>] FROM EXTERNAL PROVIDER` run by the Entra admin [L47, L48]. Azure.Identity 1.17.1 and Microsoft.Identity.Client 4.84.2 are already in Web's dependency graph (LOCAL Envanex.Web.deps.json:38, :567) |
| Token cache note | n/a | Permission changes take effect only after the cached token expires [L47] |
| Secret rotation | Password rotation is a manual or automated process | No password |

Least privilege, from Learn: "Use a separate identity for deployment that has permission to change
the schema. The identity used by the application at run time should normally have only the
permissions the application needs to read and write data" [L45]; quickstarts grant `db_ddladmin` to the
app identity but warn it is not a production practice [L48]. From the code: the running app performs
no DDL (no `Migrate`/`EnsureCreated` in src); it reads and writes `auth.*` (roles, users, user-roles,
refresh tokens) and business tables. The migration identity needs DDL including `CREATE SCHEMA`
(schema `auth`, InitialIdentitySchema.cs:14-15) and write access to both history tables. Whether
Entra-only authentication and service-principal database users work on a free-offer database is not
stated on the pages read: UNVERIFIED.

### H7. Configuration and secrets

**How platform settings reach configuration.**
- App settings are injected as environment variables at start; adding, removing or editing one
  restarts the app [L3]. Values override `appsettings.json` [L33, L50].
- Nested keys: `__` works on all platforms and becomes `:` [L50]. Linux requires `__` (e.g.
  `Jwt__SigningKey`) [L33]; setting names may contain only letters, digits, periods and underscores
  [L3]. Learn's Windows example uses `My:Hierarchical:Config:Data` [L33], which conflicts with [L3]'s
  naming rule; `__` avoids the question on both OSes.
- Special characters in values must be escaped for the target OS (Linux `$` example) [L3].
- Connection strings set in the "Connection strings" section arrive as prefixed environment
  variables (`SQLAZURECONNSTR_`, `SQLCONNSTR_`, `CUSTOMCONNSTR_`, …) and become
  `ConnectionStrings:{name}` [L3, L50]; an app setting `ConnectionStrings__EnvanexDb` is the
  alternative. Both are encrypted at rest [L3].
- Key Vault references (`@Microsoft.KeyVault(...)`) work for app settings and connection strings,
  through a managed identity; values are cached and refetched every 24 hours or on any configuration
  change/restart [L49]. **If a reference does not resolve, the literal reference string is used as
  the value** [L49]. Key Vault is another Azure service (decision 4 scope).
- `ASPNETCORE_ENVIRONMENT` is not set in any committed file except launchSettings (Development);
  when unset on the host, the environment the app uses: UNVERIFIED (expected Production; confirm in
  the startup log). It decides `UseExceptionHandler`/`UseHsts` (Program.cs:150-155) and OpenAPI/Scalar
  (Program.cs:142-145, :157-163).

**Guards, traced, when a value is missing.**

| Value | Where it is checked | Behaviour |
|---|---|---|
| `ConnectionStrings:EnvanexDb` (appsettings.json:2-4 ships "") | DependencyInjection.cs:20-29, during service registration | `InvalidOperationException`; host never builds |
| `Jwt:Issuer`, `Jwt:Audience` (shipped non-empty, appsettings.json:16-17), `Jwt:SigningKey` (shipped "", :18) | JwtOptionsGuard.cs:19-21, :43-49 via IdentityInfrastructureExtensions.cs:26 first, then JwtAuthenticationExtensions.cs:34 | Blank → `InvalidOperationException`; key < 32 UTF-8 bytes (JwtOptions.cs:16) → throws (JwtOptionsGuard.cs:23-28); non-positive lifetimes or idle > absolute → throws (:30-40) |
| `Auth:Cookie:SecurePolicy` | CookieSecurePolicyResolver.cs:21-41 | Absent → `Always`; unknown value → throws |
| `Demo:Enabled` (default false, appsettings.json:24) and `Demo:Password` (default "", :26) | DemoAccountSeeder.cs:61-63, :135-166, at Program.cs:217 | Enabled + blank → `InvalidOperationException` before any write; enabled + policy failure → throws with Identity codes only (password policy at IdentityInfrastructureExtensions.cs:43-47); disabled → not checked |

Facts relevant to topic 2: an **unresolved Key Vault reference** is a non-blank string far longer than
32 bytes (`@Microsoft.KeyVault(SecretUri=` alone is 30 characters), so `JwtOptionsGuard` would accept it
and JWTs would be signed with the reference text; whether such a string also passes the demo password
policy (12+ chars, digit, upper, lower; IdentityInfrastructureExtensions.cs:43-47) depends on the URI
content. The guard messages name user-secrets (JwtOptionsGuard.cs:13, :60-61;
DependencyInjection.cs:26-28; DemoAccountSeeder.cs:30, :143), not App Service configuration. Data
Protection is not involved in JWT signing: the key comes from configuration
(JwtAuthenticationExtensions.cs:96).

### H8. Data Protection key ring

**Repository:** `src/` contains no `AddDataProtection`, `PersistKeysTo…` or any "DataProtection"
reference (grep: no matches). Defaults apply. The cookie scheme (JwtAuthenticationExtensions.cs:66-81)
and antiforgery (Program.cs:189) use them. Blazor's Data Protection use also covers deserializing Razor
components [L10, Container Apps section].

| Host | Default key storage | Restart / idle unload | Redeploy | Slot swap | Instances |
|---|---|---|---|---|---|
| App Service, Windows (code) | `%HOME%\ASP.NET\DataProtection-Keys`, network storage, **not encrypted at rest** [L51, L52] | persists (network storage) [L51] | the folder is outside `wwwroot`; survival across a redeploy is not stated: UNVERIFIED | **not shared between slots**; a swap makes cookies undecryptable and signs users out [L51, L52] | shared within a slot [L51] |
| App Service, Linux (code) | Whether the "Azure Apps" detection [L51] applies on Linux, and where the ring lands: UNVERIFIED (confirm from the Data Protection startup log line on the host) | depends on the location | UNVERIFIED | same slot rule assumed: UNVERIFIED | UNVERIFIED |
| Linux custom container | Learn conflicts: `/home` is "shared across scaled instances by default" if `WEBSITES_ENABLE_APP_SERVICE_STORAGE` is unset [L30] vs. "persistent storage is *disabled* on Linux custom containers" by default and "won't persist across restarts" [L40, L41]. If not persisted, the ring lives in the container file system and is lost on every restart | lost if not persisted | lost if not persisted | per slot | not shared if not persisted |

**When the ring changes:** existing auth cookies can't be decrypted and users are signed out
[L51, L52]; antiforgery tokens issued under the old ring fail validation (the exact response for a
static form POST: UNVERIFIED); prerendered component state protected by Data Protection can't be read
[L10]. JWTs and refresh tokens are not Data Protection payloads (no Data Protection use in src).

**Options (no choice):** accept the defaults (single slot, Windows); persist keys to the database
through `PersistKeysToDbContext` (needs the `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`
package, a `DataProtectionKeys` table and a migration) [L51 configuration overview]; persist to the
file system under a persisted path; persist to Blob Storage protected by Key Vault (other services,
out of scope unless widened) [L10, L51]. Explicit persistence removes the default at-rest encryption
unless a protector is configured [L51 key encryption].

### H9. Restart and overlap

Can two processes of the app run at once on one instance? **Yes**, documented:
- File-server change (maintenance or failure): "the update mechanism starts the new worker process
  first, it completes its startup, and it sends new requests to the new worker process … existing
  requests have 30 seconds by default to complete in the old worker process" — on all active
  instances simultaneously [L31]. "Changing an environment variable under load can simulate what a
  File Server change does" [L31]; app-setting edits restart the app [L3].
- Worker replacement: the app starts on a new worker while the old one finishes requests [L31].
- Slot swap (S1): the source slot's instances restart with the target's settings and are warmed up
  (`GET /`, any response counts) while the target stays online; then routing switches and the former
  production is recycled [L32]. Two app processes (one per slot) run against whatever database each
  slot's connection string names.
- Linux custom container: "While the new container is pulled and started, App Service continues to
  serve requests from the old container" [L40].
- "Completely avoiding restarts isn't possible" [L31].

Effects (facts only; the demo lifecycle is topic 2):
- Demo first seeding: two processes first-seeding with `Demo:Enabled=true` can collide; the loser's
  boot fails and heals on restart (DemoAccountSeeder.cs:19-26, docs/roadmap.md:206). Role seeding
  tolerates the race (IdentityRoleSeeder.cs:45-57, test
  `EnsureRolesAsync_RunByTwoHostsAtOnce_ShouldNotThrowAndShouldLeaveExactlyTwoRoles`). The "single
  instance" assumption in DemoAccountSeeder.cs:24-25 does not prevent overlap, as the same comment
  says.
- Blazor circuits: in-process; lost when the old process stops; clients must reconnect and get a new
  circuit (no circuits exist yet, H1).
- Rate limiter counters: in-memory per process (`PartitionedRateLimiter.Create`, Program.cs:103-108;
  `AddPolicy`, :111-139). During overlap each process has its own windows (each grants its full
  limits); every restart resets them. Durable limiter state is a topic 2 question.
- Data Protection: shared folder within a slot (Windows), so overlap within a slot keeps cookies
  valid; a swap does not (H8).

### H10. Reverse proxy, client address and the global limiter

**a. Behind the App Service front end**
- TLS terminates at the front ends; "All HTTPS requests reach your app as unencrypted HTTP requests"
  [L33] (the statement is not split by OS).
- `RemoteIpAddress`: without the forwarded-headers middleware it is the proxy's address [L54].
  The specific address and its form on App Service (IPv4, or IPv4-mapped IPv6 as Learn's sample
  networks suggest) are not documented: UNVERIFIED; the repository's claim that it is the front end's
  address for every request (docs/roadmap.md:173, ADR 0007:264-266) is unverified by Learn. Only the
  real host (logging `Connection.RemoteIpAddress`) settles it.
- Headers: Learn's App Service page says to forward `X-Forwarded-For` and `X-Forwarded-Proto` [L33]. The
  full set of headers the front end sends, and their form (IP alone or `IP:port`, append vs.
  overwrite of a client-supplied `X-Forwarded-For`), are not documented on Learn: UNVERIFIED. HTTP
  logging placed after `UseForwardedHeaders` is Learn's troubleshooting method [L53].
- Pinning `KnownProxies`/`KnownNetworks`: **not possible to a narrow documented list.** Learn's App
  Service sample trusts the three private ranges 10.0.0.0/8, 192.168.0.0/16, 172.16.0.0/12 (written
  as IPv4-mapped IPv6 /104, /112, /108) and states: "These three subnets encapsulate the applicable
  Azure subnets. At the moment, it's not possible to narrow it down further" [L33]. In .NET 10 that
  sample's `KnownNetworks`/`IPNetwork` are obsolete with warning **ASPDEPR005**; the replacement is
  `KnownIPNetworks` with `System.Net.IPNetwork` [L56]; with `TreatWarningsAsErrors`
  (Directory.Build.props:7) the sample as written fails the build. Defaults: `ForwardedHeaders=None`,
  `KnownProxies` = loopback only, `ForwardLimit=1` (only the rightmost entry is processed) [L53, L54];
  unknown proxies' headers are ignored [L55].
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`: enables `XForwardedFor | XForwardedProto` and **clears
  `KnownProxies` and `KnownIPNetworks`**, so every upstream address is trusted [L54, L55]; it "doesn't
  enable features such as the `KnownProxies` option to restrict which IPs forwarders are accepted
  from" [L53]. Learn notes it is "sometimes used" in cloud environments because proxy IPs change [L55].
- Scheme into `UseHsts` (Program.cs:150-155) and `UseHttpsRedirection` (Program.cs:172): Learn
  conflicts. [L53]: these two "put a site into an infinite loop if deployed to an Azure Linux App
  Service … behind any other reverse proxy besides IIS", because Kestrel sees `http`. [L57, L58]: if no
  HTTPS port can be determined (`HttpsRedirectionOptions.HttpsPort`, `HTTPS_PORT`/`ASPNETCORE_HTTPS_PORT`,
  or `IServerAddressesFeature`), the middleware logs "Failed to determine the https port for redirect"
  and disables itself, explicitly to support "hosted scenarios in which TLS is terminated before
  reaching the server". Which happens depends on whether an HTTPS port is discoverable on the target:
  UNVERIFIED (real host). Whether HSTS is emitted for a request the app sees as `http`: UNVERIFIED.
  The platform "HTTPS Only" setting redirects HTTP before the app [L3] and is off by default [L68].
  On Windows (in-process IIS), what scheme and client address the app sees: UNVERIFIED.
- `LoginRateLimitPartition.GetKey` receives `context.Connection.RemoteIpAddress?.ToString() ?? "unknown"`
  (LoginRateLimitPartition.cs:27-32). Without middleware: whatever the front end's connection address
  is (above). With trusted forwarded headers: the address the middleware writes from
  `X-Forwarded-For`. The tripwire test stays green either way (LoginRateLimitPartitionTests.cs:36-48,
  docs/roadmap.md:173).

Trust-model options, since pinning is not possible (topic 2 decides): trust the RFC 1918 ranges per
[L33] (with `KnownIPNetworks`); trust all forwarders (`ASPNETCORE_FORWARDEDHEADERS_ENABLED` or cleared
lists) and rely on `ForwardLimit=1` taking the rightmost value — sound only if the front end appends
the real client address last, which is UNVERIFIED; read a platform-specific header — none documented
on Learn (UNVERIFIED); put a documented proxy in front (Front Door, Application Gateway: other
services, out of scope); keep one shared partition (today's fail-closed behaviour); partition by
something other than the address.

**b. Global limiter and the requests a page load sends**
- Repository: one fixed-window partition `"global"` for every request, 100 per 60 s
  (Program.cs:101-109; appsettings.json:5-8; defaults Program.cs:59-61). `UseRateLimiter`
  (Program.cs:169) runs before every endpoint; `MapStaticAssets().AllowAnonymous()` (Program.cs:193)
  has no rate-limit exemption; no `DisableRateLimiting` exists in src (grep). Requests re-executed by
  `UseStatusCodePagesWithReExecute` (Program.cs:171) run downstream of the limiter. The counters are
  per process (H9).
- A page load, from App.razor: the document; `lib/bootstrap/dist/css/bootstrap.min.css` (:9);
  `app.css` (:10); `Envanex.Web.styles.css` (:11); `favicon.png` (:13); `_framework/blazor.web.js`
  (:20). Whether `<ResourcePreloader />` (:8) and `<ImportMap />` (:12) add requests, and how browser
  caching of fingerprinted assets reduces repeats: UNVERIFIED. Enhanced navigation and form posts are
  fetches from blazor.web.js (Program.cs:191-192). Radzen assets arrive with topic 3.
- An interactive circuit (none today, H1): the `/_blazor` endpoints carry negotiate, the transport,
  disconnect and initializers (Program.cs:199-212). Over WebSockets the transport is one long-lived
  request. Over Long Polling each poll is a request held up to `PollTimeout` = 90 s, and client-to-server
  messages are separate requests [L12]. All transports are enabled by default [L12]; Long Polling is
  used when WebSockets is unavailable [L10] — e.g. the WebSockets setting Off (its default) [L10]; at
  the F1 cap of 5 per instance [L1] the behaviour is UNVERIFIED.
- Platform requests that reach the app and pass through the limiter: Always On `GET /` every 5 min
  [L3]; Health check ping every minute per instance [L4]; Linux container readiness `GET
  /robots933456.txt` [L33] and `WEBSITE_WARMUP_PATH` [L30, L31]; Windows application initialization
  request to `/` on start [L31]; slot-swap warm-up `GET /` per instance [L32]. A Health check ping
  answered 429 by the limiter would count as unhealthy (not 200-299 [L4]); how the Linux readiness
  check treats 429: UNVERIFIED.

### H11. What only the real host can confirm, and the earliest restricted deploy

**Only the deployed target can confirm:**
1. `Connection.RemoteIpAddress` value and form; the `X-Forwarded-*` headers and their format (H10a).
2. Whether `UseHttpsRedirection`/`UseHsts` loop or disable themselves (H10a).
3. Whether the app unloads when idle on Linux, and the observed cold-start sequence (H1, H3).
4. SqlClient's actual open-retry count and timing against the free serverless endpoint, and the
   first visitor's experience on a paused database (H3).
5. Billed compute of this database (`app_cpu_billed`, "Free amount consumed") per visit, during pause
   latency and resume (H2).
6. The runtime patch version on the target and, on Linux, the release channel's effect (H4).
7. Which `System.Security.Cryptography.Pkcs`/`.Xml` copies load on the target, or that they do not load
   (decision 1's target confirmation; H4).
8. Where the Data Protection key ring lands on Linux and whether it survives restart and redeploy (H8).
9. Which platform requests reach the app (Always On, readiness, warm-up) as seen in logs (H10b).
10. Key Vault reference resolution status, if used (H7).
11. Whether access restrictions affect Always On / Health check pings and the deploy path (H5).
12. The error a client gets when the free limit is exhausted under AutoPause (H2).

**Prerequisites for a restricted, non-public first deploy** (reported, not ordered by preference):
- Decision 1's local/CI steps: final package graph (`dotnet list package --include-transitive`), publish
  artefact contents, selected runtime vs. the advisories' fixed versions, and the artefact run on the
  target OS and runtime kind with each loaded assembly's source and version observed; decision 2's
  evidence rules. These depend on: the shells decision (H12, it changes the graph), the deploy
  mechanism (H4, it changes the artefact and who supplies the runtime) and the target OS/bitness (H1).
- Blocker wording: docs/roadmap.md:173 and :175 say "Must be closed before the first **public**
  deploy"; :174 says "before the demo goes **public**". By that wording none of the three blocks a
  restricted non-public deploy. The "Closes in" cells say "PR 7 — **blocker on the deploy**"
  (:173-175), which does not say "public". The two wordings differ (open question).
- Platform resources and settings (paid ones are the human's decision): plan, app, database;
  `ConnectionStrings:EnvanexDb`, `Jwt:SigningKey` (≥ 32 bytes) and the other Jwt values; `Demo:Enabled`
  left false (appsettings.json:24) so no password is needed (DemoAccountSeeder.cs:61); access
  restrictions on main and SCM sites in place before the first artefact lands (H5).
- A migrated identity database before the first boot (docs/roadmap.md:205; H6), and a path for
  migrations (H6).
- The deploy workflow and its authentication (H5).

**Earliest point in PR 7:** after the shells decision is executed, the deploy mechanism and target OS
are chosen, the decision-1 local/CI evidence exists, and the resources, settings and migrations
above are in place. The UI design phase (docs/roadmap.md:73-78) is not, by any recorded wording, a
prerequisite of a restricted deploy. The PR split is the human's decision.

**What an early restricted deploy would validate:** items 1-12 above, except where they need public
traffic; the deploy pipeline and its authentication; configuration binding (`__` keys, connection
strings); boot against Azure SQL; logging and console access paths.
**What it would not validate:** circuits and WebSockets (no interactive component exists yet, H1);
rate limiting across many real client addresses (only allowed addresses reach the app); the free
allowance under a public visit pattern; the demo lifecycle and session revalidation (topic 2); the
error pipeline and CSP (topic 2); the UI (topic 3). The restriction itself may change some facts
(Always On/Health check reachability, managed certificate issuance for an apex domain [L7]).

### H12. #16's package graph, the empty shells, and cost inputs

**a. Package graphs** (LOCAL restore outputs; versions match Directory.Packages.props at HEAD).

*Shells kept (today):*
- Web → SoapApi (Envanex.Web.csproj:10) → SoapCore 1.2.1.14 (SoapApi.csproj:6) → System.ServiceModel.Http
  8.1.1 → System.ServiceModel.Primitives 8.1.1 → **System.Security.Cryptography.Xml 8.0.2** (LOCAL
  src/Envanex.SoapApi/obj/project.assets.json:47-52, :124-128, :179-184). SoapCore itself lists only
  System.CodeDom 9.0.2 and System.ServiceModel.Http 8.1.1. The comments at Directory.Packages.props:49-50
  and SoapApi.csproj:7 ("SoapCore depends on … 8.0.2") compress this chain.
- In SoapApi (SDK `Microsoft.NET.Sdk`, no direct ASP.NET Core framework reference; SoapCore brings one
  through the package): the direct reference (SoapApi.csproj:8) resolves **Xml 10.0.13**, which brings
  **Pkcs 10.0.13** (LOCAL SoapApi assets :83-123). Pruning data is not added for frameworks that come
  through packages [L61], which is why the override is needed there.
- In Web (SDK `Microsoft.NET.Sdk.Web`): Xml is pruned (LOCAL Web assets :4423); SoapCore's dependency
  list in Web shows no Xml (:1010-1015); Pkcs 9.0.21 arrives from Infrastructure (:1224) but is not in
  Web's deps.json (H4). Pkcs's chain: EF Core SqlServer 10.0.11 → Microsoft.Data.SqlClient 6.1.6 →
  Pkcs 9.0.11, overridden to 9.0.21 by Infrastructure's direct reference
  (Envanex.Infrastructure.csproj:16-21; LOCAL Infrastructure assets :487, :4333-4336).
- Worker (`Microsoft.NET.Sdk.Worker`) → Infrastructure: ships the Pkcs 9.0.21 package DLL (LOCAL, H4).
  Worker is not deployed (Web is the single host) but is built by CI through the solution.

*Shells deleted:* Web's graph loses SoapCore, System.ServiceModel.*, System.CodeDom; nothing in the
solution references System.Security.Cryptography.Xml directly any more; the Worker's shipped Pkcs
package copy disappears. **The Pkcs override (Directory.Packages.props:55, Infrastructure.csproj:21)
concerns Infrastructure's own graph, which does not depend on either shell; deletion does not change
it.**

Every place deletion touches (path:line):
- Envanex.slnx:6 (SoapApi), :8 (Worker).
- src/Envanex.Web/Envanex.Web.csproj:10 (ProjectReference to SoapApi).
- tests/Envanex.Domain.Tests/ArchitectureTests.cs:9 (`ExpectedSoapApiReferences`), :10
  (`ExpectedWebReferences` contains "Envanex.SoapApi"), :36-42 (`SoapApi_ShouldOnlyReference_Application`,
  which reads `src/Envanex.SoapApi/Envanex.SoapApi.csproj` from disk via :175-186 and would throw once
  the file is gone), :114-120 (`Web_ShouldOnlyReference_ApplicationInfrastructureAndSoapApi`, name and
  expectation).
- Directory.Packages.props:33-34 (SoapCore), :36-38 (Microsoft.Extensions.Hosting,
  Microsoft.Extensions.Hosting.WindowsServices), :49-52 (Xml override and its comment).
- The project folders: src/Envanex.SoapApi/ (Envanex.SoapApi.csproj) and src/Envanex.Worker/
  (Envanex.Worker.csproj, Program.cs, appsettings*.json, Properties/launchSettings.json).
- Documentation that names the shells: CLAUDE.md:42, :44; docs/roadmap.md:27-28, :195; README.md:18
  (SoapCore in the stack table); docs/adr/0001-layered-architecture-and-dependency-rule.md:23 and
  docs/journal/0001-solution-scaffolding.md (historical records; the roadmap treats ADRs as not
  rewritten, docs/roadmap.md:194).

Only `dotnet list package --include-transitive` after deletion can settle: whether any remaining
project still resolves System.Security.Cryptography.Xml (and which version); which Pkcs version each
remaining project and test project resolves; whether NuGet Audit (on for transitive packages in .NET
10 [L63]) raises any warning that `TreatWarningsAsErrors` turns into a break; whether unused central
`PackageVersion` entries produce any diagnostic (UNVERIFIED). The researcher cannot run it.

**b. Cost inputs (no prices)**

| Resource | Meter / what to price | Source |
|---|---|---|
| App Service plan | Tier (F1/B1/S1), OS (Windows/Linux), region, instance count; dedicated tiers are an hourly rate per instance prorated to the second; Free carries no charge; the plan keeps charging when empty | [L59], [L60] |
| Deployment slots, custom domains, managed certificates, backups | No separate charge as features; slots consume the plan's capacity | [L60] |
| App Service domain / App Service certificate | Yearly purchase and renewal; App Service certificates live in Key Vault (separate charge) | [L59], [L60] |
| IP-based TLS binding | Hourly per binding (first one free on some Standard+ tiers); SNI bindings free | [L59], [L60] |
| Outbound data | F1: 165 MB daily quota; B/S: data-transfer rates | [L1], [L2] |
| Azure SQL free offer | Within 100,000 vCore-s, 32 GB data, 32 GB backup: no charge. With BillOverUsage: General Purpose serverless vCore-seconds beyond the allowance; storage beyond the free amounts (UNVERIFIED how storage overage is metered) | [L13], [L16] |
| Azure SQL outside the free offer | Serverless compute (vCore-s, min-billing rule), data storage, backup storage redundancy | [L16], [L17] |
| Diagnostic logs | Storage account (Blob, needed for Windows long-term app logs) or Log Analytics, charged separately | [L59], [L64] |
| Key Vault (if references are used) | Per-operation; references refetch every 24 h and on every restart/config change | [L49]; meter details UNVERIFIED |
| Container registry (container option only) | Registry tier and storage; another service or provider | scope fact, H4 |
| Front Door / Application Gateway (only if H10a's proxy option is taken) | Separate services | out of scope |
| Spending limit | With a subscription spending limit, resources are disabled for the rest of the billing period when the credit is used | [L59] |
| GitHub Actions minutes | Outside Azure | — |

Regional restriction for the free SQL offer: "If you use **Advanced configuration**, the region
selected for the first free tier database applies to all free tier databases in that subscription and
can't be changed" [L13]. Per-region availability of the offer is not stated on the pages read:
UNVERIFIED. Microsoft Azure for Students Starter is not supported [L13]. Free App Service plans: 10 per
region [L1].

## Existing patterns to follow

- Fail fast at boot with the offending key named: DependencyInjection.cs:20-29,
  JwtOptionsGuard.cs:43-49, CookieSecurePolicyResolver.cs:38-41, DemoAccountSeeder.cs:139-165.
  Seeding failures are thrown, not logged, so a misconfigured host never serves
  (IdentitySeedingExtensions.cs:13-16, Program.cs:215-216; ADR 0008:126-130).
- `Result` for expected failures, exceptions for bugs and infrastructure faults (CLAUDE.md:62-66);
  `DemoAccountSeeder.SeedAsync` returns `Result`, the call site converts failure to an exception.
- Named exemptions from the fallback policy, each written where it is read: `MapStaticAssets().AllowAnonymous()`
  (Program.cs:193), the `/_blazor` route-pattern exemption (Program.cs:197-213), the anonymous
  `/not-found` re-execution target (Program.cs:184). A health endpoint would follow this pattern with
  its own behaviour test (agreed framework).
- Rate-limit switches read from configuration with code defaults (Program.cs:58-66); the middleware
  and the login policy are registered unconditionally (Program.cs:68-71, :167-169).
- Migrations: one chain per context, `--context` always, generated files normalized to LF without BOM
  (CLAUDE.md:24-35); the test fixture applies migrations, it does not create the schema from the model
  (docs/roadmap.md:119-121).
- Central package management; overrides documented in comments with the advisory IDs
  (Directory.Packages.props:25-28, :49-55; Infrastructure.csproj:16-21). `TreatWarningsAsErrors` is
  global (Directory.Build.props:7), so obsolete APIs (ASPDEPR005) and NuGet audit warnings break builds.
- Layers: hosting and pipeline changes live in Envanex.Web (Program.cs); EF provider options live in
  Envanex.Infrastructure (DependencyInjection.cs, IdentityDbContextOptionsExtensions.cs). Nothing in
  H1-H12 requires Envanex.Domain or Envanex.Application changes; a retry or Data Protection store
  would not cross the dependency rule if kept in Infrastructure/Web.

## Data model touched

This topic changes no schema. Facts the planner needs:
- Schemas: `dbo` (business, EnvanexDbContext) and `auth` (Identity, EnvanexIdentityDbContext;
  AuthSchema.cs:10). History tables `dbo.__EFMigrationsHistory` and `auth.__EFMigrationsHistory`
  (AuthSchema.cs:11, IdentityDbContextOptionsExtensions.cs:19-25).
- Migrations at HEAD: `20260904115921_InitialSchema` (business);
  `Identity/20260918181955_InitialIdentitySchema` (creates schema `auth`, :14-15) and
  `Identity/20260918191955_AddRefreshTokens`.
- Tables read at boot: `auth.AspNetRoles` always; `auth.AspNetUsers`, `auth.AspNetUserRoles` when the
  demo is enabled (H3). Runtime writes: roles, users, user-roles, `auth.RefreshTokens`
  (docs/roadmap.md:181).
- Options that would add schema (not chosen): a Data Protection keys table via
  `PersistKeysToDbContext` (H8), which would be a new migration on whichever context hosts it.

## Risks and unknowns

**Documented limits that hold on every tier (decision 4 asks for these):**
- **KnownProxies/KnownNetworks cannot be pinned to a narrow, stable, documented list on App Service**:
  Learn's own configuration trusts the three RFC 1918 ranges and says "it's not possible to narrow it
  down further" [L33]. docs/roadmap.md:173's closing condition ("the real `KnownProxies`/`KnownNetworks`")
  cannot be met as worded on any tier; topic 2 owns the trust model.
- **Restarts cannot be avoided, and overlapped restarts run two processes on one instance** on every
  tier [L31]; app-setting changes restart the app [L3]. In-memory limiter counters and circuits are lost
  or split on every tier; the demo first-seeding race (docs/roadmap.md:206) can occur on every tier,
  single instance included.
- **The free SQL offer's auto-pause delay is fixed at 15 minutes** [L13], and the first connection to a
  paused database always fails with 40613 [L15]: with the current boot path (no retry, H3) a cold
  start against a paused free database can fail on every App Service tier.

**Other risks:**
- No Learn page shows its "Last updated" date through the tools; every Learn citation's date is
  UNVERIFIED.
- All `LOCAL` evidence (bin/obj) may be stale relative to HEAD.
- Learn contradictions found: SqlClient `ConnectRetryCount` default on Azure endpoints [L22] vs [L23];
  Linux custom container `/home` persistence default [L30] vs [L40]/[L41]; free databases per
  subscription [L13] vs [L19]; HTTPS redirection loop on Linux [L53] vs self-disable without an HTTPS
  port [L57]/[L58]; Windows app-setting names with `:` [L33] vs the naming rule [L3]; Linux idle unload
  [L3] vs [Q&A].
- An unresolved Key Vault reference becomes the literal string [L49] and passes `JwtOptionsGuard`
  (H7) — the boot guard does not detect it (topic 2).
- Learn's App Service forwarded-headers sample uses obsolete APIs (ASPDEPR005 [L56]); copied as is it
  breaks the build under `TreatWarningsAsErrors`.
- A database-touching health check or any always-open session exhausts the free allowance in about
  41 hours (H2); after exhaustion under AutoPause the whole app, login included, is down until the 1st
  of the month.
- F1 on Windows is 32-bit [L1, L9]; local and CI runs are x64; decision 1 needs the artefact on the
  target's runtime kind.
- A container option needs a registry outside the current scope (decision 4).
- GitHub-hosted runner addresses are unknown (H5, H6): restricting the SCM site or the SQL firewall by
  address may block deploys and migrations.
- An apex custom domain with a managed certificate needs no IP restrictions at issue and renewal [L7].
- Which shared framework supplies Pkcs to Web is an inference (H4); the advisories' fixed runtime
  versions are not established (H4).
- ADR 0008 rejected hosted-service seeding (ADR 0008:156); a deferred-seeding option reopens it.
- Free App Service and free SQL have no SLA [L1, L13].
- The error a client receives from a database paused for exhaustion is undocumented (H2).

## Open questions for the human

1. Operating system: Windows (code), Linux (code) or Linux custom container.
2. Plan tier (F1, B1, S1) and region; every paid resource is your decision.
3. Deploy artefact kind: framework-dependent, self-contained (which RID, given F1 Windows is 32-bit),
   or container (which implies widening the scope to a registry).
4. Deploy authentication: OIDC with an Entra app/service principal, OIDC with a user-assigned managed
   identity, a service-principal secret, or a publish profile (requires enabling basic auth).
5. Migration mechanism (bundle, idempotent script, or startup), where it runs (runner with SQL firewall
   access, or on the App Service instance), and the order/compatibility rule between a migration and
   the build that is still running.
6. Database identities: SQL authentication or Entra/managed identity; one identity or a separate
   schema-changing identity for migrations.
7. Where secrets live: App Service settings/connection strings or Key Vault references (Key Vault
   widens the scope); and whether an unresolved reference needs a guard (topic 2).
8. Free SQL limit behaviour: AutoPause or BillOverUsage (the latter is irreversible and paid); max vCores
   (1, 2 or 4).
9. Always On on or off (B1/S1), given its effect on unload, cold starts and the database allowance.
10. Which resilient boot option, if any (H3 table), and whether ADR 0008's seeding decision is reopened.
11. Data Protection key ring: defaults, database, file system, or Blob/Key Vault (scope widening).
12. Deployment slots (S1 only): used or not, given the key-ring and overlap facts.
13. Forwarded-headers trust model (H10a options) — shared with topic 2.
14. Restricted phase details: which addresses on the main site; SCM site rules and how the deploy
    client reaches it; whether a custom domain and managed certificate are bound during the restricted
    phase.
15. Shells: keep both or delete both, and whether this is done before decision 1's package-graph
    evidence is produced.
16. Whether to widen the scope to any other service (Key Vault, Storage, Log Analytics, a registry,
    Front Door/Application Gateway).
17. Logging destination and retention on the target, given Windows filesystem logging stops after
    12 hours.
18. Whether to use the platform Health check feature; if so, its path and whether it may touch the
    database.
19. How roadmap:173-175's two wordings are read for a restricted non-public deploy ("before the first
    public deploy" vs "blocker on the deploy").
20. Which observation mechanism establishes the source and version of loaded assemblies locally/CI and
    on the target (startup logging, console inspection, other), and how runtime equivalence is
    evidenced (decision 2).
21. The source of truth for the "fixed in" runtime versions of the advisories #16 addresses.
22. The PR split for PR 7 and where the restricted deploy sits in it.

## Sources (Microsoft Learn; all retrieved 2026-11-03; "Last updated" not exposed by the tools: UNVERIFIED)

- L1 https://learn.microsoft.com/azure/azure-resource-manager/management/azure-subscription-service-limits#azure-app-service-limits
- L2 https://learn.microsoft.com/azure/app-service/web-sites-monitor
- L3 https://learn.microsoft.com/azure/app-service/configure-common
- L4 https://learn.microsoft.com/azure/app-service/monitor-instances-health-check
- L5 https://learn.microsoft.com/azure/app-service/app-service-ip-restrictions
- L6 https://learn.microsoft.com/azure/app-service/overview-access-restrictions
- L7 https://learn.microsoft.com/azure/app-service/configure-ssl-certificate
- L8 https://learn.microsoft.com/azure/app-service/app-service-web-tutorial-custom-domain
- L9 https://learn.microsoft.com/troubleshoot/azure/app-service/worker-process-percent-memory-limit-message
- L10 https://learn.microsoft.com/aspnet/core/blazor/host-and-deploy/server/?view=aspnetcore-10.0
- L11 https://learn.microsoft.com/aspnet/core/signalr/scale?view=aspnetcore-10.0
- L12 https://learn.microsoft.com/aspnet/core/signalr/configuration?view=aspnetcore-10.0
- L13 https://learn.microsoft.com/azure/azure-sql/database/free-tier?view=azuresql
- L14 https://learn.microsoft.com/azure/azure-sql/database/free-tier-faq?view=azuresql
- L15 https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-auto-pause-resume?view=azuresql
- L16 https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-billing?view=azuresql
- L17 https://learn.microsoft.com/azure/azure-sql/database/serverless-tier-overview?view=azuresql
- L18 https://learn.microsoft.com/azure/azure-sql/database/resource-limits-vcore-single-databases?view=azuresql
- L19 https://learn.microsoft.com/cli/azure/sql/db?view=azure-cli-latest
- L20 https://learn.microsoft.com/powershell/module/az.sql/new-azsqldatabase?view=azps-16.4.0
- L21 https://learn.microsoft.com/azure/azure-sql/database/free-tier-upgrade-to-hyperscale?view=azuresql
- L22 https://learn.microsoft.com/sql/connect/ado-net/connection-options?view=sql-server-ver17
- L23 https://learn.microsoft.com/dotnet/api/microsoft.data.sqlclient.sqlconnectionstringbuilder.connectretrycount?view=sqlclient-dotnet-7.1
- L24 https://learn.microsoft.com/azure/azure-sql/database/troubleshoot-common-connectivity-issues?view=azuresql
- L25 https://learn.microsoft.com/sql/connect/ado-net/configurable-retry-logic?view=sql-server-ver17
- L26 https://learn.microsoft.com/sql/connect/ado-net/sql-server-connection-pooling?view=sql-server-ver17
- L27 https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.infrastructure.sqlenginedbcontextoptionsbuilder.enableretryonfailure?view=efcore-10.0
- L28 https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency
- L29 https://learn.microsoft.com/aspnet/core/test/troubleshoot-azure-iis?view=aspnetcore-10.0 (and the errors reference https://learn.microsoft.com/aspnet/core/host-and-deploy/azure-iis-errors-reference?view=aspnetcore-10.0)
- L30 https://learn.microsoft.com/azure/app-service/reference-app-settings
- L31 https://learn.microsoft.com/azure/app-service/routine-maintenance-downtime
- L32 https://learn.microsoft.com/azure/app-service/deploy-staging-slots
- L33 https://learn.microsoft.com/azure/app-service/configure-language-dotnetcore
- L34 https://learn.microsoft.com/azure/app-service/overview-patch-os-runtime
- L35 https://learn.microsoft.com/azure/app-service/language-support-policy
- L36 https://learn.microsoft.com/dotnet/core/versions/selection
- L37 https://learn.microsoft.com/dotnet/core/deploying/runtime-patch-selection
- L38 https://learn.microsoft.com/dotnet/core/deploying/
- L39 https://learn.microsoft.com/azure/app-service/configure-linux-open-ssh-session
- L40 https://learn.microsoft.com/azure/app-service/configure-custom-container
- L41 https://learn.microsoft.com/troubleshoot/azure/app-service/faqs-app-service-linux-new
- L42 https://learn.microsoft.com/azure/app-service/deploy-github-actions (only the parts located by search in the saved fetch output were read: lines 1-50 and the matches for authentication, roles and actions; the rest of the 2,041-line page was not read)
- L43 https://learn.microsoft.com/azure/app-service/deploy-configure-credentials
- L44 https://learn.microsoft.com/azure/app-service/configure-basic-auth-disable
- L45 https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying (and EF Core 11 what's new for the wildcard: https://learn.microsoft.com/ef/core/what-is-new/ef-core-11.0/whatsnew)
- L46 https://learn.microsoft.com/ef/core/cli/dotnet
- L47 https://learn.microsoft.com/azure/app-service/tutorial-connect-msi-sql-database (connection-string form also at https://learn.microsoft.com/azure/data-api-builder/deployment/azure-app-service)
- L48 https://learn.microsoft.com/azure/azure-sql/database/azure-sql-dotnet-entity-framework-core-quickstart?view=azuresql
- L49 https://learn.microsoft.com/azure/app-service/app-service-key-vault-references
- L50 https://learn.microsoft.com/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0
- L51 https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings?view=aspnetcore-10.0 (with https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0 and https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-encryption-at-rest?view=aspnetcore-10.0)
- L52 https://learn.microsoft.com/aspnet/core/host-and-deploy/azure-apps/?view=aspnetcore-10.0
- L53 https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0
- L54 https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/security-considerations?view=aspnetcore-10.0
- L55 https://learn.microsoft.com/aspnet/core/breaking-changes/8/forwarded-headers-unknown-proxies?view=aspnetcore-10.0
- L56 https://learn.microsoft.com/aspnet/core/breaking-changes/10/ipnetwork-knownnetworks-obsolete?view=aspnetcore-10.0
- L57 https://learn.microsoft.com/aspnet/core/security/enforcing-ssl?view=aspnetcore-10.0
- L58 https://learn.microsoft.com/aspnet/core/breaking-changes/6/middleware-ambiguous-https-ports-exception?view=aspnetcore-10.0
- L59 https://learn.microsoft.com/azure/app-service/overview-manage-costs
- L60 https://learn.microsoft.com/azure/app-service/overview-hosting-plans
- L61 https://learn.microsoft.com/nuget/consume-packages/package-references-in-project-files#prunepackagereference
- L62 https://learn.microsoft.com/dotnet/standard/library-guidance/nuget-package-compatibility-rules
- L63 https://learn.microsoft.com/dotnet/core/whats-new/dotnet-10/sdk#pruning-of-framework-provided-package-references (NuGet Audit default for .NET 10 also in https://learn.microsoft.com/nuget/release-notes/nuget-7.0)
- L64 https://learn.microsoft.com/azure/app-service/troubleshoot-diagnostic-logs
- L65 https://learn.microsoft.com/dotnet/core/releases-and-support
- L67 https://learn.microsoft.com/troubleshoot/azure/app-service/web-apps-performance-faqs
- L68 https://learn.microsoft.com/azure/app-service/overview-security
- L69 https://learn.microsoft.com/azure/azure-sql/database/troubleshoot-common-errors-issues?view=azuresql
- L70 https://learn.microsoft.com/azure/app-service/app-service-web-configure-tls-mutual-auth
- [Q&A] https://learn.microsoft.com/answers/a/1910776 (Linux idle unload) and https://learn.microsoft.com/answers/a/12589722 (installed .NET patch lag) — community answers, not product documentation.
