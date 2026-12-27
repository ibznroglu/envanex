# Roadmap

Envanex is built in a fixed sequence of pull requests, each one small enough to review in a sitting
and each one leaving `main` green. This file records where the project is going, what has been
decided along the way, and how the work is run. Architectural reasoning lives in
[`docs/adr/`](adr/); this file is the map.

## Scope

An inventory ERP core: master data, an append-only stock ledger, inventory costing, and the
REST and grid surface that serves them. Purchasing, sales, invoicing, SOAP integration, the
background worker and reporting are deliberately out of scope — they were in the original plan
and were cut so the project could be finished rather than left half-built. The deferred table
below keeps them recorded.

Envanex is a portfolio project, not a commercial product. It is built to be read and judged by
engineers, which is why every architectural decision is recorded in docs/adr/ and every known
gap is tracked rather than hidden.

## Stack

| Layer | Choice |
|---|---|
| Runtime | .NET 10 (LTS) |
| UI | Blazor Web App (Server interactive) + Radzen Blazor Components (MIT) |
| API | ASP.NET Core REST, OpenAPI + Scalar, `DevExtreme.AspNet.Data` grid protocol (MIT) |
| Integration | SoapCore XML web service — cut (see Scope); the empty `Envanex.SoapApi` shell project remains (see the known-gaps row on `Envanex.SoapApi` and `Envanex.Worker`) |
| Background | .NET Worker Service hosted as a Windows Service — cut (see Scope); the empty `Envanex.Worker` shell project remains (see the known-gaps row on `Envanex.SoapApi` and `Envanex.Worker`) |
| Data | EF Core 10 + SQL Server 2022 |
| Tests | xUnit, Shouldly, Testcontainers |

**On DevExpress.** The job market this project targets asks for DevExpress experience, but the
component suite is commercially licensed and cannot ship in a public repository or a live demo. The
split is deliberate: the server side of the DevExtreme data protocol (`DevExtreme.AspNet.Data`, MIT)
is permanently part of the API, the shipped UI uses Radzen, and a `showcase/devexpress` branch will
carry the same screens rebuilt on DevExpress Blazor under a trial licence, recorded as screenshots
in the README. That branch is never merged.

## Pull requests

### Foundation

| # | Title | Status |
|---|---|---|
| 1 | `chore(solution)` — solution, projects, central package management, CI | done (#1) |
| 2 | `feat(domain)` — shared kernel: `Result`, `Entity`, `AggregateRoot`, `Money`, `Quantity`, `Currency` | done (#2) |
| 3 | `feat(infra)` — EF Core, mapping conventions, Testcontainers harness | done (#3) |

### Master data and first deployment

| # | Title | Status |
|---|---|---|
| 4 | `feat(domain)` — `UnitOfMeasure`, `Warehouse`, `Product`, first migration | done (#4) |
| 5a | `feat(api)` — application layer, repositories, unit tests | done (#6) |
| 5b | `feat(api)` — REST endpoints, hardened grid datasource, integration tests | done (#8) |
| 6a | `feat(auth)` — ASP.NET Core Identity, JWT with rotating refresh tokens, login/refresh/logout | done (#11) |
| 6b | `feat(web)` — policy-based authorization (a fallback policy with named exemptions), a Blazor cookie scheme, a read-only demo account | done (#12) |
| — | `fix(db)` — stop publishing the local SQL Server SA password | done (#14) |
| — | `chore(agents)` — enforce the agent pipeline's rules and tier models by risk | done (#15, #17) |
| — | `fix(infra)` — patch vulnerable System.Security.Cryptography.Pkcs and Xml packages | done (#16) |
| — | `fix(domain)` — bound the persisted numeric fields and reject a negative list price | done (#19) |
| 7a | `feat(auth)` — cookie and circuit session revalidation, the demo account's lifecycle | done (#20) |
| 7b1 | `feat(web)` — the app's own look: design tokens, login card, app shell, Turkish pages | done (#21) |
| 7b1b | `feat(web)` — the visual identity: logo, type, colour, the bar, the login page with its shelf labels | done (#22) |
| 7b2 | `feat(web)` — the product list: first interactive page, per-call authorization, sample catalogue, browser and live circuit tests | done (#23) |
| 7b2b | `feat(web)` — the logo's two colours, and a product's shelf label on paper | done (#24) |
| 7b3 | `feat(db)` — names sorted and searched as Turkish words, the index for their order, the end of a long list, the datasource's gaps | |
| 7b4 | `feat(web)` — a page for every status, ProblemDetails for every API error, the window for a lost connection | |
| 7b5 | `feat(web)` — one-click demo and its notice, content security policy, README, empty shell projects | |
| 7c | `feat(deploy)` — forwarded headers, limiter, key ring, **first deploy** | |

Roadmap numbers and GitHub PR numbers are not the same. The status cell of a completed row
carries the GitHub PR number it merged as. Rows numbered `—` are chores that sit between roadmap
PRs and take no number of their own.

PR 7 is the point where the project becomes publicly visible: Azure SQL free tier, App Service,
automatic deployment on merge to `main`, and a Turkish sample catalogue. The read-only demo
account's mechanism shipped in 6b, off by default; PR 7 turns it on publicly. Three blockers in
the known-gaps table must close first: the demo account's lifecycle, cookie-session revalidation,
and the login rate-limit partition key behind the reverse proxy. The runtime verification row
for #16 in the same table must also close before the first deploy.
PR 7 ships in three slices, 7a, 7b and 7c, in that order. 7a came first and had no design phase:
cookie and circuit sessions must be revalidated before any data sits behind the cookie (ADR 0008)
and before any circuit runs on `main`, and none of that work depended on the visual design, which
was decided on 2026-11-07.

7b must meet a senior-frontend bar rather than the Blazor template's. It ships in small pull
requests, so that each one shows something and can be reviewed in a sitting. 7b1 brought the ground:
design tokens, a login page, an app shell without the template's leftovers, a responsive layout down
to mobile widths, and pages built for the keyboard and the screen reader, with WCAG 2.2 AA as the
target. 7b1b puts the owner's choice of 2026-12-25 on that ground, in place of the look of
2026-11-07: the logo, the type and colour of a shelf label, a bar instead of the menu. The login
page's remaining states come with the parts that cause them. 7b2 brings the first interactive pages, the
product list and a page for each product, with a sample catalogue to show in them and a browser test
project. Radzen's grid carries the app's own styles there and no Radzen theme (7b2's plan, Decision 5).
The browser tests cover the sign-in flow, the live circuit tests that 7a asked for, and the checks of
7b1b's pages that need a browser. 7b2b gives the logo's two triangles their colours and prints one product's
shelf label. 7b3 has that list sort and search its names as Turkish words, gives the order by name its index, and
closes the gaps of the REST datasource. 7b4 brings the pages and API answers for errors, and has the window for a lost
connection say what is going on (the note of 2026-12-25 on the visual identity has its steps). 7b5 brings what a
visitor meets first: the one-click demo with its notice, a content security policy and the README.

7c carries the first deploy, with the hosting measurement that the visual decisions of 2026-11-07
left to planning, and everything after 7c ships continuously. Known gaps that name PR 7 without a
slice close in 7b or 7c. A gap that names 7b closes in the part that brings its subject. 7a closes
only the rows that name it.

### Stock core

| #  | Title | Status |
|----|---|---|
| 8  | `feat(domain)` — append-only stock ledger, `StockMovement` and balance projection | |
| 9  | `feat(domain)` — costing strategies: moving average, then FIFO | |
| 10 | `feat(web)` — stock screens, manual adjustment, movement history | |

### Deferred (out of scope)

These were planned and cut. The architecture supports them: adding an aggregate means a
repository, handlers, a controller and entries in the two error tables — the patterns are
established in ADR 0005 and ADR 0006. They are listed so the boundary is visible as a choice,
not an omission. The only real seam is the outbox: `IDomainEvent` and the event collection on
`AggregateRoot` exist but no dispatcher does, and the first genuine domain event arrives with
the stock ledger in PR 8 — that is where the question gets answered, not here.

| #  | Title |
|----|---|
| 11 | `feat(purchasing)` — supplier, purchase order, state machine |
| 12 | `feat(purchasing)` — amount-threshold approval rules |
| 13 | `feat(purchasing)` — goods receipt to stock movement, partial receipt |
| 14 | `feat(sales)` — customer, sales order, stock reservation |
| 15 | `feat(sales)` — shipment, stock issue, cost of goods sold |
| 16 | `feat(invoicing)` — invoice, VAT rounding, numbering |
| 17 | `feat(soap)` — SOAP endpoint, supplier price feed import |
| 18 | `feat(worker)` — Windows Service, outbox dispatcher, nightly jobs |
| 19 | `feat(reporting)` — T-SQL views, inventory reports, README and diagrams |

## Decisions carried forward

Recorded here because they shape work that has not started yet, and none of them belong to a single
ADR.

- **Repositories:** interfaces in `Envanex.Application`, implementations in
  `Envanex.Infrastructure`. `Envanex.Domain` never mentions storage.
- **Outbox:** deferred to PR 18. `IDomainEvent` and the event collection on `AggregateRoot` exist,
  but there is no dispatcher and no outbox table. Designing one before a single event type exists
  would mean designing it twice.
- **Migrations:** every schema change gets a migration file committed to the repository. The test
  fixture applies migrations rather than creating the schema from the model, so every test run
  exercises the migration chain.
- **Money is not nullable.** EF Core 10 supports optional complex types, provided the complex type
  has at least one required property
  (https://learn.microsoft.com/ef/core/what-is-new/ef-core-10.0/whatsnew), so ADR 0003's general
  statement that complex types cannot be null does not hold for EF Core 10. The project's
  decision to keep `Money` required is unchanged: an optional amount is still expressed as
  `Money.Zero` or as separate columns. See ADR 0003.
- **Every `Money` property needs an explicit `ComplexProperty` line** in its entity configuration.
  Forgetting it fails silently. See ADR 0003.
- **Persisted numeric fields carry their column's bound in their aggregate.** `Money` and
  `Quantity` get no extra bound tied to a column range; their existing sign and rounding rules
  stay. Each persisted amount, quantity or factor states its maximum as a public constant on its
  aggregate and checks it there, on the value the aggregate receives. Its validator checks the
  same maximum on the raw request value, and a schema test links the constant to the live column.
  PR 8 and PR 9 follow this for every new persisted field.
- **Grid datasource is a hardened surface.** Max page size, sort/group field allowlist, and a
  default `Take` ship with the endpoint in PR 5b, not later. The read DTO is flat, which makes the
  DTO itself the field allowlist.
- **Auth precedes the public demo.** Authentication and authorization land in PR 6a and 6b, before the
  first deploy in PR 7. The scheme mix — cookie for Blazor, token for the REST and SOAP surfaces —
  is decided in that PR's ADR.
- **Warehouse waits for its consumer.** Warehouse has no application layer or endpoints until
  PR 8, where the stock ledger first needs it. Endpoints with no consumer are surface to secure
  and test for no gain.
- **Concurrency tokens travel through the repository.** `RowVersion` is an EF shadow property
  (ADR 0003), so no aggregate exposes it. Update methods take it as a separate argument and
  Infrastructure sets it as the original value; read projections use `EF.Property` to surface it.
  An aggregate that grows a `RowVersion` field is a defect.
- **The UI stays Blazor Server.** A separate SPA was considered and rejected: it would prove
  frontend skill that is already proven elsewhere, add CORS, browser token storage and a second
  build pipeline, and force the JWT into the browser where a cookie-based Blazor session does
  not need it. Blazor also differentiates in the .NET market this project targets.
- **Identity lives in its own DbContext.** ASP.NET Core Identity brings seven entities. Putting
  them in `EnvanexDbContext` would run `AggregateRootConvention` and `MoneyComplexTypeConvention`
  over them, since both are model-finalizing conventions. A separate `EnvanexIdentityDbContext`
  in its own schema with its own migration chain removes the interaction; auth data never shares
  a transaction with business data.
- **Access tokens are short-lived JWTs; refresh tokens are opaque, hashed, rotated and
  reuse-detected.** A long-lived JWT cannot be revoked. Rotation without reuse detection is half
  a solution — the security value is in catching a stolen token.
- **Authorization is policy-based, not role-based at the endpoint.** Endpoints require `CanRead`
  or `CanWrite`; roles map to policies. Adding a role later must not mean touching every
  controller.
- **The authorization model is recorded in ADR 0008:** the fallback policy and its named
  exemptions, the two authentication schemes selected by path, and the read-only demo account.

## Known gaps

Tracked deliberately rather than hidden. Each one names where it closes: a PR, or a chore of its own.

| Gap | Closes in                              |
|---|----------------------------------------|
| **BLOCKER — login rate-limit partition key behind a reverse proxy.** `LoginRateLimitPartition.GetKey` reads `Connection.RemoteIpAddress`, which on Azure App Service is the front end's address for every request; all users collapse into one partition and 5 per 5 minutes becomes global — login stops working for everyone after three sign-ins. Closes by configuring `UseForwardedHeaders` with the real `KnownProxies`/`KnownNetworks` and deleting `LoginRateLimitPartitionTests.GetKey_ShouldIgnoreXForwardedForUntilPr7`. **Must be closed before the first public deploy.** The tripwire test is weaker than it looks: it calls `GetKey` directly, so it only catches a fix that changes `GetKey` itself. A fix applied upstream through `UseForwardedHeaders` leaves it green, so PR 7 must delete it by hand rather than wait for a red build to point at it. | PR 7c — **blocker on the deploy** |
| **BLOCKER — the demo account's lifecycle is not yet fully driven by configuration.** Closed in PR 7a: the demo account is the account carrying the `envanex:demo_account` claim, and an unmarked account at `Demo:Email` is never adopted or deleted; `Demo:Enabled=false` deletes every marked account in one transaction, so both sign-in doors and its refresh tokens refuse it at once, its cookies at their next due request and its circuits at their next check, within `Auth:Session:RevalidationInterval + Auth:Session:ValidationDeadline`; an issued access token stays valid until its expiry, `Jwt:AccessTokenMinutes` after issue. Verified live in PR 7b2: the demo disable ends an open circuit in a real browser, a case of `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline`. Open: `Enabled=true` must set the configured password on an existing account, pending the password decision (OQ-1 of the PR 7a plan). **Must be closed before the demo goes public.** | PR 7b5 — **blocker on the deploy**; 7a and 7b2 closed the parts listed |
| **Session revalidation, a blocker on the deploy until PR 7b2.** Closed in PR 7a and tested end to end on the cookie: `OnValidatePrincipal` checks, on the first request `Auth:Session:RevalidationInterval` after the session's last validation, that the user exists and that its security stamp and role set are unchanged, under `Auth:Session:ValidationDeadline`, failing closed; the cookie expires `Auth:Session:IdleTimeout` after its last renewal and ends `Auth:Session:AbsoluteLifetime` after sign-in; a lockout from failed sign-ins ends no live session, by decision of 2026-10-23 (ADR 0009). A deletion, stamp change, role change or demo disable that is still in the store when the check reads it reaches every cookie request within `RevalidationInterval + ValidationDeadline` (`CookieSessionRevalidationTests`; ADR 0009 states the bound exactly). Implemented in PR 7a and tested there at provider level: the circuit's provider is the one write point for its authentication state and signs the circuit out within the same bound for such a change, on a clock anchored to the session's last validation (`CircuitSessionRevalidationTests`, `CircuitStateWriteTests`). Verified live in PR 7b2, with a real browser on a real circuit: `LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline`, `LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound`, `LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound`, `LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider` and `Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall`. | PR 7b2 — closed; 7a closed the cookie half |
| `MoneyComplexTypeConvention` only inspects complex properties one level deep | when a nested case appears             |
| `ResetAsync` in the test fixture deletes tables in a hand-maintained order. PR 6a handled the auth half with a separate `ResetIdentityAsync`; the business half is unchanged | PR 8, when the ledger makes it fragile |
| Login timing side channel, unknown-email half: `FindByEmailAsync` returns null and no password hash is verified, so an unknown address answers measurably faster than a wrong password. Deliberate in PR 6a (Decision 6); `IdentityServiceTimingOrderTests.ValidateCredentialsAsync_UnknownEmail_ShouldNotCallCheckPasswordAsync` asserts the gap, so closing it means inverting a named test | its own chore, when a dummy-hash cost is judged worth paying |
| Login timing side channel, residual write: a wrong password performs one `AccessFailedAsync` `UPDATE` that a locked-out attempt does not — roughly 1 ms against the ~100 ms of PBKDF2 both pay | its own chore, with the entry above |
| Reuse-detection grace period is zero: a client that retries a refresh after a dropped response has its whole family revoked | when a measurement against a real client gives a number to set |
| No refresh-token pruning job. `auth.RefreshTokens` is append-only and grows without bound. The demo account gathers a row per API sign-in and refresh too, and disabling the demo deletes them all in one statement. With thousands of them SQL Server may lock the whole table until that boot commits, so count them before a disable | **needs an owner** — recorded against PR 18, which sits in the deferred section and will not happen; the active plan ends at PR 10 |
| The 2601/2627 unique-violation path in `RotateAsync` is unreachable by construction and has no test that reaches it. It shares the concurrency failure's branch so that a change to save ordering cannot turn it into an unhandled exception; `IX_RefreshTokens_FamilyId_Live` is kept as a database-level invariant | not scheduled — deliberate |
| Passkeys | not scheduled |
| Warehouse has no application layer or endpoints | PR 8 |
| UnitOfMeasure lookup list is unbounded and unordered. The product list does not use it: its unit filter has a query of its own, ordered and bounded (7b2) | PR 7b3 |
| No index supports datasource sorting on Name, UnitOfMeasureName, ListPriceAmount or IsActive, nor the composite ORDER BY <field>, Code the tiebreaker produces. The product list's own query (7b2) sorts by the same columns, by currency and by reorder point, and its search looks for a text inside Code and Name, which no such index can help. All of these are scans of a table that holds 69 products today | PR 7b3, measured on a volume made for that |
| Names and codes sort and compare by the server's default collation. ç, ı, ö, ş and ü do not stand where a Turkish reader looks for them, and a search takes i and İ for different letters | PR 7b3 |
| The product list reaches 10,020 products: its query skips 10,000 at most, and a page has 20. Above that the pager offers pages that the list does not have, and a click on one shows page 501 (7b2's code review, finding 11) | PR 7b3, on the volume made for the indexes |
| Datasource cannot sort or filter on ListPriceCurrency or ReorderPoint; value converters block translation. Nothing reads through the datasource, and the product list sorts by both through its own query (7b2). To open the two fields, `Quantity` and `Currency` would have to become complex types in the whole model (ADR 0006, Alternatives) | not scheduled — when a client of the datasource needs them (PR 7b3's plan, Decision 8) |
| Datasource allowlist expects PascalCase selectors while JSON responses serialize camelCase; a real grid sending `code` would get 400 on every sort and filter. The product list does not read through this datasource (7b2) | PR 7b3 |
| `DataSourceGuard` can throw on a sort entry with no selector (`sort=[{"desc":true}]`), producing 500 where the guard intends 400 | PR 7b3 |
| Grouped paging stability is untested; the group theory never combines with skip/take | PR 7b3 |
| `DataSourceGuard` has no unit tests; its constructor invariant is unprotected | PR 7b3 |
| `.gitattributes` declares `* text=auto eol=lf` and CLAUDE.md forbids committing CRLF. **Observed state:** the index is LF. At `98b90c5`, `git ls-files --eol` shows 408 files as `i/lf`; the other 30 are binary or contain no line ending (29 `i/none`, 1 `i/-text`). `git grep -l -I -P '\r'` finds no file there, nor at `f62c4e1`, `f6df221`, `2e8497a` or `4f0fa30`. **Remaining gap — enforcement:** `.github/workflows/ci.yml` runs restore, `dotnet format --no-restore --verify-no-changes`, build and test, and no step checks line endings directly. That shows only the absence of a dedicated check; whether the existing enforcement — `.gitattributes` normalization and the format step — stops a CRLF file is not established. The repository's records disagree on whether `dotnet format --verify-no-changes` rejects CRLF: PR 6a recorded that it passes on CRLF files, while `.gitattributes:1-3`, journal 0001 and the 2026-08-30 solution-scaffolding plan record that CRLF makes it fail, and `.editorconfig` sets `end_of_line = lf`. None of these historical claims has been re-verified. Pre-existing and repo-wide; not introduced by PR 6a | its own chore — settle whether the existing enforcement stops CRLF, and add a dedicated CI check if it does not |
| README.md still describes the project as "inventory, purchasing and sales" and lists purchase and sales order state machines, SoapCore and a Windows Service in its stack — all of them in the deferred section above. It reads as an unfinished promise where it should state the scope as a finished boundary | PR 7, when the project first becomes publicly visible |
| Dangling PR triggers in the ADRs: ADR 0006 names PR 17 as the trigger for revisiting the error-mapping table, and ADR 0005 and the **Outbox** line under "Decisions carried forward" both point at PR 18. Both PRs sit in the deferred section and will not happen. The ADRs are historical records and are not being rewritten, so the triggers are recorded here rather than left silently waiting | **needs an owner** — nothing carries either trigger once PR 17 and PR 18 are cut |
| `Envanex.SoapApi` and `Envanex.Worker` are empty shell projects. Their scope was cut, but a reader opening the repository sees two empty projects and reads "did not finish" rather than "chose not to build". They cannot simply be deleted: `ArchitectureTests` pins `Envanex.SoapApi` in the Web project's expected references, so removing them means updating that test. Either resolution is acceptable — delete both and update the architecture test, or state in README that the scaffolding is kept deliberately | PR 7, where the project first becomes publicly visible |
| A locked-out account has no recovery path. Login deliberately refuses to tell a user that their account is locked, which is the right security decision and is recorded in ADR 0007. What is missing is not a more informative error but a safe way for the account owner — through a channel they have already proven they control — to learn what happened and regain access | **needs an owner** |
| The JWT signing key and, since PR 6b, `Demo:Password` exist only in local user-secrets. The first deploy needs both in App Service configuration. `AddEnvanexIdentity` runs `JwtOptionsGuard.ThrowIfInvalid` at startup, and the demo seeder refuses to boot with the demo enabled and no password, so a deploy without either value fails loudly at boot rather than generating one silently — which is intended, and is why this is a deployment step rather than a code gap | PR 7 |
| `TimeProvider` is injected in the auth code but does not reach `Envanex.Domain`. PR 6a deliberately kept it at the auth boundary rather than deciding how domain code reads the clock. The stock ledger is the first domain code that needs a notion of now, and that is where the question gets answered | PR 8 |
| `/api/*` is bearer-only by construction, so a browser holding a session cookie cannot call the REST surface, `/api/products/datasource` included. That is the deliberate price of making CSRF structurally impossible there (ADR 0008). Nothing needs it today: the Radzen grid calls the Application layer from the Blazor circuit. A DevExpress client on the same `DevExtreme.AspNet.Data` protocol would have to hold a bearer token in the browser, the question the cookie scheme was chosen to avoid | not scheduled — reopens on `showcase/devexpress`, which is never merged, so it is recorded rather than answered |
| No 401 carries a `WWW-Authenticate` header, because `OnChallenge` calls `HandleResponse()` to write a ProblemDetails body. A deviation from RFC 7235 for a machine client that discovers the scheme from the header; no client here does | not scheduled — revisit if an external consumer appears |
| The browser access-denied experience is a bare 403 body, not a page: the body is a string literal in an events class, the one place where user-facing markup escapes Razor. Closes with `UseStatusCodePagesWithReExecute("/status/{0}")` re-executing an `/access-denied` component while keeping the 403 | PR 7b4 |
| A printed shelf label can be taller than its roll when the code of the product is nearly all W and M, or close to 50 wide letters, because the code's size goes by the number of its letters and not by their width (`ShelfLabel.razor`). What does not fit goes on to a second label, and in Chrome the margins of the print dialog can cut the price there. Two smaller points of the same review (PR 7b2b, second round) close with it: the print test measures the right end of a barcode as well as reading it from the styles, and a phone's way back counts as a sign that the reader is on the page again | PR 7b4 |
| `AuthorizeRouteView`'s `NotAuthorized` template is unreachable for statically rendered pages, because the endpoint layer answers first. It was untested markup until interactive components made it live. Closed in PR 7b2: the router runs in the circuit, and the template takes a page away when its session ends there, or when its next connection brings a user without the role. `LiveCircuitTests` read both of its texts | PR 7b2 — closed |
| `ReturnUrl` is not honoured: the cookie handler writes `?ReturnUrl=<path>` on its redirect to `/login`, and the login page always redirects to `/` after sign-in. Honouring it needs open-redirect validation and the tests that prove it | its own chore |
| The shared demo account could be locked out by anyone: five wrong passwords locked it for 15 minutes, across any number of client addresses. Its password is public, so lockout protects nothing on it (pending the password decision, OQ-1 of the PR 7a plan). Closed in PR 7a: lockout is off for the marked demo account, and a wrong password on a lockout-disabled account no longer logs EventId 1002 | PR 7a — closed |
| Every host start needs a reachable, migrated identity database, because the roles are seeded at boot. There is no `EnableRetryOnFailure`, so a slow first connection (an auto-paused Azure SQL free-tier database) fails the whole host. The boot-time queries project every mapped column, so a future Identity migration must be applied before the build that expects it boots. With `SampleCatalogue:Enabled` (7b2) the same holds for the tables of the products and their units | PR 7c, with the first deploy |
| The demo account's lifecycle is not safe against two hosts starting at once, whether they create the account, correct it or delete it. The loser fails its boot and the next boot converges; two enabled boots with different `Demo:Email` values can both succeed, and two marked accounts then exist until the next boot. An App Service overlapped restart or slot swap can briefly run two processes even on one instance. Accepted while production is a single instance. The sample catalogue has the same limit (7b2): the second host fails on the unique code, and its next boot finds nothing to add | PR 7c, with the restart model |
| The app's one limiter allows 100 requests a minute for all visitors together, static files included (`Program.cs`). A first visit to the product list makes up to 16 of them, which a browser test holds it to (7b2), so the seventh visitor of a minute would be refused. A message on an open circuit passes no HTTP limiter at all: by the source at v10.0.16 a client can repeat the hub's `ConnectCircuit` on one connection, and while the session's check is due each repeat reads the session once more (DBR-7 of 7a's phase 3 db-review; 7b2's plan) | PR 7c, with the limiter — before the first deploy |
| The integration suite's duration against the 60 s decision line in ADR 0007. **Measured on 2026-10-23 at `56fd6d4`:** three runs of `dotnet test` at the repository root, in Debug, gave `1 m 2 s`, `55 s` and `52 s` on the `Envanex.IntegrationTests.dll` summary line: a median of 55 s, the same metric as the earlier records. The raw output is in the measurement turn of Claude Code session `3e1d4467-7a9c-42b7-b757-526d3617ea84`. **The condition this row set is only partly met:** the SQL Server container's start-up was not separated out. No timestamped Testcontainers log lines were observed in these three runs, so their output gives no start-up time. No change is made while the median is below the line. **Measured again on 2026-12-24 at `45a7def`,** the last commit of PR 7a, in the same way and after that PR's session tests: `1 m 28 s`, `1 m 27 s` and `1 m 26 s`, a median of 87 s. The description of #20 quotes the three. The line is crossed, so the follow-up is due. It comes before PR 8, the next one that adds many database tests; until then no test is dropped or weakened for speed. **Follow-up:** when a `/gate` record shows the integration suite at `1 m` or more, repeat the three-run median. If the median is 60 s or more, measure the container's start-up directly, in a step approved separately. Then decide between fewer `ResetIdentityAsync` calls (the first suspect, weakens nothing), fewer `ConcurrencyIterations`, parallel test collections (which break `DatabaseCollection`'s serialisation), or a higher line (which revises ADR 0007). | before PR 8 — due since PR 7a |
| PR 7's "deploy on merge to `main`" has no recorded method: there is no Dockerfile, `docker-compose.yml` starts only SQL Server, and the tests use Testcontainers | PR 7's research — App Service publish profile, GitHub Actions, or a container |
| The cryptography fix in #16 changed package references only. It recorded that Web's build output and `deps.json` contain neither the `System.Security.Cryptography.Pkcs` nor the `System.Security.Cryptography.Xml` DLL, so both are expected to come from the shared `Microsoft.AspNetCore.App` framework, which the package fix does not change. Which copy actually loads at run time, and whether the cryptography APIs run at all, was not observed. Establish which cryptography assemblies Web actually loads and, if the shared runtime supplies them, verify that the deployed runtime is patched for the advisories #16 addresses | PR 7c — before the first deploy |
| The https-redirect warning on the http profile, the last thing that the Blazor template left behind; its pages went with PR 7b1 (#21) | PR 7c, with HTTPS and the forwarded headers |
| Nothing enforces endpoint policy coverage. The fallback policy is only an authentication floor (ADR 0008), so a mutating endpoint without `CanWrite` admits a signed-in `Viewer` and nothing catches the omission. An endpoint-metadata test should enumerate every `/api/*` endpoint and fail when a mutating endpoint lacks `CanWrite` or a read endpoint lacks `CanRead`, apart from the named exemptions | before PR 8 adds write endpoints |
| No test proves that the REST login and the form login share one rate-limit bucket. Both name the same policy constant and partition key, so it holds by construction, but a page given its own policy with identical limits would pass every current test. Write it as a mixed case: one `POST /api/auth/login`, one form POST, then a third request that expects 429 | before PR 8, with the policy-coverage test and after the 60 s decision |
| Hook tests are not run in CI. `node --test .claude/hooks/tests/*.test.js` runs only locally and through `gate.sh` (the `/gate` skill and the tester). `normalizePath` is pure string logic, so a step on the `ubuntu-latest` CI job can be added without a rewrite | not scheduled — recorded |
| `/pr` does not gate query-only db-reviews. Its precondition 7 requires `db-review` files only when a plan answers **Touches schema?** with yes or a changed path lies under `db/`, `src/Envanex.Infrastructure/Migrations/` or `src/Envanex.Infrastructure/Persistence/`. A phase that adds or changes a production query elsewhere, as PR 7a's phases 1 to 4 do under `Identity/` and `Web/Authentication/`, is reviewed because its plan requires it, and the human checks those verdicts by hand before `/pr` (the PR 7a plan, section DB review) | its own chore — make precondition 7 read a plan's DB review section |
| A refresh-token rotation that races the deletion of its user, as a demo-disable boot overlapping a still-serving process can produce, may fail its save on the child row's foreign key rather than on the parent's concurrency check that `RotateAsync` handles, and answer 500 for that one request. Which of the two EF Core reports is not established. By reading, a sign-in's token insert, a rotation and a logout can also deadlock with that deletion, and a request that SQL Server picks as the victim answers 500. The family is deleted with the user either way, so no access is extended. PR 7a handles the two sign-in doors and token issue for a deletion that has already committed | PR 7c, with the restart model and the retry strategy |
| A demo-disable boot that meets a serving write to the demo account between its read and its write (a wrong password against the public demo email, or a reset of the failed-access count), or that SQL Server picks as the victim of a deadlock with a request on that account, fails as a whole and rolls back every write, so the demo account stays usable until a later boot succeeds; the next boot completes only if no new conflict occurs (the PR 7a plan, section Deletion while serving) | PR 7c — its verification of a successful disable covers it |
| **Residual risks of the agent guards** — the residual record; [`docs/ai-workflow.md`](ai-workflow.md#residual-risks) repeats it with each item's detail, settling command and reopen trigger. (1) Threat model: the guards stop accidental destructive actions by a cooperative agent and are no boundary against code the model writes and runs itself (`dotnet run`, including file-based `dotnet run x.cs`, `dotnet test`, `dotnet build`, `node`, a script), which can call any denied command. (2) The Bash guards are string heuristics: a variable holding `git`, or script indirection, bypasses them; `gate.sh` and the `/mutate` scripts run commands no hook inspects, so what they write is bounded by their reviewed content, not by a hook. (3) coder-bash-guard blocks any command that names `git` as a word. (4) bash-allowlist splits on `\|` without regard to quotes. (5) path-guard does not see Bash writes. (6) Windows path aliasing, UNVERIFIED. (7) A quoted `user-secrets set` value is redacted only up to a `;`, `\|` or `&&`. (8) Agents can edit `.claude/`, including `settings.json`, which path-guard does not cover; `disableBundledSkills` and `disableClaudeAiConnectors` are no authorization boundary. (9) User-level settings sit outside the repository; `Bash(find *)` there allows `find -delete`. (10) Reviewed, not executed: the base-check failure path of `gate.sh`; the `cd` failure of `gate.sh`, `mutate-run.sh` and `mutate-clean.sh`; and the append, read and final-record failures that follow a successful open of the gate record or a mutation log. (11) No allowlist rule for pipes: a tester pipeline's exit status is its last segment's. (12) Runtime tool access outside P2.6's two pairs is not verified. (13) 16 negative live paths of Phase 2 stay UNVERIFIED end to end. (14) Deny forms not covered: other global git options, `git.exe`, a flag after another flag, bare `git rebase`, some `git checkout` and `git branch` forms. (15) git long-option abbreviations, UNVERIFIED. (16) The `*.test.js` allow entry's wildcard crosses `..` (P1.13g2). (17) Matcher case: `git switch -C*` did not deny `git switch -c` (P1.13a). (18) Path-guard alias classes (8.3 names, junctions and links, drive-relative paths, case folding), UNVERIFIED. (19) Hook timeouts and regex cost, UNVERIFIED. (20) Redaction is pattern-based. (21) Open non-blocking review findings F2, F3, N1, N2, N4 and DBR-1; F4–F6, DBR-2 and R3-6 to R3-8 stay as their review files record. (22) `disable-model-invocation: true` is an unproven enforcement boundary in this environment: in P3.4 attempt M1.1 a human request naming `/mutate` arrived as pasted text rather than as a slash command, and a model-made Skill tool call to `/mutate` then succeeded while `.claude/skills/mutate/SKILL.md` sets the flag; this does not establish autonomous invocation without a human request, whether the runtime should have refused the call (that is, whether the observed behavior is a runtime bug or the intended semantics of the flag), or the same behavior for `/commit` and `/pr`; `/pr`'s `allowed-tools` include `Bash(git push *)` and `Bash(gh pr *)`, a potential implication only, not evidence of any automatic push or PR, and `/pr`'s existing merge protections are unchanged; any verification is UNVERIFIED and unscheduled, uses only a harmless test skill, and distinguishes a human request that names the skill from one that does not | not scheduled — recorded |

## How the work is run

Each PR follows one of two lanes, and the human drives every transition — agents stop and wait.

```
feature lane    researcher → planner → plan-reviewer → coder (one phase at a time)
                → code-reviewer → db-reviewer (if schema changed) → tester
light lane      short plan file → coder (one phase at a time) → code-reviewer → tester
before PR end   explainer → human writes the ADR
PR end          whole-branch code-reviewer → /security-review → tester → /gate → /pr
```

In both lanes the human commits every review file before the tester runs, and every evidence,
journal and ADR commit lands before the PR end. `/security-review` is skipped only when every
changed file is under `docs/` or `thoughts/`, and `/pr` refuses a verdict file that is not bound
to the current `HEAD`. [`docs/ai-workflow.md`](ai-workflow.md) explains each step.

Rules that were learned the hard way and are not negotiable:

- **Commit immediately after each phase completes**, before review. A phase was lost once by not
  doing this.
- **Verdicts are terminal.** When a reviewer returns one, the turn ends. The human routes the next
  step.
- **Reviewers have no shell.** Any claim about whether code compiles, what an API accepts, or what
  git history contains is a guess until a command proves it. Six such claims turned out to be wrong
  during PRs 1–4. Use `/gate`: its script writes the raw output to
  `TestResults/<branch-slug>/gates.txt` and prints a summary computed from that file, never
  composed by the model.
- **Settle disputes by experiment.** When the implementing agent and the reviewing agent disagree
  about a technical necessity, change the code and run the tests. This is how the parameterless
  constructor on `Money` was removed — it was reported as required and was not.
- **The human writes every ADR.** Agents may create the empty file. `docs/journal/` is the
  agent-written study material that feeds it; the reasoning has to be the human's own.
- **Read raw command output, not the agent's summary of it.** The main agent routinely
  summarises `git diff` and test output instead of showing it. For anything longer than a few
  lines, have it write the output to a file and read the file.
- **An unverified claim is not a finding.** Reviewers have no shell; several of their assertions
  turned out to be wrong — `FixedWindowRateLimiter` does supply `RetryAfter` metadata, and a
  closed known gap was reported as still open. Prove it before acting on it.
- **A test that passes is not a test that protects.** Two tests in PR 5b asserted things that
  stayed green when the behaviour they claimed to guard was removed. When a test exists to
  prevent a regression, delete the code it guards and watch it go red.

Agent models and effort tiers: see [`docs/ai-workflow.md`](ai-workflow.md#roles-and-tiers).
