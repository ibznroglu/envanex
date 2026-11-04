# Research: PR 7 security architecture (topic 2 of 3)

## Question

Roadmap PR 7 (docs/roadmap.md:62, :68-78) is the first public deploy. This file covers topic 2 of 3,
security architecture: questions S1 to S5 (sessions, revocation, lockout, key ring), D1 to D3 (the
demo account), L1 to L3 (client address, global limiter, 429), E1 and E2 (error pipeline, transient
database errors) and H1 (CSP and headers). Topic 1 is cited, not repeated. Where a fact feeds topic 3
it is reported and the topic is named. No option is chosen. No price is stated. No code is proposed.

**Evidence conventions.**

- `path:line` = committed file at HEAD 85379e9 (branch chore/pr7-research; the branch adds research
  files only). The researcher has no shell: no test, build or command was run for this file.
- `Provider :N` = src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs:N.
  A bare `:N` continues the file last named in the passage; in pipeline discussions (S1, L1 to L3, E1,
  H1) it means src/Envanex.Web/Program.cs.
- `T1:N` = line N of thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md. `C-n` = section n
  of thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy-corrections.md, which prevails.
- `[Mn]` = a Microsoft Learn page; each URL is in the Learn source list under "## Relevant files".
  The tools show no "Last updated" date, so none is marked.
- ADVISOR = provided by the human's advisor, recorded as provided, not verified by the researcher.
- UNVERIFIED = not established here; each one says what would settle it.
- "By reading" = deduced from committed code and the cited sources, not observed at run time.

## Constraints received

Decided by the human. Treat these as constraints, not questions:
1. (2026-10-23) Lockout triggered by failed sign-ins does not end existing sessions; the requirement that it must is revised. The design records how lockout differs from administrative disable, deletion and revoking open sessions. Management features that PR 7 does not have are not built now. The formal record, the human's ADR and the change to docs/roadmap.md:175, is made in the session PR. Identity has no separate "disabled" concept and an administrative lock usually uses LockoutEnd, so the design names which one it means. This is a security and usability trade-off, and the test expectations follow it. Reason, for context: lockout is triggered by unauthenticated failed attempts, so if it ended live sessions, anyone who knows a user's email could sign that user out about every 15 minutes, with no protective value, since the attacker holds no session.
2. (2026-10-23) The global rate limiter is in PR 7's research, and its fix scope follows the research.
3. (2026-10-23) ProblemDetails behaviour for API exceptions and for bodiless 4xx responses is an acceptance criterion of the error-handling phase.
4. (2026-10-23) Every operation uses the circuit's current authentication state; a principal is never read once and kept. The CanRead check, and losing access after revalidation, are preserved. This does not mean a database check of the user on every operation: the chosen revalidation interval is the latency bound, and the record says so explicitly.
5. (2026-11-03) CSP is evaluated in this research; its scope and acceptance criteria are decided with the results.
6. (2026-11-03) Hosting is not decided. Two candidates are kept: (a) App Service B1 on Linux with Azure SQL Basic (DTU model, no auto-pause); (b) App Service F1 with the Azure SQL free offer (serverless, pausing). Where an answer depends on the candidate, or on Linux versus Windows, answer per case. No paid resource is created; every paid resource is the human's decision.
7. Recorded decisions: the UI stays Blazor Server (docs/roadmap.md:149-152); Envanex.Web is the single host (CLAUDE.md:55-56); authorization is policy-based with CanRead and CanWrite (docs/roadmap.md:161-165); ADR 0008's fallback policy, two authentication schemes selected by path, and read-only demo account stand.

Agreed framework. Inputs to this research, settled only after it; report any fact that contradicts one:
- An access token stays valid for the rest of its configured lifetime (Jwt:AccessTokenMinutes, 15 today; src/Envanex.Web/appsettings.json:19). Stopping new refresh tokens is not revoking the current access token; the two are written separately.
- Four revocation behaviours are defined separately for the cookie, the circuit and the refresh token: administrative disable, deletion, sign-out everywhere and demo disable. PR 7 implements and tests demo disable and tests deletion; administrative disable and sign-out everywhere arrive with the feature that first triggers them.
- Tests choose the validator. The deciding tests are a security-stamp change, a role removal, a deletion and a demo disable, each for the cookie and for the circuit, within the revalidation interval.
- The demo disable method is open. Compare the options on: which account is the demo account, a wrong Demo:Email, re-creation, role protection and seeding races. The rule that an account holding any role other than Viewer is not touched (src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs:72-83) is kept; under a deletion method, a wrong Demo:Email must not be able to delete another account.
- Lockout is turned off for the demo account (docs/roadmap.md:204).
- For the demo's seeding race, idempotent convergence is proposed; the precedent is the role seeder's two-host race test. Whether to address or accept the race depends on the restart model (topic 1, H9).
- A 429 is handled by request class: API; page and form; framework, hub and asset. The status code and Retry-After are kept. The login card's 429 state belongs to the login card (topic 3).
- Per-client partitioning of the global limiter is designed together with the login partition; both rest on a trusted client address.
- Observation on the real host uses logs; no new public diagnostic endpoint is added.
- Every surface PR 7 adds or changes gets its own authorization test. PR 7 adds no /api endpoint; a platform health endpoint, if any, is a named exemption with its own behaviour test.
- Out of PR 7: honouring ReturnUrl (its own chore) and WWW-Authenticate (not planned). The endpoint policy-coverage test and the shared-bucket test stay before PR 8 (docs/roadmap.md:211-212).

Provided by the advisor, who read the framework source at tag v10.0.0 (https://github.com/dotnet/aspnetcore/tree/v10.0.0). Your tools cannot read it:
- src/Components/Server/src/Circuits/RevalidatingServerAuthenticationStateProvider.cs: RevalidationLoop (lines 59-100) passes its own token to ValidateAuthenticationStateAsync (line 73); the token comes from the source created at lines 41-42. Inside the loop only a TaskCanceledException is handled: for the loop's own token the loop ends, otherwise it is rethrown (lines 75-85). Any other exception reaches the outer catch (lines 95-99), which logs the error and calls ForceSignOut, and that circuit's revalidation ends.
- src/Identity/Core/src/SecurityStampValidator.cs: both constructors take a SignInManager<TUser> (lines 27 and 44). ValidateAsync (lines 136-163) validates only when the time since the ticket's IssuedUtc exceeds ValidationInterval, whose default is 30 minutes (src/Identity/Core/src/SecurityStampValidatorOptions.cs line 17). It calls SignInManager.ValidateSecurityStampAsync (src/Identity/Core/src/SignInManager.cs lines 333-352), which loads the user and compares the security stamp (lines 378-381); no lockout check is made on this path. On success, SecurityStampVerified (lines 92-119) builds a new principal through SignInManager.CreateUserPrincipalAsync, replaces the principal and sets ShouldRenew; on failure it rejects the principal and signs out (lines 157-160). ValidateAsync catches no exception.

Stale or unsupported records. Where they conflict with the blocks above, they are stale; do not treat them as constraints:
- docs/roadmap.md:175 makes "lockout honoured on live sessions" part of the cookie blocker's closing condition, and docs/adr/0008-policy-based-authorization-two-authentication-schemes-and-the-demo-account.md:197-199 asks for "effective lockout/deletion handling for live sessions". Superseded by decision 1 for lockout; deletion handling stands.
- docs/roadmap.md:173's closing condition, configuring UseForwardedHeaders "with the real KnownProxies/KnownNetworks", cannot be met as worded on App Service (topic 1, H10a); the trust model is question L1.
- docs/roadmap.md:173 and docs/adr/0007-jwt-access-tokens-and-rotated-refresh-tokens.md:267 say login stops for everyone "after three sign-ins". The code allows 5 login POSTs per 300 seconds per partition (src/Envanex.Web/Program.cs:111-139, src/Envanex.Web/appsettings.json:9-13).
- docs/roadmap.md:139-141 names "the REST and SOAP surfaces"; SOAP is cut (docs/roadmap.md:10-14).
Recording these corrections is planned work outside this research.

**Facts found that bear on the blocks above** (reported, not resolved; detail in the sections named).

- Framework, "observation uses logs": .NET 10 suppresses the exception middleware's diagnostics for
  an exception an `IExceptionHandler` reports as handled [M32], so a handled API exception logs
  nothing unless the handler does (E1). The committed log floor `Microsoft.AspNetCore: Warning`
  (appsettings.json:29-32) also covers Data Protection and forwarded-headers categories, which
  topic 1 expects to read on the host (S5, L1).
- Framework, "no new public diagnostic endpoint": a CSP `report-uri`/`report-to` target would be one
  (H1).
- Framework, "PR 7 adds no /api endpoint": a catch-all `/api` fallback endpoint is therefore ruled
  out as an E1 mechanism (E1).
- Framework, "lockout is turned off for the demo account": this rules out LockoutEnd as the plain
  demo disable method, as the brief says (D1); what it does to `AccessFailedAsync` and to
  IdentityService.cs:82 is open (S4).
- Decision 4, "the interval is the latency bound": the bound holds only under two conditions found
  here. The pair (interval, cookie lifetime) must keep a sliding re-issue from resetting the
  validator's clock (S1), and tolerance of transient errors lengthens the bound (S2).
- Advisor block, SecurityStampValidator: the failure branch "signs out", but which scheme is not
  stated, and this host has no `Identity.Application` scheme [M12] (S1).
- Corrections C2.3: the advisor block now answers its open point (line 73 passes the loop's own
  token); a different point C2.3 assumed stays open: :60 sits in an `async` method (S2).
- C2.2 left open whether EF wraps the exception: Learn states that under the default, non-retrying
  strategy errors EF classes as transient are wrapped in an additional exception [M43] (S2, E2).
- Topic 1's page-load list (T1:630-634) omits a seventh request: ReconnectModal.razor:1 loads
  `Components/Layout/ReconnectModal.razor.js` on every page (L2, H1).

## Relevant files

Layer in brackets. Web = Envanex.Web, Infra = Envanex.Infrastructure, App = Envanex.Application.

- src/Envanex.Web/Program.cs [Web] — pipeline order (:150-213), limiter (:72-140), seeding (:215-217).
- src/Envanex.Web/Extensions/JwtAuthenticationExtensions.cs [Web] — selector (:53-65), cookie (:66-81).
- src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs [Web] — cookie events (:49-52),
  `ForbiddenHtml` (:28-39), bearer ProblemDetails (:81-112).
- src/Envanex.Web/Authentication/EnvanexAuthenticationSchemes.cs:13, :18 [Web] — scheme names
  `Envanex` and `Envanex.Cookie`.
- src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs [Web] — circuit
  revalidation (:35, :37-80).
- src/Envanex.Web/Authentication/CookieSignInService.cs [Web] — sign-in and sign-out (:48-93).
- src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs [Infra] — `AddIdentityCore`
  (:36-57), lockout (:52-54), return type `IServiceCollection` (:15, :63).
- src/Envanex.Infrastructure/Identity/IdentityService.cs [Infra] — both sign-in doors (:38-99).
- src/Envanex.Infrastructure/Identity/RefreshTokenService.cs [Infra] — `RotateAsync` (:70-195),
  `RevokeFamilyAsync` (:197-224), retry loop (:238-280), `IsLostRotationRace` (:321-323).
- src/Envanex.Application/Abstractions/Authentication/IRefreshTokenService.cs:12-16 [App] — per-user
  revocation is declared out of this surface.
- src/Envanex.Application/Authentication/Commands/LoginCommandHandler.cs:39-56 [App] — credential
  check, then `IssueAsync`, as separate steps.
- src/Envanex.Infrastructure/Identity/RefreshToken.cs [Infra], RefreshTokenRevocationReason.cs:7-12,
  Configurations/RefreshTokenConfiguration.cs:50-58, Migrations/Identity/20260918191955_AddRefreshTokens.cs:42.
- src/Envanex.Infrastructure/Identity/DemoAccountSeeder.cs, IdentityRoleSeeder.cs, DemoAccountOptions.cs,
  EnvanexUser.cs:11, EnvanexIdentityDbContext.cs, JwtAccessTokenIssuer.cs:41-48 [Infra];
  src/Envanex.Web/Extensions/IdentitySeedingExtensions.cs [Web].
- src/Envanex.Infrastructure/DependencyInjection.cs:31-35, Identity/IdentityDbContextOptionsExtensions.cs:6-8, :21-25,
  Persistence/UnitOfWork.cs:17-31 [Infra] — database options, no retry.
- src/Envanex.Web/RateLimiting/LoginRateLimitPartition.cs, Middleware/SecurityHeadersMiddleware.cs,
  Extensions/ResultExtensions.cs:176-210, Extensions/TurkishErrorMessages.cs [Web].
- src/Envanex.Web/Components/: App.razor:7-20, Routes.razor, Pages/Login.razor, Pages/Error.razor,
  Pages/NotFound.razor, Pages/SignOut.razor, Layout/ReconnectModal.razor(.js), Layout/NavMenu.razor:11 [Web].
- src/Envanex.Web/appsettings.json:5-14, :15-22, :23-27, :28-33 [Web].
- tests/Envanex.IntegrationTests/: Blazor/SecurityStampRevalidationTests.cs:40-64,
  Blazor/CookieSchemeOptionsTests.cs:63-74, Blazor/CookieAuthPipelineTests.cs:28-52,
  Identity/DemoAccountSeederTests.cs, Identity/IdentityRoleSeederTests.cs:57-88,
  Api/LoginRateLimitPartitionTests.cs:33-56, Api/LoginRateLimiterTests.cs:105-136,
  Api/RateLimiterTests.cs:44-99, Api/AnonymousExemptionTests.cs:159-213, Api/AuthPipelineTests.cs:131-159,
  Api/ProductsApiTests.cs:122-140, Persistence/RefreshTokenSchemaTests.cs:157,
  Fixtures/EnvanexWebApplicationFactory.cs:27-37, Fixtures/RateLimitedWebApplicationFactory.cs,
  Fixtures/IdentitySeeder.cs:143-153.
- docs/roadmap.md:173-175, :201-206, :211-212; docs/adr/0008-…:126-136, :156, :183-216; docs/adr/0006-rest-error-mapping.md:60-63.
- thoughts/shared/debug/2026-09-20_pr6b-blazor-auth-spikes.md — observed headers and re-execution rules.

**Learn sources** (retrieved 2026-11-05; "excerpt" = only search excerpts or matched passages read).

- M1 https://learn.microsoft.com/aspnet/core/blazor/security/?view=aspnetcore-10.0 (section "Authentication state management at sign out")
- M2 https://learn.microsoft.com/aspnet/core/blazor/security/content-security-policy?view=aspnetcore-10.0
- M3 https://learn.microsoft.com/aspnet/core/blazor/security/interactive-server-side-rendering?view=aspnetcore-10.0
- M4 https://learn.microsoft.com/aspnet/core/blazor/fundamentals/handle-errors?view=aspnetcore-10.0 (excerpt)
- M5 https://learn.microsoft.com/aspnet/core/blazor/state-management/server?view=aspnetcore-10.0 (excerpt)
- M6 https://learn.microsoft.com/aspnet/core/blazor/fundamentals/navigation?view=aspnetcore-10.0 (excerpt)
- M7 https://learn.microsoft.com/aspnet/core/blazor/state-management/prerendered-state-persistence?view=aspnetcore-10.0 (excerpt)
- M8 https://learn.microsoft.com/aspnet/core/blazor/fundamentals/signalr?view=aspnetcore-10.0 (excerpt)
- M9 https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0
- M10 https://learn.microsoft.com/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0
- M11 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.securitystampvalidatoroptions?view=aspnetcore-10.0
- M12 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.signinmanager-1.authenticationscheme?view=aspnetcore-10.0
- M13 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.identitybuilderextensions.addsigninmanager?view=aspnetcore-10.0
- M14 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.signinmanager-1.-ctor?view=aspnetcore-10.0
- M15 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.signinmanager-1.validatesecuritystampasync?view=aspnetcore-10.0
- M16 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.setlockoutenabledasync?view=aspnetcore-10.0
- M17 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.setlockoutenddateasync?view=aspnetcore-10.0
- M18 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.updatesecuritystampasync?view=aspnetcore-10.0
- M19 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.removefromroleasync?view=aspnetcore-10.0
- M20 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.islockedoutasync?view=aspnetcore-10.0
- M21 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.cookies.cookieauthenticationoptions.expiretimespan?view=aspnetcore-10.0
- M22 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.cookies.cookieauthenticationoptions.slidingexpiration?view=aspnetcore-10.0
- M23 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authentication.cookies.cookieauthenticationoptions.-ctor?view=aspnetcore-10.0
- M24 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.components.server.revalidatingserverauthenticationstateprovider?view=aspnetcore-10.0
- M25 https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings?view=aspnetcore-10.0
- M26 https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-storage-providers?view=aspnetcore-10.0
- M27 https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-encryption-at-rest?view=aspnetcore-10.0
- M28 https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0 (excerpt)
- M29 https://learn.microsoft.com/aspnet/core/performance/rate-limit?view=aspnetcore-10.0
- M30 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.builder.ratelimiterendpointconventionbuilderextensions.disableratelimiting?view=aspnetcore-10.0
- M31 https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.staticassets.staticassetsendpointconventionbuilder?view=aspnetcore-10.0
- M32 https://learn.microsoft.com/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0 (the .NET 10 moniker's sections)
- M33 https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0
- M34 https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency
- M35 https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.infrastructure.sqlserverdbcontextoptionsbuilder.enableretryonfailure?view=efcore-10.0
- M36 https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.storage.retrylimitexceededexception?view=efcore-10.0
- M37 https://learn.microsoft.com/dotnet/api/microsoft.entityframeworkcore.sqlserverretryingexecutionstrategy?view=efcore-10.0
- M38 https://learn.microsoft.com/sql/connect/ado-net/configurable-retry-logic?view=sql-server-ver17
- M39 https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0 (excerpt)
- M40 https://learn.microsoft.com/azure/app-service/configure-language-dotnetcore
- M41 https://learn.microsoft.com/azure/security/develop/threat-modeling-tool-configuration-management (excerpt)
- M42 https://learn.microsoft.com/aspnet/core/blazor/host-and-deploy/server/memory-management?view=aspnetcore-10.0 (excerpt)
- M43 https://learn.microsoft.com/ef/core/what-is-new/ef-core-6.0/breaking-changes#low-impact-changes (excerpt)

## Current behavior

### S1. Cookie revalidation

**Where the host stands (verified).** `AddIdentityCore`, with the reason stated in the comment:
IdentityInfrastructureExtensions.cs:36-39. `CookieSignInService` is hand-rolled because of it:
CookieSignInService.cs:15-16. Grep of src and tests for `SignInManager`, `SecurityStampValidator`,
`OnValidatePrincipal` and `ExpireTimeSpan` finds only those two comments and a doc comment at
IIdentityService.cs:7. The cookie's only event is `OnRedirectToAccessDenied`
(EnvanexAuthenticationEvents.cs:49-52).

**Which requests would reach a validator (by reading).** `UseAuthentication` (:186) runs for
everything the limiter passes (:169), and the selector forwards every path outside the `/api`
segment to the cookie (JwtAuthenticationExtensions.cs:61-64). So a browser holding a cookie reaches
the validator on pages, `/login`, `/not-found`, `/Error`, static assets (mapped at :193, after the
middleware) and `/_blazor`. `/api/*` never does. Requests re-executed by the exception handler
(:152) or the status-code pages (:171) pass :186 again.

**The two ways, compared.**

| | A. Identity `SecurityStampValidator` | B. Custom `OnValidatePrincipal` reusing the stamp comparison and the claims factory |
|---|---|---|
| Existence | Yes: loads the user (ADVISOR) | Yes, if it reuses the comparison: `GetUserAsync` null is `false` (Provider :65-69) |
| Stamp | Yes (ADVISOR); `ValidateSecurityStampAsync` returns the user only on a match [M15] | Yes (Provider :76-79) |
| Roles | Refreshed, not compared: on success a new principal comes from `CreateUserPrincipalAsync` and replaces the old one (ADVISOR), so a role removal reaches the cookie at the next validation with the user still signed in | Only if written: the factory at CookieSignInService.cs:78 plus `context.ReplacePrincipal` and `ShouldRenew` [M10]. The factory writes role claims and the stamp claim (CookieSignInService.cs:76-77) |
| Lockout | Not checked (ADVISOR), which matches decision 1 | Not checked unless written; writing it would contradict decision 1 for failed sign-in lockout |
| Interval | Built in: time since `IssuedUtc` over `ValidationInterval`, default 30 min (ADVISOR; [M11]) | Hand-written. Learn's sample runs on every request and warns of "a large performance penalty" [M10] |
| On failure | Rejects the principal and signs out (ADVISOR). **Scheme risk below** | `RejectPrincipal` plus `SignOutAsync` naming `Envanex.Cookie` [M10] |
| Database cost, on each cookie's due request | User load, stamp compare, then the factory's reads on success. Statement count UNVERIFIED (EF command logging; `CountingUserManager` exists in Fixtures) | The same reads, if roles are refreshed; fewer if not. UNVERIFIED likewise |
| Not due | No database access (ADVISOR) | None, if the interval check is written |
| Database throws | `ValidateAsync` catches nothing (ADVISOR): see below | The author decides: named transient errors can be caught and given a policy |
| Test clock | `SecurityStampValidatorOptions.TimeProvider`, "for testing purposes" [M11] | `TimeProvider` is already injectable: IdentityInfrastructureExtensions.cs:33-34 |
| Host changes | Register `SignInManager<EnvanexUser>` and wire the event. `AddSignInManager` is an `IdentityBuilder` extension in `Microsoft.AspNetCore.Identity.dll` [M13], which Infrastructure cannot reference (:36-38). `AddEnvanexIdentity` returns `IServiceCollection` (:15, :63), so Web holds no `IdentityBuilder` today | One class in Web, plus the event wiring. Nothing new registered |
| Reuse by the circuit (S2) | Not directly: the circuit keeps its own comparison | One comparison can serve both, which keeps their decisions equal |

Layers: both stay in Web, with the identity store in Infrastructure as today. Neither crosses a
boundary. Option A does change what CookieSignInService.cs:15-16 and
IdentityInfrastructureExtensions.cs:36-38 say, and those comments would go stale.

**Option A, unresolved points.**

- *Scheme.* `SignInManager.AuthenticationScheme` defaults to `IdentityConstants.ApplicationScheme`
  and has a setter [M12]. This host registers `Envanex`, `Envanex.Cookie` and the bearer scheme only.
  The advisor block says the failure branch "signs out" (lines 157-160) but not which scheme. If it
  names an unregistered scheme, what happens on the rejection path is UNVERIFIED. It may throw on
  exactly the path the deciding tests exercise. Settled by reading `SignInManager.SignOutAsync` at the
  tag, or by the stamp-change deciding test asserting a 302 and a cleared cookie.
- *Registration.* The constructor needs `IHttpContextAccessor`, `IAuthenticationSchemeProvider` and
  `IUserConfirmation<TUser>` among others [M14]. Which of these `AddSignInManager` or `AddIdentityCore`
  registers, and whether `AddSignInManager` registers `ISecurityStampValidator`, is not on the API
  page: UNVERIFIED (settled by reading the extension at the tag, or by resolving the services in a
  test). M9 describes the validator as registered "with the main application cookie" by "the default
  implementation of Identity"; this host's cookie is its own, so the hook is manual either way.

**When the database call throws (by reading; run-time outcome UNVERIFIED).** Under option A, or
option B without a catch, the exception leaves `OnValidatePrincipal`. Whether the cookie handler or
the authentication base class catches it is not in the advisor block. The following assumes neither
does; a test with a failing identity store settles it.

1. The exception leaves `UseAuthentication` (:186), passes the status-code pages (they handle
   statuses, not exceptions) and reaches `UseExceptionHandler("/Error", createScopeForErrors: true)`
   (:152) outside Development.
2. The handler re-executes `/Error`. That pass goes through :186 again with the same cookie. The
   validation is still due, because the ticket did not change, so it calls the database again.
3. If that also throws: "If the alternate pipeline throws an exception of its own, exception handling
   middleware rethrows the original exception" [M32], and the server sends "a 500 - Internal Server
   Error response without a response body" if headers were not sent [M32].

So during a database outage, a signed-in browser whose validation is due gets a bare 500 on every
non-`/api` request, including `/login`, `/Error` and static assets, and it cannot reach the error
page. The page does not protect itself, because `[AllowAnonymous]` (Error.razor:4) skips
authorization, not authentication.

| Candidate | When this arises |
|---|---|
| (a) B1 + Basic | Reconfiguration faults, mostly under 60 s (C3.4); throttling 40501; worker limit 10928 at 30 workers (C3.1, C3.4). No pause (C3.2) |
| (b) F1 + free offer | As above, plus the resume after pause: first connection fails with 40613, resume about a minute (T1:197-198). With the fixed 15-minute delay (T1:194), a returning user's first request after a pause is the typical due request. The attempt itself triggers the resume, so a later retry can succeed. After exhaustion under AutoPause the database stays inaccessible until the next month (T1:199), and the failure then lasts for every due cookie |

E2's retry options change this path: with a retrying strategy on the identity context the failure
surfaces only after the retry budget, and a resume inside the budget is invisible to the user.

**Failure policies open to option B** (option A has only the first, unless it is subclassed; the
`SignInManager` method is virtual [M15]):

- Propagate: the bare 500 above.
- Fail closed: reject on error. The user is signed out by an outage and must sign in again; on the
  free offer that sign-in hits the same database.
- Fail open for a bounded time: keep the principal, do not renew, try on the next request. This
  extends decision 4's bound by the tolerance, as in S2.

**Cookie lifetime.**

- Today no `ExpireTimeSpan` is set (JwtAuthenticationExtensions.cs:66-81). The repository states the
  default as 14 days (docs/roadmap.md:175, ADR 0008:185). None of the Learn pages read states the
  figure ([M21], [M23], [M10]): UNVERIFIED there; settled by reading
  `IOptionsMonitor<CookieAuthenticationOptions>` in a test, the pattern at
  CookieSchemeOptionsTests.cs:63-74.
- `ExpireTimeSpan` controls the ticket's validity, stored in the protected ticket, so an expired
  cookie is ignored even if the browser sends it [M21].
- `SlidingExpiration = true` (JwtAuthenticationExtensions.cs:70) re-issues the cookie on a request
  "more than halfway through the expiration window" [M22].
- `SignInAsync` passes no `AuthenticationProperties` (CookieSignInService.cs:80), so `IsPersistent`
  is unset and the browser cookie is session-based [M10]; closing the browser deletes it. Ticket and
  browser lifetimes are separate.
- An absolute limit is `ExpiresUtc` at sign-in, which "ignores any sliding expiration settings" [M10].

**Constraint on the pair (interval, lifetime), by reading.** The validator measures from `IssuedUtc`
(ADVISOR). If a sliding re-issue resets `IssuedUtc`, and `ExpireTimeSpan / 2` is shorter than the
interval, a user active more often than the interval is re-issued before validation falls due and
is never validated, which breaks decision 4's bound. Whether a re-issue resets `IssuedUtc` is
UNVERIFIED (a test with a fake clock settles it). Option A's success path also sets `ShouldRenew`
(ADVISOR), so each validation extends the ticket; whether that holds with `SlidingExpiration = false`
is UNVERIFIED, and it decides whether a sliding-off design has an absolute cap at all.

### S2. Circuit revalidation

No circuit exists today: no `@rendermode` in src (grep; Program.cs:23 and :196 only register it).
Everything below applies from the first interactive component (topic 3).

**How a role removal reaches a live circuit today: it does not.** The comparison is existence and
stamp (Provider :65-79). The principal is never rebuilt: `true` leaves the state as it was. Learn's
`RemoveFromRoleAsync` page mentions no stamp [M19]; M9 says the `ClaimsPrincipal` "should be
regenerated when joining a role" and leaves the stamp to the app's call. src has no role-change code
(grep for `RemoveFromRole`: no hits). So after a role removal a connected circuit keeps the old role
claims until it ends, unless something rotates the stamp. Whether `RemoveFromRoleAsync` rotates the
stamp itself is UNVERIFIED; the deciding test settles it. Without rotation, the role-removal deciding
test fails against today's provider, and decision 4 is not met for that case.

**Options for making the circuit's decision match the cookie's.**

| Option | What it does | Trade-offs |
|---|---|---|
| Compare the role set in the provider, return `false` on a difference | The circuit flips to anonymous | Stricter than option A's cookie, which keeps the user signed in with fewer roles. The user sees the `NotAuthorized` template (Routes.razor:14-20) until a full navigation, which then rebuilds from the cookie [M1]. The cookie must already reflect the change, or the old roles return |
| Rebuild the principal and call `SetAuthenticationState` (inherited, [M24]) | In-place update, same outcome as option A's cookie | Matches "current authentication state". Whether a state change inside `ValidateAuthenticationStateAsync` cancels the running loop's own token is UNVERIFIED (see the cancellation note below) |
| Rotate the stamp whenever roles change | The existing comparison then catches it | A policy, not a mechanism: no role-change code exists, and a later feature can forget it. The deciding test would have to rotate explicitly, so it would not prove `RemoveFromRoleAsync` alone is covered |
| One shared verdict service used by the cookie event and the provider | One comparison, two callers | Only available with S1 option B, or with a wrapper around option A's check. Keeps "same decision" structural |

Timing. Learn: "To catch the next interval tick of the RevalidatingServerAuthenticationStateProvider,
set the SecurityStampValidatorOptions.ValidationInterval to a period just inside the value set for"
`RevalidationInterval` [M1]. The two clocks are independent: the circuit's runs from circuit start,
the cookie's from `IssuedUtc`. `false` "doesn't affect the underlying authentication cookie", and the
next full navigation "recreates the principal from the cookie" [M1], so until the cookie's own
validation fires, a flipped circuit can be restored on navigation. Each tab has its own circuit and
sees the change at its own tick [M1].

**Transient database errors during revalidation.**

Today an exception ends in `ForceSignOut`, and that circuit's revalidation ends (ADVISOR; C2.2). The
user keeps the cookie, so a full navigation restores the session [M1] unless the cookie's validation
fails too. Learn documents only the `false` path; whether `false` also ends the loop is not in the
advisor block: UNVERIFIED.

| Option | Behaviour | Effect on decision 4's bound |
|---|---|---|
| Keep signing the circuit out | An outage signs out every circuit whose tick falls inside it | Bound unchanged; access is lost early, never late |
| Tolerate named transient errors, retrying inside the validate call for up to T | The tick completes late with a real answer | Bound becomes interval + T |
| Tolerate by returning `true` and waiting for the next tick | The failed tick counts as no check | Bound becomes interval + (n × interval) for n tolerated ticks. n = 1 doubles it. The bound must then be written as a count of ticks |
| Retry below the provider (E2's EF strategy on the identity context) | The provider sees success if the resume fits the budget; otherwise it throws as today | Bound becomes interval + retry budget; the budget is set in Infrastructure, away from the provider |

Naming the errors: 40613, 40501, 10928 and others (C3.4) arrive as `SqlException` at the driver. Under
EF's default strategy errors classed as transient are "wrapped in an addition exception instance"
[M43], and under a retrying strategy exhaustion raises `RetryLimitExceededException` [M36]. So a
filter on `SqlException` alone can miss both; it has to read inner exceptions. Whether 40613 is in
EF's list remains UNVERIFIED (T1:340). Topic 1 arithmetic for candidate (b): a lone circuit with no
other traffic can find the database paused at its next tick (C2.4), so on that candidate this is an
expected case. On candidate (a) only the unreachable case arises (C2.4).

**Cancellation between `Task.Delay` and :60, from the code.**

- Advisor: the loop passes its own token (line 73), from the source at lines 41-42. That answers
  C2.3's open point. The token arrives at Provider :39 and reaches :55 through :43.
- If it is cancelled during `Task.Delay`, the delay raises `TaskCanceledException` and the loop ends
  quietly (lines 75-85, ADVISOR).
- If it is cancelled after the delay completes and before :60, then :60 throws
  `OperationCanceledException` (C2.3). :55 is an `async` method, so the exception does not leave
  synchronously: it completes the returned task (Provider :43 returns that task), and the loop's
  `await` observes it. **C2.3 assumed the `await` raises the same `OperationCanceledException`. Which
  type the `await` raises for a task ended this way is not on the pages read: UNVERIFIED.** If it is
  `OperationCanceledException`, the handler does not match, and the outer catch logs an error and
  calls `ForceSignOut` (ADVISOR). If it were `TaskCanceledException`, the quiet branch runs.
  Settled by a test that calls `ValidateSecurityStampAsync` with an already-cancelled token and
  asserts the exact exception type.
- After :60 the token is not observed again (the comment at :59 says why), so cancellation during
  the database calls has no effect on them.
- When the source can be cancelled: not in the advisor block. Learn shows the base class implements
  `IDisposable` with `Dispose(bool)`, and inherits `SetAuthenticationState` and
  `AuthenticationStateChanged` [M24]; the provider is scoped (Program.cs:55), so circuit teardown
  disposes it. Which of these cancels the source is UNVERIFIED (settled by reading the constructor,
  lines 35-58, and `Dispose` at the tag). The window itself is the synchronous path from the delay's
  completion to :60. Severity is not judged here, as asked.

### S3. Revocation matrix

"Today" is what the code does now, with no cookie validator and no circuit in existence.

| Mechanism | Cookie | Circuit | Refresh token | Issued access token |
|---|---|---|---|---|
| **Administrative disable** | No such feature (grep). Nothing checks the cookie (S1) | Provider checks existence and stamp only (:65-79). A disable that does not rotate the stamp is not seen | `RotateAsync` checks hash, revocation, rotation and expiry (RefreshTokenService.cs:103-143) and reads the user for email, name and roles only (:172, :181-188). Not seen | Valid to its expiry (`ClockSkew` zero, JwtAuthenticationExtensions.cs:100; 15 min, appsettings.json:19) |
| **Deletion** | No code deletes a user (grep `DeleteAsync`: no hits in src). Cookie survives to ticket expiry (ADR 0008:185-188); role claims still satisfy `CanRead` | `GetUserAsync` null gives `false` (:65-69). Untested: the test covers the stamp only (SecurityStampRevalidationTests.cs:40-64) | FK cascade removes the rows (RefreshTokenConfiguration.cs:52-56; AddRefreshTokens.cs:42; schema test RefreshTokenSchemaTests.cs:157); the join finds nothing either way (RefreshTokenService.cs:84-91), so `InvalidRefreshToken` (:93-96) | Valid to its expiry; the bearer path reads no database (C3.5) |
| **Sign-out everywhere** | No such feature. `/sign-out` clears this browser's cookie (CookieSignInService.cs:88-93); a copy of the cookie stays valid | No such feature | `POST /api/auth/logout` revokes one family (:197-224). "Ending every session for a user is a separate feature" (IRefreshTokenService.cs:12-15) | Valid to its expiry |
| **Demo disable** | `Demo:Enabled=false` never reads the user (DemoAccountSeeder.cs:61, :93-96). Cookie lives | Lives | Lives; login also still works (docs/roadmap.md:174) | Valid to its expiry |

Learn's documented lever is `UpdateSecurityStampAsync`: "Regenerating a security stamp will sign out
any saved login" [M18], and M9 names it for sign-out everywhere. In this host that statement holds
only for what validates the stamp: the circuit today, the cookie after S1, and never the refresh
token or an access token. An access token has no stamp claim: JwtAccessTokenIssuer.cs:41-48 writes
sub, email, jti and roles.

**What PR 7 must do under the framework.**

- *Implement demo disable.* After it, for the demo account: no new sign-in through either door; no
  new refresh token (separately stated) and no rotation of a live one; the cookie rejected within the
  interval; the circuit flipped within the interval. An issued access token stays valid for up to 15
  minutes; that is written as a limit, not a failure, and it is not revocation.
- *Test deletion.* Cookie, circuit and refresh token. The refresh case holds by cascade at schema
  level; no test covers the refresh endpoint for a deleted user (grep for `DeleteAsync` in tests: no
  hits), and none covers the circuit's null path.
- *Deciding tests.* Stamp change, role removal, deletion and demo disable, each for cookie and circuit
  within the interval: eight cases. Cookie cases can run on the real pipeline with a fake clock
  ([M11], or the injected `TimeProvider`); both the ticket's `IssuedUtc` and the validator must read
  the same clock. Circuit cases follow SecurityStampRevalidationTests.cs:40-64, calling the comparison
  directly, because `RevalidationInterval` is a fixed getter (:35) and no live circuit exists; that
  proves the verdict, not the loop.
- *Not built:* administrative disable and sign-out everywhere (framework). Their rows stay as defined
  behaviour only.

### S4. Lockout under decision 1

**What a lockout does today to an existing session.** Nothing.

- Cookie: no validator (S1). Circuit: the provider does not read lockout (:55-80);
  `IsLockedOutAsync` has one caller in src, IdentityService.cs:63 (grep). Refresh token: `RotateAsync`
  never checks lockout (:70-195), so a locked-out user's client keeps rotating. Access token:
  unaffected.
- A lockout blocks new sign-ins only, through both doors (IdentityService.cs:63-71; every credential
  failure returns one error, :10-15).
- Whether reaching the lockout rotates the security stamp is not stated on Learn. If it did, the
  circuit would flip, against decision 1. UNVERIFIED; settled by a test that locks a user out through
  five wrong passwords and asserts the principal still validates. That test is decision 1's expectation.

**What each option does.** S1 options A and B and every S2 option check existence, stamp and roles,
not lockout, so a failed sign-in lockout leaves cookie, circuit and refresh token alone, as decision
1 requires. Nothing needs adding. The record to correct is the provider's remark, which says the
provider exists so that "locking out or deleting an account" takes effect on an open session
(Provider :16-18): it is true of deletion only, and it now contradicts decision 1.

**`LockoutEnd` as an administrative lock.** `SetLockoutEndDateAsync` "Locks out a user until the
specified end date has passed. Setting a end date in the past immediately unlocks a user" [M17].
Columns: `LockoutEnd` and `LockoutEnabled` on `auth.AspNetUsers` (InitialIdentitySchema.cs:49-50). A
far-future `LockoutEnd` is therefore the usual "administrative lock", and it is the same column a
failed sign-in writes. Consequences:

- A lock written this way blocks new sign-ins and ends nothing, like a failed sign-in lockout.
- Making validators honour `LockoutEnd` would end sessions on failed sign-ins too, contradicting
  decision 1, unless they tell the two apart by the value's distance, which is a convention.
- To end sessions, an administrative action must also rotate the stamp and revoke refresh families,
  and at that point `LockoutEnd` adds only the sign-in block.

So "disabled", "administrative lock" and "lockout" name three things in the design: stamp and family
revocation end sessions; `LockoutEnd` blocks sign-in; failed sign-ins set `LockoutEnd` temporarily.

**Turning lockout off for one user.** `UserManager.SetLockoutEnabledAsync(user, false)` sets the flag
"whether the specified user can be locked out" [M16]. The options make it the per-user switch:
`AllowedForNewUsers` "Determines if a new user can be locked out", `true` here
(IdentityInfrastructureExtensions.cs:54; [M9]). Points the seeder must meet (D2):

- New account: whether `CreateAsync` overwrites a `LockoutEnabled = false` set on the entity, given
  `AllowedForNewUsers = true`, is not on Learn: UNVERIFIED. If it does, the flag needs a second write
  after creation, which adds a seeding step and a race window.
- Existing account: the flag does not clear a `LockoutEnd` already set; whether an active lockout
  still blocks sign-in with the flag off is UNVERIFIED ([M20] states no rule). The brief states that
  setting `LockoutEnd` does not work with lockout off; Learn does not state it (UNVERIFIED).
- IdentityService.cs:75 calls `AccessFailedAsync` for every wrong password, without checking the
  flag. If that call still writes `LockoutEnd` on a non-lockable user (UNVERIFIED), :82 logs EventId
  1002 "locked out" for an account that is not, and the log misleads on the channel the framework
  relies on. Settled by a test with five wrong passwords on a lockout-off user.

### S5. Data Protection key ring and restarts

Repository: no `AddDataProtection` or `PersistKeys` in src or tests (grep; T1:517-520). The cookie and
antiforgery depend on the ring (T1:518-519; [M10]); JWTs and refresh tokens do not (T1:531).

**Facts common to every option.**

- Circuits are in-process, lost on every restart and idle unload (T1:564-565, C2.4). A disconnected
  circuit is kept for a limited time, 3 minutes by default [M42], but only inside the process. A
  full-page refresh loses circuit state persistence [M5]; its distributed form needs a `HybridCache`
  backend, Redis in Learn's example [M5], another service outside scope.
- Keys have a 90-day lifetime; retired keys still decrypt while on the system [M25]. Deleting keys
  makes their data permanently inaccessible [M25].
- An explicit persistence location "deregisters the default key encryption at rest mechanism" [M26].
- `SetApplicationName` "should match across deployments of the app" [M28]; the default discriminator
  depends on the app's path [M28]. src does not set it. Whether the path stays equal across the
  chosen deploy method is UNVERIFIED (settled by comparing cookies across a redeploy).
- Slots: F1 and B1 have none (T1:133), so a swap applies to neither candidate. S1 is not a candidate.
  Rows below are kept because the brief asks.

**Options.**

| Option | B1 Linux (candidate a) | F1 Windows (candidate b) | F1 Linux (candidate b) | Encrypted at rest? |
|---|---|---|---|---|
| Defaults (nothing configured) | Learn's "Azure Apps" rule names `%HOME%\ASP.NET\DataProtection-Keys` on network storage [M25]; whether detection applies on Linux and where the ring lands is UNVERIFIED (T1:525). Anything outside `/home` does not persist beyond a restart [M40] | Applies as documented [M25] | As B1 Linux | No: "Keys aren't protected at rest" [M25] |
| File system, explicit (`PersistKeysToFileSystem`) under `/home` (Linux) or `%HOME%` (Windows) | Persists by [M40]; outside `wwwroot`. Removes the Linux unknown | Same place as the default; only pins it | As B1 Linux | No, unless a protector is added [M26] |
| Database (`PersistKeysToDbContext`) | Available. Needs the package `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, "not part of the Microsoft.AspNetCore.App metapackage" [M26], and a `DataProtectionKeys` table [M26] | Same; the ring depends on a database that pauses | Same as F1 Windows | Not by Data Protection: the key is in `Xml nvarchar(MAX)` [M26] unless a protector is added. Storage-level encryption of Azure SQL was not read: UNVERIFIED |
| Blob Storage, Key Vault, Redis | Other services; topic 1's scope excludes them unless widened (T1:34). Redis does not persist by default [M26] | Same | Same | Key Vault protects keys [M27]; out of scope |

**Protectors.** `ProtectKeysWithDpapi` is Windows-only and "appropriate ... for data that's never read
outside of the current machine" [M27], while App Service can move the app to a new worker (T1:548):
ruled out on Linux by the first fact, unsuitable on Windows by the second. `ProtectKeysWithCertificate`
needs a certificate on every process [M27]; how a private certificate reaches an F1 or B1 app, and
whether F1 allows it, is UNVERIFIED (T1:135 covers TLS bindings only).

**Database option, details.**

- Context choice. `EnvanexIdentityDbContext` (schema `auth`, closed set of types by comment,
  EnvanexIdentityDbContext.cs:42-43); `EnvanexDbContext` (business conventions run there; docs/roadmap.md:153-157);
  or a third context with a third migration chain, which CLAUDE.md:24-27 does not list. The context
  must implement `IDataProtectionKeyContext` [M26], so the type lives in Infrastructure. A migration
  and a db-reviewer pass follow, and the table must exist before the first ring access (T1:447-453).
- Package graph. A new package changes the graph #16's evidence covers (T1:31). Whether it brings
  `System.Security.Cryptography.Xml` into Infrastructure's graph is UNVERIFIED
  (`dotnet list package --include-transitive`).
- Boot and outage. When the ring is read (first use, a hosted warm-up, a refresh cycle), and what
  happens to a request if that read fails, is not on the pages read: UNVERIFIED. Candidate (b) is
  exposed: a process started while the database is paused needs the ring for cookies and antiforgery.
  Boot seeding already needs the database (H3), so the first exposure is shared; a later refresh would
  add a new one.

**What each event does.** "Kept" means existing cookies and antiforgery tokens still decrypt.

| Event | Defaults, Windows | Defaults, Linux | File, explicit | Database |
|---|---|---|---|---|
| Restart | Kept [M25] | Kept if under `/home`, lost if not (UNVERIFIED which) | Kept | Kept, once the database answers |
| Idle unload (F1; Linux unload UNVERIFIED, T1:141-145) | Kept | As restart | Kept | Kept; the next start needs the database |
| Redeploy | Folder is outside `wwwroot`; survival UNVERIFIED (T1:524) | UNVERIFIED | Kept if the path is outside what the deploy replaces (UNVERIFIED for the chosen method) | Kept |
| Slot swap (not on F1/B1) | Lost: slots do not share a ring [M25] | UNVERIFIED | Per-slot storage: UNVERIFIED | Kept if both slots use one database ([M25] names a SQL store) |
| Overlapped restart | Kept: one folder per slot [M25] | Kept if on shared `/home` | Kept | Kept: one table |

When a key ring is lost, existing cookies cannot be decrypted and users are signed out (T1:528-529).
A form rendered under the old ring fails antiforgery with a 400. Spike A observed the shape for a
missing token: a 400 with a body, "A valid antiforgery token was not provided with the request",
not re-executed (debug note :100-116, :127-128); that an undecryptable token answers the same is
UNVERIFIED (test by re-keying between GET and POST).

**What a user with a cookie and a live circuit experiences across a restart.**

*Ring kept* (by reading). The circuit dies with its process. The client shows the reconnect modal
(ReconnectModal.razor:3-31), and its state events [M8] drive the script: `rejected` runs
`location.reload()` (ReconnectModal.razor.js:18-19); `failed` retries when the tab next becomes
visible (:16-17, :59-63); `retry()` tries `Blazor.reconnect()`, then `Blazor.resumeCircuit()`, then
reloads (:23-46). The reload is a full navigation, which "recreates the principal from the cookie"
[M1]. The user stays signed in, gets a new circuit with fresh state [M5], and loses unsaved UI state;
in-memory persistence is gone with the process. The modal text is English and is topic 3's.

*Ring lost.* The same sequence, but the reload finds an undecryptable cookie: the user is anonymous,
gets the 302 to `/login` (JwtAuthenticationExtensions.cs:68), and lands on `/` after sign-in because
`ReturnUrl` is not honoured (docs/roadmap.md:203, out of PR 7).

Candidate (b) adds a case: if the restart finds the database paused, boot fails (T1:318-329) and the
reload gets 500.30 (Windows) or 503 (Linux) until a start succeeds. On every option that outcome
comes from seeding (D3), not from the ring.

**Logging note.** T1:525 and T1:661 rely on the Data Protection startup log. `Microsoft.AspNetCore`
is floored at `Warning` (appsettings.json:29-32), which covers `Microsoft.AspNetCore.DataProtection`.
At which level that line is written is UNVERIFIED; a category override through an app setting would
show it, at the cost of a restart (T1:477-478).

### D1. Demo disable method

**Shared facts.**

- Which account is the demo account: only `Demo:Email` says so (DemoAccountOptions.cs:15-17,
  DemoAccountSeeder.cs:68). `EnvanexUser` adds no members (EnvanexUser.cs:11). No marker exists.
- The role rule protects only against other roles (DemoAccountSeeder.cs:76-83). A real user holding
  `Viewer` or no role at a wrong `Demo:Email` passes it. Today's enabled path already adds `Viewer` to
  an existing role-less account (:85, :113-120).
- With `Demo:Enabled=false` the seeder never reads the email (:61, :93-96), so a disable path is new
  code on a branch that today does nothing. `Demo:Email` defaults to `string.Empty` in the options
  class (DemoAccountOptions.cs:16) and comes from appsettings.json:25.
- No method revokes by user: `RevokeFamilyAsync` takes a presented token (RefreshTokenService.cs:197-224),
  and IRefreshTokenService.cs:12-15 excludes the feature. `IX_RefreshTokens_UserId` exists
  (RefreshTokenConfiguration.cs:50). `RefreshToken` and the service are `internal`; the seeder is in
  the same assembly, so no boundary is crossed. A new reason needs no migration
  (RefreshTokenRevocationReason.cs:4-6; column length 32, RefreshTokenConfiguration.cs:58).
- An issued access token survives every option for up to 15 minutes (S3).
- A marker, if wanted, has a no-migration form: a row in `auth.AspNetUserClaims`, which the Identity
  model already has. It would be set at creation and read back by claim. The claims factory may then
  copy it into cookie principals (UNVERIFIED). It is an addition to any option below.

**Comparison.**

| | A. Delete the user | B. Random password, stamp update, revoke its families | C. Disabled column | D. `LockoutEnd` |
|---|---|---|---|---|
| Which account is the demo | `Demo:Email` alone; a marker is needed for safety | `Demo:Email` alone | The column can itself mark state, not identity | `Demo:Email` alone |
| Wrong `Demo:Email` | **Deletes a real Viewer or role-less user.** The role rule does not stop it, and the framework forbids this; needs a marker or a stricter identity check before the option is usable | Overwrites that user's password and ends their sessions; recoverable only by a reset feature that does not exist | Flags that user disabled; reversible by config | Locks that user; reversible |
| Re-creation (off to on) | Natural: `CreateAsync` runs with a new id and stamp | Same id; password must be set again (D2) | Clear the column; password unchanged, so D2's rotation is separate | Clear `LockoutEnd`; needs lockout on, then off |
| Role protection (:72-83) | Must run before the delete | Must run before the first write | Must run before the write | Must run before the write |
| Seeding races (D3) | Two deleters: second finds nothing or gets a concurrency failure | Two rotators: a concurrency failure or a password-already-set result | One column write; last write wins | One column write |
| Cookie | Rejected at next validation: user gone | Rejected: stamp differs | Not seen by stamp comparison: the validator must read the column | Not seen by any option (S1, S4) unless the stamp is also rotated |
| Circuit | `false` at next tick (Provider :66-69) | `false`: stamp differs | Provider must read the column | As cookie |
| Refresh token | Cascade (S3) | Must be revoked by a new per-user path; `RotateAsync` checks neither stamp nor password | `RotateAsync` must read the column; `match.User` is already loaded (RefreshTokenService.cs:84-91, :172) | `RotateAsync` must check; or revoke families as in B |
| Sign-in blocked by | Account absent | Unknown password | New check after the password step | `IsLockedOutAsync` (IdentityService.cs:63) |
| Schema | None | None | Identity migration on `auth.AspNetUsers`, db-reviewer; the boot queries project every column, so it must be applied before the build boots (docs/roadmap.md:205) | None |
| Fit with "lockout off" (docs/roadmap.md:204) | Fine | Fine | Fine | **Ruled out as stated:** does not work with lockout off (brief; S4). A variant that toggles lockout on while disabled still needs B's stamp and family steps, and shares its column with failed sign-ins (S4) |
| State after disable | Gone; no history. The account's refresh rows go too, so `RevokedReason` evidence goes | Row remains, no one knows the password; "disabled" is not readable from the data | Readable | Readable, but not distinguishable from a lockout except by value |
| Boot-to-boot idempotence | Absent user is a no-op | Needs a way to know it already ran; otherwise it rewrites on every boot | Flag already set is a no-op | As C |

A variant of B: remove the password instead of setting a random one. It leaves a readable state
(no password) and an idempotence check. Whether Identity's password check fails cleanly with no hash,
and whether removal rotates the stamp, is UNVERIFIED (B can rotate explicitly anyway:
`UpdateSecurityStampAsync` is exercised at SecurityStampRevalidationTests.cs:60).

**Every place that would check or set the state.**

| Place | A | B | C | D |
|---|---|---|---|---|
| Set: `DemoAccountSeeder.SeedAsync`, disabled branch (:93-96) [Infra] | Delete | Password, stamp, families | Column | `LockoutEnd` |
| Set: new per-user family revocation (`RefreshTokenService`, maybe `IRefreshTokenService` [App]) | Not needed | Needed | Not needed if :172 checks | Needed unless :172 checks |
| Set: new `RefreshTokenRevocationReason` member | Not needed | Likely | Not needed | Likely |
| Check: `IdentityService.ValidateCredentialsAsync` (:50-98), both doors | Already covered (:52-58) | Already covered (:73) | New; placed after :61 to keep the timing rule at :60-71 | Already covered (:63) |
| Check: `RotateAsync` (:84-111) | Already covered (:93-96) | Not checked; covered by revocation | New | New, or revocation |
| Check: cookie validator (S1) | Covered | Covered | New; option A would need a subclass | New, and contradicts decision 1 unless it separates the two (S4) |
| Check: provider (:55-80) | Covered (:66-69) | Covered (:79) | New | As cookie |
| Mapping: `EnvanexUser` + migration + `IdentitySchemaTests` | None | None | New | None |
| Error: `AuthErrors.InvalidCredentials` stays the answer (IdentityService.cs:10-15) | Yes | Yes | Must be reused so the door does not disclose | Yes |

Bearer validation has no check under any option, by construction (S3).

### D2. Demo enable and rotation

**Trace of `SeedAsync` today** (DemoAccountSeeder.cs). Enabled: password guard before any write
(:61-63, :135-166), then `FindByEmailAsync` (:68), role check for an existing user (:72-86), then roles
seeded unconditionally (:91). No user: create, then add to `Viewer` (:100-112, :120). Existing `Viewer`:
return (:113-116), leaving the password alone, as the class remark says (:15-16). Existing, no role: add
to `Viewer` (:120). Disabled: roles only (:93-96).

| Transition | Today | What it needs |
|---|---|---|
| Off to on, account absent | Created; `LockoutEnabled` true by `AllowedForNewUsers` | Lockout off (S4), possibly a second write |
| Off to on, account present (disabled earlier) | Returns at :115 with the old state | Undo the disable per D1, apply the configured password, lockout off. Under A this row is the absent case |
| On to off | Nothing | The D1 method, with the role rule first |
| Password change while on | Nothing (:113-116) | Compare, then change only on a difference (below) |
| Changed `Demo:Email`, on | New account created; the old account stays live with its old password | Without a marker the seeder cannot find the old account. A marker, or a recorded manual step |
| Changed `Demo:Email`, off | Nothing | Same: a disable keyed on the new email misses the old account |

**Rotation points.**

- *Compare first.* Applying the password unconditionally at boot rewrites the hash on every start. If
  the stamp rotates with it (UNVERIFIED by method; certain if done explicitly), every demo user is
  signed out at the next validation, and on F1 that means every idle unload. `CheckPasswordAsync` is
  the existing comparison (IdentityService.cs:61): one PBKDF2 per boot, no write unless it rehashes
  (UNVERIFIED).
- *How to set it.* No token providers are registered (`AddDefaultTokenProviders` absent from src), so
  the reset-token route is not available without adding one; `RemovePasswordAsync` plus
  `AddPasswordAsync` is two writes, with a moment of no password; the outcome of each on the stamp is
  UNVERIFIED, and an explicit `UpdateSecurityStampAsync` removes the doubt.
- *Does rotation end sessions and families?* docs/roadmap.md:174 asks only that `Enabled=true` sets the
  password; ADR 0008:206-207 lists "credential rotation, session revocation" together. A rotated
  public password with live refresh families leaves old clients signed in. Open question.
- *Takeover risk, new with rotation.* Once enabled seeding sets a password on an existing account, a
  wrong `Demo:Email` that hits a real Viewer or role-less user replaces that user's password with a
  public one. ADR 0008:132-136 guards administrators only. The same marker question as D1.
- *Order.* The role check stays first and "changes nothing" on refusal (:70-71, :78-82;
  `SeedAsync_WhenTheDemoAccountAlreadyHoldsAnotherRole_ShouldFailAndLeaveItsRolesUnchanged`). Every
  new write goes after it.
- *Boot writes.* Each transition is a write at boot. On candidate (b) this adds nothing to the resume,
  since boot already opens a connection (T1:240-241).

### D3. Seeding at boot: the race and resilience

**Two different races (by reading).** Topic 1 H9 documents a new process starting while the old one
still serves (T1:543-548). That is not two seeders. An app-setting change, the way `Demo:Enabled` and
`Demo:Password` change, restarts the app (T1:477-478), and the old process seeded long ago.

- *Seeder against seeder* needs two processes in the seeding step together: for example a second
  restart during the first, or a worker replacement during a start. No window is documented; it stays
  the narrow case docs/roadmap.md:206 records.
- *Seeder against a serving process* happens on every overlapped restart that changes demo state: the
  old process keeps answering while the new one writes.

**Race window per option.**

| Option | Seeder against seeder | Seeder against the serving process |
|---|---|---|
| D2 create (today) | `UserNameIndex`/`EmailIndex` collision; `AddToRoleAsync`: `UserAlreadyInRole`, `ConcurrencyStamp` or `PK_AspNetUserRoles` (DemoAccountSeeder.cs:19-26). Loser's boot fails | None |
| D2 password rotation | Both find a mismatch; loser gets a concurrency failure or a password-exists result | A login verified against the old hash just before the write proceeds to issue tokens; its cookie then fails on the stamp, its refresh token lives unless families are revoked after it |
| D1-A delete | Second delete finds no user or a concurrency failure | A login between credential check and `IssueAsync` hits the foreign key: an unhandled `DbUpdateException` (not 2601/2627), a 500 for that request, account still gone. A rotation in flight loses on `RowVersion` (RefreshTokenService.cs:157) |
| D1-B random password | As rotation | **The sweep can miss a family:** credential check passes, sweep runs, `IssueAsync` (LoginCommandHandler.cs:50) inserts a new root afterwards. `RotateAsync` does not read the stamp, so that family lives to its expiry. A later boot's sweep catches it only if one runs |
| D1-C column | Last write wins; same value | None for rotation: `RotateAsync` reads the column each time. A login past the check still receives tokens that fail at next rotation |
| D1-D `LockoutEnd` | As C | As B unless the stamp and families are also handled |

**What idempotent convergence would require, with the role seeder as the precedent.** The precedent
has four parts (IdentityRoleSeeder.cs:41-72; IdentityRoleSeederTests.cs:19-23, :57-88): a catch for
the exact lost-race exception (`DbUpdateException` wrapping 2601/2627); the matching `IdentityResult`
code treated as success; anything else thrown; and a test running the unmodified production method
on two threads, 20 iterations, asserting only what holds under every interleaving.

For the demo seeder this means, by reading:

- Both forms per step: exception and `IdentityResult`. `CreateAsync` on the two indexes (2601/2627,
  `DuplicateUserName`, `DuplicateEmail`); `AddToRoleAsync` (`UserAlreadyInRole`, 2627 on the key,
  concurrency failure); plus each new write in D1 and D2.
- A re-read after a lost race, in a clean state. The loser's context still tracks the failed entity,
  and RefreshTokenService.cs:164-167 documents that hazard for this same context type. The role
  seeder does not clear it: by reading (not observed), after a lost insert its next `CreateAsync`
  re-saves the failed entity and hits the same catch, so the loser skips creating that role too, and
  the winner's work covers it. The demo seeder cannot rely on that, because it has later steps on the
  entity.
- "Converge" as the post-condition: the test asserts one account, in `Viewer`, in the configured state
  (password, lockout, enabled or disabled), and no thrown exception.
- The `DemoAccount.AddToRoleFailed` branch has no direct test (ADR 0008:225); the race test would reach
  or replace it.

Address or accept: the framework makes this depend on the restart model. Facts: a loser's failed boot
"heals on restart" (DemoAccountSeeder.cs:23-24), and overlap is on every tier (T1:555). On F1 a failed
start is what a visitor sees (T1:318-329).

**Boot resilience (topic 1 H3 options) against ADR 0008's decision.** The decision is ADR 0008:126-130
("completes between application construction and request serving"; "Any seeding failure prevents the
host from starting") and :156 (no hosted service). Its consequence at :212-213 says "with no retry
policy".

| H3 option | ADR 0008 | Candidate (a) B1 + Basic | Candidate (b) F1 + free offer |
|---|---|---|---|
| EF retrying strategy on the contexts | Keeps the decision; makes the :212-213 sentence stale | Covers reconfiguration; Always On available, so boot is off the visitor's path | Budget must cover about a minute and fit the start limits: 120 s on Windows (T1:322), 230 s default on Linux (T1:323-324). 40613 membership UNVERIFIED; `errorNumbersToAdd` adds it [M35] |
| Connection-string resilience | Keeps it | Little needed | Learn: raise `ConnectTimeout` to at least 60 s for auto-pause; retry logic then handles the rest [M38]. The first attempt still returns 40613 (T1:198) |
| SqlClient configurable retry | Keeps it | Same | Same; needs provider assignment on a connection EF owns: UNVERIFIED [M38] |
| Bounded wait-for-database gate before seeding | Keeps it: failure past the bound still throws | Marginal | Fits the case exactly; the bound must fit the start limits |
| Rely on platform start retries | Keeps it | Rarely exercised | First visitor sees 500.30 or 503; Windows retry UNVERIFIED (T1:328) |
| Deferred seeding (hosted service, readiness gate) | **Reopens it**: rejected at :156, and it changes the guarantee at :129-130 and Program.cs:215-216. Needs defined behaviour while roles or demo state are absent. Under deferred seeding a disable could also lag serving | Not needed for this candidate's facts | Boot stops depending on the database; the first request still does |
| Keep the database online | Not a boot option | No pause exists | Consumes the allowance (T1:225, a scenario per C2.5) |

Seeding writes also pass through whichever retry is chosen: a retried `SaveChanges` after a lost commit
acknowledgment surfaces as a concurrency failure or a duplicate key (E2), which D3's convergence
handling then has to accept.

### L1. Trusted client address and scheme

**Inputs.** Topic 1 H10a holds the options (T1:586-621). Learn adds: the middleware sets
`RemoteIpAddress` and `Request.Scheme`, moving consumed values to `X-Original-*` [M39]; values are
processed right to left and "only the rightmost value" with the default `ForwardLimit` of 1 [M39];
it "must be run before calling UseHsts" and may run after diagnostics and error handling [M39]. Unknown
proxies' headers are ignored (T1:594). Today `UseForwardedHeaders` is absent (grep); the middleware
would have to sit before :154, so before :165 and :169 as well. `GetKey` needs no change under any
model that rewrites `RemoteIpAddress` (LoginRateLimitPartition.cs:27-32).

**.NET 10 API.** `KnownIPNetworks` with `System.Net.IPNetwork`; `KnownNetworks` is obsolete with
ASPDEPR005 (T1:589-592), and TreatWarningsAsErrors (Directory.Build.props:7) makes Learn's App Service
sample [M40] fail the build as written.

| Trust model | `GetKey` receives | Spoofing | Scheme into `UseHsts`/`UseHttpsRedirection` | Replaces the tripwire with |
|---|---|---|---|---|
| RFC 1918 ranges via `KnownIPNetworks` [M40] | The rightmost `X-Forwarded-For` value, if the connection address is inside the ranges. Otherwise the front end's address, for everyone, which is today's shared partition | A client's own `X-Forwarded-For` values sit left of what the front end adds, if it appends: ignored at `ForwardLimit` 1. Append-versus-overwrite UNVERIFIED (T1:583-584). Anything else inside those ranges could also forward; whether anything but the front end can reach the app is UNVERIFIED | `https` from `X-Forwarded-Proto` when trusted | A pipeline test: a test-set connection address inside and outside the ranges, a spoofed chain, asserting partitions and scheme. Needs a way to set `RemoteIpAddress`, which TestServer leaves null (LoginRateLimitPartition.cs:9-13) |
| Trust all (`ASPNETCORE_FORWARDEDHEADERS_ENABLED` or cleared lists) | The rightmost value, always | Same dependence on the front end appending last (T1:616-618). No check of who sent it, so a direct path, if any, is fully spoofable | `https`, from the header | The same test, plus the host log proving the header's shape. No code to test for the env-var form: it lives in configuration |
| A platform-specific header | Whatever it carries | None documented: UNVERIFIED (T1:618-619) | Not solved by it | Nothing to test against yet |
| Documented proxy in front | The proxy's forwarded value | Depends on the service; out of scope (T1:619-620) | As RFC 1918 | Not applicable |
| Keep one shared partition | The front end's address | Not spoofable; 5 POSTs per 300 s for the whole site | Unchanged: `http` | Keep a test of today's behaviour; the blocker stays open, so docs/roadmap.md:173 is not closed |
| Partition by something else | No address | Depends: per-account keys let an attacker spend a victim's bucket | Unchanged | New tests; login is anonymous, so only the email is available, which is attacker-chosen |

**Address form (UNVERIFIED on the host).** Learn's sample networks are IPv4-mapped IPv6 [M40]. If the
connection address arrives in another form, the match fails silently into the shared partition. If
`X-Forwarded-For` carries `IP:port` (T1:583-584), parsing is UNVERIFIED. `GetKey` uses `ToString()`
(LoginRateLimitPartition.cs:31), so `1.2.3.4` and `::ffff:1.2.3.4` would be different partitions. A log
of `RemoteIpAddress`, `X-Forwarded-For` and `X-Forwarded-Proto` on the restricted deploy settles all
three; the log floor applies (S5).

**Scheme path.** `UseHsts` (:154) and `UseHttpsRedirection` (:172) read the request scheme. Without
trusted forwarding the app sees `http` (T1:575). Then either redirection loops or disables itself,
which Learn states both ways (T1:599-606); whether HSTS is emitted is UNVERIFIED (T1:606). With trusted
forwarding both see `https`. The auth cookie's `Secure` flag is `Always` in production
(JwtAuthenticationExtensions.cs:76; T1:503), so the browser side does not depend on the seen scheme;
whether the handler refuses to write it on an `http` request is UNVERIFIED and is settled on the
restricted deploy.

**Linux and Windows.**

- Linux: Kestrel in a container, `http` from the platform. T1:600-601 records Learn's loop warning.
- Windows: IIS Integration enables forwarded headers by default only out-of-process, "restricted to a
  single localhost proxy" [M39]. In-process, what the app sees is UNVERIFIED (T1:608). The hosting
  model of the deployed app is not set in the repository.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is described for "non-IIS scenarios" [M39]; on Windows its
  effect is UNVERIFIED.

**The tripwire.** `GetKey_ShouldIgnoreXForwardedForUntilPr7` (LoginRateLimitPartitionTests.cs:33-56) is
deleted by hand (docs/roadmap.md:173). What it protects against, reading the header in `GetKey`, stays
a risk; the table's last column is what takes over. Two more items carry the same assumption:
`Login_FromTwoClientsOfTheSameFactory_ShouldShareTheSameRateLimitPartition`, which is still true under
TestServer but whose comment calls it the PR 7 blocker (LoginRateLimiterTests.cs:105-119), and the
remarks at LoginRateLimitPartition.cs:9-13, :21-26.

### L2. The global limiter

**Facts.** One partition (`"global"`), 100 per 60 s (:103-108). Learn: counters are in memory per
instance, and a global limiter "covers all requests to one instance" [M29]; overlap gives two sets
(T1:566-568). `UseRateLimiter` runs before `UseAuthentication` (:169, :186), so `HttpContext.User` is
empty at that point: Learn's by-identity partition [M29] does not work in today's order.
LoginRateLimiterTests.cs:183-184 relies on this order.

**Budget arithmetic, not a prediction.** A cold page load is seven requests: the document, five at
App.razor:9-13, :20, and ReconnectModal.razor.js (ReconnectModal.razor:1), plus any `ResourcePreloader`
and `ImportMap` effects (UNVERIFIED, T1:632-633). So 100 per minute is about 14 cold page loads a minute
for the whole site. Radzen adds assets (topic 3). A reload storm after a restart starts from a full
bucket, because the restart reset the counters.

**Partition options (with L1).**

| Option | Trade-offs |
|---|---|
| Per client address, one limit | Fairness [M29]. Rests on L1; if L1 stays shared, nothing changes. NAT and shared addresses share a bucket; a company network is a likely demo visitor. Learn: partitioning on client address exposes the app to source-spoofing DoS [M29], and "partitioning on unbounded user-controlled input can exhaust memory" [M29]. So a trust model that lets a client vary its key both bypasses the limit and allocates a limiter per value. IPv6: one key per address; no grouping exists |
| Per client plus a site-wide ceiling (`PartitionedRateLimiter.CreateChained`) | Keeps a total cap, the role of today's bucket; the combined limiter "runs all the input limiters in sequence" [M29]. Earlier time-based permits are not returned when a later limiter rejects [M29]. The `Retry-After` metadata of a chained lease is UNVERIFIED; RateLimiterTests.cs:81-99 guards the header |
| Per signed-in user, else address | Needs the limiter after authentication: changes the order the comments at :174-185 and the test above rest on, and puts S1's database read before the limiter. Bearer identity is known only after validation; the selector applies |
| By path class in one delegate | Learn's "By endpoint path" pattern [M29]; lets assets and hub take `GetNoLimiter` under a fixed key. :125-132 records why such a no-limiter must use its own key, never the client key |
| Keep one bucket and raise the limit | Smallest change; any client can still exhaust it for all. It pairs with no L1 work and leaves the shared-bucket property in place |

**Exemption options.**

| Surface | How | Trade-offs |
|---|---|---|
| Static assets, including `_framework/blazor.web.js` (same manifest, :191-192) | `.DisableRateLimiting()` on `MapStaticAssets()`: `StaticAssetsEndpointConventionBuilder` is an `IEndpointConventionBuilder` [M31], and the method "Will skip both the global limiter, and any endpoint-specific limiters" [M30] | Asset requests stop being counted, so a client can pull them freely; assets touch no database, but a cookie on them can reach S1's validator |
| `/_blazor` endpoints | Add `DisableRateLimitingAttribute` in the existing convention (:197-213). `.DisableRateLimiting()` on `MapRazorComponents` would reach pages too, `/login`'s policy included: the same trap as `AllowAnonymous` (:201-204) | Negotiate is then unlimited; Long Polling's cost disappears from the bucket. Connection limits are a separate concern [M3]. Metadata on a route pattern needs a test row like AnonymousExemptionTests.cs:208-213 |
| `/_blazor`, lighter limit instead of exempt | A class-specific partition | Keeps a bound on negotiate; needs numbers measured under Long Polling |
| Platform requests: Always On `GET /`, readiness `/robots933456.txt`, warm-up (T1:641-646) | With per-client partitions they fall in their own partition; a Health check path would be a named exemption (framework) | Their source address is UNVERIFIED. Always On is one request per 5 minutes, immaterial. An unmatched path passes the limiter with no endpoint, so no metadata is available; only a path test can exempt it |

**Limits.** Learn: "Apps using rate limiting should be carefully load tested and reviewed before
deploying" [M29]. Inputs that fix the numbers are missing: the traffic profile (C3.6), Radzen's asset
count (topic 3), and whether circuits use WebSockets or Long Polling (topic 1, per OS). Algorithm:
`FixedWindowRateLimiter`'s `RetryAfter` is proved by test (ADR 0006:143-151); changing algorithm must
keep that test green.

**Long Polling and the request count.** WebSockets: negotiate plus one long-lived request (T1:636-637).
Long Polling: each poll is a request held up to 90 s and each client-to-server message is a separate
request (T1:637-638). So an idle circuit spends at least 60/90 = 0.67 permits a minute, and each
message one more; a server push ending a poll early adds more (UNVERIFIED). Which candidates reach
Long Polling: Windows F1 with the setting Off (C1.2); Linux F1 beyond five connections is UNVERIFIED
(C1.4); B1 Linux only if a client's network blocks WebSockets (C1.4).

**How an integration test can show today's spending, without a deploy.** Described, not written.

- Host: `EnvanexWebApplicationFactory`'s overload with overrides (Fixtures/EnvanexWebApplicationFactory.cs:27-37)
  setting `RateLimiting:Enabled=true` and a small `PermitLimit`, or `RateLimitedWebApplicationFactory`
  (limit 2). Keep the login policy off, as those do.
- Static assets: N+1 `GET /favicon.png`, which the Testing host serves (AnonymousExemptionTests.cs:159-166).
  The first N are 200; the last is 429 with problem+json and `Retry-After`. For
  `/_framework/blazor.web.js` use the `UseStaticWebAssets` host variant, because the Testing host has
  no file behind it (:172-190).
- `/_blazor`: the same with `POST /_blazor/negotiate?negotiateVersion=1` and
  `GET /_blazor?id=000…` (:208-213). Only the last response matters; the limiter does not care that a
  404 answered the others. A 404 re-execution passes no limiter (it runs after :171 [M32]), so each
  request spends one permit, not two.
- One bucket: alternate an asset, a hub call and an API call and show the Nth request of any kind is
  the one refused.
- Control: the same sequence with `RateLimiting:Enabled=false` (RateLimiterTests.cs:125-141 has the shape).
- Long Polling: a scripted exchange through the test client (negotiate, then polls and sends against
  the returned token) counts permits per step with no circuit. A real interactive count needs a
  component with a render mode, so topic 3 owns that measurement. A WebSocket upgrade through TestServer
  uses a separate client; whether it passes the middleware the same way is UNVERIFIED.

### L3. 429 by request class

**Today.** One `OnRejected` for all (:76-99). The form is a plain browser POST: `EditForm` has no
`Enhance` (Login.razor:29; [M6]), so the browser displays the JSON document. The form test checks only
the status (LoginRateLimiterTests.cs:121-136).

**A contradiction in the records.** ADR 0006:60-63 says an empty 429 "would be caught by
UseStatusCodePagesWithReExecute", and the test messages at RateLimiterTests.cs:70 and
LoginRateLimiterTests.cs:70-73 say the same; debug note :224-225 attributes the non-rewrite to the
body. By the pipeline order that is not the reason: `UseRateLimiter` (:169) is outside
`UseStatusCodePagesWithReExecute` (:171), so a rejected request never enters the status-code middleware
([M29], [M32]). A bodiless 429 today would stay bodiless. Consequence for this question: a page-class
429 cannot arrive through re-execution without reordering.

**Recognising the class.**

| Signal | Available in `OnRejected` | Limits |
|---|---|---|
| Path | Yes; `/api` by the same predicate as the selector (JwtAuthenticationExtensions.cs:61-64), `/_blazor`, `/_framework` | Exact; assets are not one prefix: `app.css`, `favicon.png`, `lib/…` |
| Endpoint metadata | `HttpContext.GetEndpoint()`: routing has run by then, since `[EnableRateLimiting]` on `/login` reaches the limiter with no explicit `UseRouting` (Spike B; grep finds none). Metadata type per class: UNVERIFIED | Null for unmatched paths, which still spend the global bucket |
| `Accept` | Yes | Set by the client. Learn's writer logic reads it [M33]. Browsers' values for navigation, `fetch` and asset requests are not on the pages read: UNVERIFIED |

**Response per class, keeping the status and `Retry-After`.**

| Class | Options | Notes |
|---|---|---|
| API (`/api/*`) | Keep today's problem+json | ADR 0006:60-63 stands for the body. Tests exist |
| Page and form | (a) HTML written in `OnRejected`, the `ForbiddenHtml` pattern. (b) Reorder per Learn (status pages before the limiter [M29]), leave the page class bodiless, re-execute a status page. (c) Keep JSON for now | (a) repeats the markup-outside-Razor gap of docs/roadmap.md:201. (b) means the re-executed request meets the limiter again [M29]: the target needs `DisableRateLimiting` [M30], the POST method is kept [M32], and antiforgery on the re-executed POST is UNVERIFIED; it also changes every other 4xx's relation to the limiter. Content, and the login card's own 429 state, are topic 3. A 303 to a page loses the status, which the framework keeps |
| Framework, hub, asset | (a) Exempt, so no 429 arises (L2). (b) Keep the JSON body. (c) Empty body | What the Blazor client does with a 429 on negotiate, and whether it reads `Retry-After`, is UNVERIFIED; a 429 on `blazor.web.js` leaves a page without interactivity |

**Application 429 and platform 429.** C1.3's test is the ProblemDetails body and the three headers. The
headers survive every option: `SecurityHeadersMiddleware` runs first (:165). The body survives only in
classes that keep it. On `/_blazor`, the only class where both sources occur (C1.3), keeping
problem+json preserves the distinction; exempting `/_blazor` ends it, since every 429 there is then the
platform's. The platform 429's body and headers stay UNVERIFIED (C1.3).

### E1. Error pipeline

**Today.** Outside Development, an exception re-executes `/Error` (:152), English template HTML
(Error.razor:8-27), with the original method: "re-executes the request using the *original* HTTP method"
[M32]. A bodiless 4xx re-executes `/not-found` (:171). The rule that holds is at debug note :889-917:
a started response is never re-executed, and a re-execution that ends in its own status wins. [M32]
qualifies the comment at :178-180: re-execution "runs routing again, followed only by the middleware
registered after the status code pages middleware", not the whole pipeline. The test host's environment
is `Testing`, so `UseExceptionHandler` is live under test. No test forces an exception through the
pipeline: grep of the integration tests finds no assertion on a 500, only comments. A test would swap a
service for a throwing fake.

**API exceptions: options.**

| Option | How it works | Facts |
|---|---|---|
| `IExceptionHandler` plus `AddProblemDetails`, `/Error` kept | `TryHandleAsync` writes ProblemDetails for the `/api` segment and returns `true`; otherwise `false`, and "the /Error page is shown" [M32] | Handlers run first; the configured path is used only when every handler returns `false` [M32]. Singleton lifetime [M32]. A handler returning `true` must write the whole response, or the result is a 404 [M32]. **.NET 10 suppresses diagnostics for handled exceptions** [M32]: the handler logs, or `SuppressDiagnosticsCallback` is set. The framework's log-based observation depends on this |
| `UseExceptionHandler` with a lambda branching on path | One place; `Results.Problem`-style writing [M33] | The `/Error` re-execution for browsers would have to be reproduced; `createScopeForErrors` is an argument of the path form used today |
| Path-restricted middleware branch | Generic branching; interaction with re-execution not on the pages read: UNVERIFIED | Two exception handlers to keep aligned |

`AddProblemDetails` alone changes nothing while a path is configured: the middleware generates
ProblemDetails "when a custom handler is not defined" [M33].

**Bodiless 4xx on `/api`: options.**

| Option | Facts |
|---|---|
| Disable the re-execute for `/api` through `IStatusCodePagesFeature.Enabled = false` [M32], from a small middleware inside :171, and write ProblemDetails there | Covers matched and unmatched paths. The feature is documented for handlers; use from middleware is by reading |
| `UseStatusCodePages()` for `/api` and `UseStatusCodePagesWithReExecute` for the rest, by branching | With `AddProblemDetails`, the middleware "Generates a problem details response by default" [M33]. Branch behaviour UNVERIFIED |
| `[SkipStatusCodePages]` on controllers [M32] | **Ruled out as the whole answer:** the brief's case is an unmatched `/api` path, which has no action |
| `/api` catch-all fallback endpoint | **Ruled out by the framework:** PR 7 adds no `/api` endpoint, and it would need its own policy decision |

**Which `/api` 4xx are bodiless today.** Not all. `Result` failures write ProblemDetails
(ResultExtensions.cs:135-191); `[ApiController]` turns error results into ProblemDetails [M33]; bearer
401 and 403 write bodies (EnvanexAuthenticationEvents.cs:81-92). What remains: the unmatched path for a
valid token, and routing's method mismatch (a 405 on a matched path; UNVERIFIED that it is bodiless;
one request settles it).

**Writer limits.** `DefaultProblemDetailsWriter` supports `application/json`, `application/problem+json`
and wildcards; `text/html` is "**not** supported and trigger[s] the fallback behavior" [M33]. An API
client sending `Accept: text/html` would then get no ProblemDetails, so the fallback needs a decision.
It also means a browser opening `/api/nope` directly falls to the fallback.

**Consistency with ADR 0006.**

- Today's bodies are hand-built: `Status`, `Title` from `GetReasonPhrase` (English), `Detail` Turkish
  (ResultExtensions.cs:176-191; EnvanexAuthenticationEvents.cs:94-112). `GetReasonPhrase` has no arm for
  405, 415, 429 or 500; they fall to "Error" (:201-210). The 429 sets its own Turkish title and a `Type`
  (Program.cs:87-93); the others set no `Type`. So three shapes exist already.
- `TurkishErrorMessages` is keyed by error code (45 entries by pattern count; file not read in full; a
  grep finds no server-error wording), so a status-level 404, 405 or 500 sentence is new. User-facing
  strings are Turkish (CLAUDE.md, Key Patterns).
- ADR 0006's "unmapped failures get 400, never 500" concerns `Result`, not exceptions; it does not
  conflict.
- Exception detail must not reach clients: "Do **not** serve sensitive error information" [M32].
- The `/api` predicate should stay the selector's (segment, case-insensitive,
  JwtAuthenticationExtensions.cs:61-64), or a path like `/apifoo` is classed differently by the two.

**Access-denied page.** `OnRedirectToAccessDenied` writes a literal HTML 403
(EnvanexAuthenticationEvents.cs:28-39, :51, :73-79). docs/roadmap.md:201 closes it with
`UseStatusCodePagesWithReExecute("/status/{0}")` re-executing an `/access-denied` component and keeping
the 403. Facts for that route:

- The event must stop writing a body, or nothing re-executes. It must still set 403; the comment at
  JwtAuthenticationExtensions.cs:78-79 explains why `AccessDeniedPath` is not set.
- `UseStatusCodePagesWithReExecute` "Does not alter the status code before or after"; the new pipeline
  "may alter" it [M32]. UseAuthentication and UseAuthorization are downstream of :171, so the target is
  authorized again: it must be `[AllowAnonymous]`, like `/not-found` (NotFound.razor:3-6), or the 403
  becomes a redirect or a challenge (debug note :900-912).
- `{0}` changes the target for every status, 404 included. Today's fixed `/not-found` and the router's
  `NotFoundPage` (Routes.razor:1) would need one status page or a mapping.
- That page is a new anonymous surface: a row in ADR 0008's exemption list and its own authorization
  test (framework).
- A forbid on a POST re-executes as POST [M32]; on a component endpoint the outcome, with antiforgery,
  is UNVERIFIED.
- CookieAuthPipelineTests.cs:29-52 pins 403, a non-empty body, and not the not-found marker. A
  `/status/{0}` route must keep those. Page content, language and accessibility are topic 3.

**`NotAuthorized` template (Routes.razor:4-20).** It is unreachable today (Routes.razor:3-12; debug note
:650-653). The comment says it goes live with PR 7's interactive components, "where navigation happens
inside the circuit". That holds only if `Routes` itself has a render mode. Learn: "When the Routes
component doesn't define a render mode, the app is using per-page/component interactivity and
navigation", and internal navigation goes through enhanced routing [M7], which reaches the endpoint
layer. App.razor:18 has `<Routes />` with no render mode. So the template's life, the place S2's flip is
seen, and which of E1's two denial paths a user meets all depend on topic 3's render-mode choice. By
reading, under per-page interactivity a flip inside a page shows through `AuthorizeView` only.

### E2. Transient database errors in requests

**What each path does today (by reading).** No retry anywhere (DependencyInjection.cs:31-35;
IdentityDbContextOptionsExtensions.cs:21-25). Error codes: C3.4. `UnitOfWork` translates concurrency and
unique violations only (UnitOfWork.cs:23-30); the use-case handlers read for this topic catch nothing.

| Path | Today, database paused or transient error |
|---|---|
| Page request | `/` reads no database (Home.razor). A data page (topic 3) throws in render: re-executed `/Error`, HTML 500; the host survives (T1:330-333). With a cookie validator, S1's path comes first and can end in a bare 500 |
| Form post | `POST /login`: `SignInService.SignInAsync` (Login.razor:60) throws, not a `Result`, so re-executed `/Error` as POST [M32]. Whether a component endpoint renders on a re-executed POST is UNVERIFIED; one forced-failure test settles it. The login permit is spent. A failed database call may also have recorded nothing, so no lockout count changes |
| API request | `POST /api/auth/login`, refresh, datasource: the exception reaches :152, and the client gets an HTML 500. This is decision 3's defect. By reading, each failed request also spends a second global permit, because `/Error` re-executes through the limiter (:169 is after :152) |
| Circuit event | No circuit yet. An unhandled exception "is fatal to the app's circuit", and the user continues "by reloading the page to create a new circuit" [M4]. Components must catch; `ErrorBoundary` does not change that for exceptions outside it [M4]. The scoped `DbContext` (`AddDbContext`, DependencyInjection.cs:31-35) would live as long as a circuit's scope: a fact for topic 3 |
| Circuit revalidation | S2 |

**Per candidate.**

| | (a) Basic, DTU | (b) Free offer, serverless |
|---|---|---|
| Pause | None (C3.2) | After 15 min fixed, resume about a minute, first connection 40613 (T1:194-198) |
| Reconfiguration | Mostly under 60 s (C3.4) | Same |
| Throttling | 5 DTU, 30 workers, 10928 and 40501 (C3.1, C3.4) | Compute range per T1:203 |
| Exhaustion | Not applicable | AutoPause: inaccessible until next month; error undocumented (T1:199, :258-259). No retry helps |
| Client timeout | -2, not retried by SqlClient [M38] | Same, and Learn ties it to resume: raise `ConnectTimeout` to at least 60 s [M38] |

**Data-layer options.**

| Option | Facts and constraints |
|---|---|
| `EnableRetryOnFailure` on each context | Each query and each `SaveChangesAsync` becomes a retriable unit [M34]. "Pre-configured with error numbers for transient errors" [M37]. Defaults: 6 retries, 30 s maximum delay [M35]; the total wait is not stated (UNVERIFIED; measure). Buffers result sets [M34]. Exhaustion raises `RetryLimitExceededException` ("See the inner exception") [M36], so anything that classifies errors must look inside. `errorNumbersToAdd` extends the list [M35]. Edit sites: DependencyInjection.cs:32 and IdentityDbContextOptionsExtensions.cs:21-25, the latter shared by DI, the design-time factory and the test fixture (:6-8), so it reaches all three. Learn's sample connection string sets `ConnectRetryCount=0` alongside it [M34], without explaining why |
| Connection-string settings | `ConnectTimeout`, `ConnectRetryCount`, `ConnectRetryInterval`. Opening only. Learn is inconsistent on defaults (T1:306-310). Configuration, no code |
| SqlClient configurable retry logic | Off by default; a provider per connection and per command; built-in command providers skip commands on a connection with an active transaction; restrict command retries to idempotent operations [M38]. Assigning it to connections EF owns, and how it stacks with an EF strategy, is UNVERIFIED |

**Code that opens its own transaction.** A retrying strategy throws `InvalidOperationException` on a
user-initiated transaction unless the work runs through `CreateExecutionStrategy()` [M34]. src has no
`BeginTransaction`, `TransactionScope` or `CreateExecutionStrategy` (grep), and `RotateAsync` relies on
one `SaveChangesAsync` with no explicit transaction (RefreshTokenService.cs:151-155). So nothing breaks
today. The ledger in PR 8 is the first likely case (inference; docs/roadmap.md:84, and CLAUDE.md's rule
that an outbox row shares its transaction). Whether the Identity stores open transactions internally is
UNVERIFIED; the role and demo tests under the strategy settle it.

**`RotateAsync` under a retrying strategy (by reading).** Learn: if the connection drops during commit
the state is unknown, and "the execution strategy will retry the operation as if the transaction was
rolled back", which raises an exception if the state is incompatible [M34].

- Commit really succeeded, retry re-sends the same batch. The parent's `RowVersion` predicate matches 0
  rows, so `DbUpdateConcurrencyException`, or, if the batch order differs, a 2601/2627 on the child's
  client-generated `Id` or `IX_RefreshTokens_FamilyId_Live`. Both go to `IsLostRotationRace` (:321-323),
  the one branch docs/roadmap.md:182 keeps for this reason. That makes the "unreachable" unique-violation
  path reachable in principle under a retrying strategy, so that row's "unreachable by construction"
  would need revisiting. Non-transient exceptions are not retried, so they surface as today.
- Outcome: the client gets `InvalidRefreshToken` while the rotation committed. Its next refresh presents
  the old token, `RotatedAt` is set, reuse detection fires and revokes the family (:113-130): a forced
  re-login. It fails towards safety, and it logs a Warning (EventId 2001) that reads as a stolen token.
  The zero grace period (docs/roadmap.md:180) already has this shape.
- Client-generated GUIDs meet Learn's "Option 1" condition (RefreshToken.cs:67, :87) [M34].
- `Revoke` throws on a second stamp (RefreshToken.cs:146-152), but a retry repeats the save, not the
  method, so it is not re-invoked. `RevokeLiveFamilyRowsWithRetryAsync` catches the concurrency case
  (:250-257). `IssueAsync` after a lost commit acknowledgment raises an unhandled 2627 on the primary
  key: a 500 with a harmless orphan root.
- `IsLostSeedRace` (IdentityRoleSeeder.cs:86-87) and `UnitOfWork.IsUniqueViolation` read
  `InnerException` directly. Non-transient errors arrive as before; a transient error that exhausts the
  budget arrives as `RetryLimitExceededException` and falls through as an infrastructure fault, the
  class CLAUDE.md gives it.

No test can reach these without fault injection; docs/roadmap.md:182 already says so for the unique
branch.

### H1. CSP and security headers

**Does the interactive server render mode send frame-ancestors?** Yes, for Blazor Web Apps. Learn: "Blazor
Web Apps (.NET 8 or later) automatically include a response header setting the value to 'self'", set by
`ContentSecurityFrameAncestorsPolicy` on `AddInteractiveServerRenderMode`, which "only takes effect when
WebSocket compression is enabled" (the default) [M2]. The reason is compression: "When compression is
configured, Blazor automatically blocks embedding the app into an iframe" [M3]. Learn warns against
`'null'` [M2]. This host calls `AddInteractiveServerRenderMode()` with no options (:196), so the default
applies even though no component is interactive.

**Observed (debug note, PR 6b).** `Content-Security-Policy: frame-ancestors 'self'` appears on
component-rendered responses (:58, :87, :112, :487, :630, :842). It does not appear on the framework
script (:361-374), on 429s from `OnRejected` (:162-171, :194-202), or on bodiless challenges. Grep of
tests finds no CSP assertion; ProductsApiTests.cs:122-140 cover the three headers on an API response only.

**How it combines with `X-Frame-Options: DENY`.** Learn does not state a precedence. It says to use both:
"use Content Security Policy (CSP) and the X-Frame-Options header" [M3]. M41 calls CSP the coming standard
and says "Not all browsers respect" X-Frame-Options, without ruling on both present. The two currently
disagree in intent on page responses: `DENY` forbids same-origin framing, `'self'` allows it. Which a
browser applies is UNVERIFIED (settled by the CSP specification, outside these sources, or by a browser
test framing a page from the same origin). Setting `ContentSecurityFrameAncestorsPolicy` to `'none'` [M2]
removes the disagreement in either case.

**What a CSP must allow for this app.** Learn's Blazor Web App example is "a starting point" [M2].

| Directive | Need | Status |
|---|---|---|
| `base-uri 'self'` | App.razor:7 | [M2] |
| `default-src 'self'` | Fallback | [M2] |
| `script-src 'self'` | `_framework/blazor.web.js` (App.razor:20), `ReconnectModal.razor.js` (ReconnectModal.razor:1) | [M2] |
| Inline import map | `<ImportMap />` (App.razor:12) renders an inline `<script>` | [M2]: hash, "computed for each app request" for fingerprinted assets, or nonce. Options below |
| Inline `onclick` | NavMenu.razor:11 | Learn: add `'unsafe-hashes'` with `sha256-qnHnQs7NjQNHHNYv/I9cW+I62HzDJjbnyS/OFzqlix0=`, or move the handler to a file [M2]. That the hash matches this markup is UNVERIFIED (the browser console reports it). The shell is being replaced (docs/roadmap.md:75-76), so topic 3 may delete the handler |
| `'wasm-unsafe-eval'` | No WebAssembly here | Learn's directive list names it for client-side Blazor; its Web App example includes it [M2]. Whether it can be omitted: UNVERIFIED (browser test) |
| `style-src` | Bootstrap, `app.css`, scoped CSS, all same-origin | Learn's example is `https:`; "If the app uses inline styles, specify `unsafe-inline`" [M2]. No `style=` in src components (grep). `Virtualize` renders inline `style`, and is CSP-compliant only from 11.0 [M2]. Runtime style injection by the framework: UNVERIFIED |
| `connect-src` | WebSockets and Long Polling | Learn: `'self' http: ws: wss:` [M2]. Whether `'self'` alone covers `wss:` in target browsers: UNVERIFIED |
| `img-src` | `favicon.png`; Bootstrap's data URIs | `data: https:` in Learn's example [M2] |
| `object-src 'none'`, `upgrade-insecure-requests` | Hardening | [M2] |
| `frame-ancestors` | See above | Header only, never `<meta>` [M2] |
| `form-action` | Forms post to self (Login.razor:29, SignOut.razor:20) | Learn names the capability [M2]; not in its example |

**Delivery.**

| Where | Facts |
|---|---|
| `SecurityHeadersMiddleware` (:165, SecurityHeadersMiddleware.cs:16-21) | Covers every response, 429s and assets included, because it runs before the limiter. Runs again on an exception re-execution. Can hold `frame-ancestors`. **Interaction with the framework's own header is UNVERIFIED:** Learn's server sample uses `Headers.Add` [M2]; if the framework appends, two policies arrive, and if it uses an add that refuses a duplicate, a component page could fail. Settled by one integration test reading the header values on a component endpoint |
| `<meta>` in App.razor | The only route Learn demonstrates; goes at the top of `<head>` [M2]. Covers documents from App only. No `frame-ancestors`, `report-to`, `report-uri`, `sandbox` [M2]. The framework's header stays alongside |
| Host | "Varies by hosting service" [M2]; App Service offers nothing on the pages read: UNVERIFIED |
| Per-page or per-layout | `HeadContent`; "every app layout file must adopt the approach" [M2] |

In Development a CSP blocks Browser Link and the refresh script; Learn applies it outside Development
[M2]. The `Testing` host is not Development, so tests see it, unless gated differently.

**Hash or nonce for the import map.**

- *Integrity/hash* is "Recommended" [M2]. Learn computes SHA-256 of the `ImportMapDefinition` from
  endpoint metadata inside App.razor and passes it to `<ImportMap integrity=...>` [M2]. With a header
  policy the value must be known before headers go, so it moves to middleware or `App.razor` writes the
  header (static render; `HttpContext` cascades): UNVERIFIED that a header set there survives.
- *Nonce*: new per load, on `<ImportMap nonce=...>` [M2]. Middleware can generate it and App.razor read
  it. The re-execution pass regenerates it. With enhanced navigation the nonce of a patched page differs
  from the document's policy; the effect is UNVERIFIED.
- Whether the app needs `<ImportMap />` at all is UNVERIFIED; removing it would remove the need.

**Report-only and enforced.** `Content-Security-Policy-Report-Only` tests "without enforcing" [M2]. Reports
go "to a specified URL" [M2]: a report endpoint is a new public diagnostic endpoint, which the framework
excludes. Without a target, violations still appear in the browser console [M2], and PR 7's Playwright
checks (docs/roadmap.md:77) could assert none. Learn's page says `<meta>` can carry Report-Only, while its
limitations list excludes `report-uri` and `report-to` from `<meta>` [M2]. "Test and update an app's policy
every release" [M2].

| Option | Trade-offs |
|---|---|
| Enforce from the start | Radzen breakage shows at once, in tests with a real browser only: an integration test sees the header, not the effect |
| Report-only first, enforce later | Nothing breaks; a public deploy runs unprotected until the switch; needs a named closing step |
| `frame-ancestors` only now, the rest with the UI | Closes the XFO disagreement cheaply; XSS gain deferred; PR 5b deferred for the same reason (plan :16-17, :237) |
| Defer | Decision 5 asks for scope and criteria from this research, so it must be stated as a choice |

**CSP does not replace the other three headers.** They stay on all responses. HSTS comes from `UseHsts`
outside Development (:154), and whether it reaches the browser depends on L1. The default is 30 days
(:153 comment).

**Radzen Blazor (outside the sources): to be established, UNVERIFIED, left to the advisor and topic 3.**

- Which scripts Radzen loads, from where (`_content/Radzen.Blazor/…`), and any inline script.
- Whether its components emit inline `style` attributes or inject `<style>`, which decides `style-src`
  and `'unsafe-inline'`. Radzen.Blazor is 11.2.8 (Directory.Packages.props:9).
- Whether it uses `eval` or `new Function`.
- Theme CSS: file, CDN, or injected; fonts (`font-src`) and icon fonts; `data:` or `blob:` URLs.
- Whether `RadzenDataGrid` uses `Virtualize` in the configuration chosen (Learn's inline-style note [M2]).
- The asset count Radzen adds to a page load (L2).

## Existing patterns to follow

- `Result` for expected failures, exceptions for infrastructure faults (CLAUDE.md, Key Patterns); the seed
  call site converts failure to an exception (IdentitySeedingExtensions.cs:21-27). A database fault in a
  request is an exception by this rule; catching it needs a named class of errors.
- `ThrowIfNull` for null references, even in `Result` methods (Provider :41, :57).
- Every rejection carries a body, or is deliberately re-executed; the rule and why are at
  Program.cs:178-185 and EnvanexAuthenticationEvents.cs:10-17.
- Named exemptions written where they are read: `[AllowAnonymous]` on the page, the route-pattern
  convention at Program.cs:197-213, tests at AnonymousExemptionTests.cs. New surfaces follow it (framework).
- The race pattern: a filter on exact numbers, `IdentityResult` code as success, a two-thread test on
  unmodified production code (IdentityRoleSeeder.cs:45-72; IdentityRoleSeederTests.cs:57-88).
- Revocation: `RevokeLiveFamilyRowsWithRetryAsync` (RefreshTokenService.cs:238-280), `ChangeTracker.Clear`
  after a failed save (:164-167), `LoggerMessage` event ids (:325-341; 1001-1002 in IdentityService).
- Test hosts: `EnvanexWebApplicationFactory`'s override overload rather than new subclasses (:21-26); every
  host pins `Demo:Enabled=false` (ADR 0008:138-140). `Testing` environment; non-redirecting client for page
  probes (AnonymousExemptionTests.cs:24-26). A test that guards a regression is proved by mutation.
- Options through the fail-fast guards at boot (JwtOptionsGuard, CookieSecurePolicyResolver); limiter
  settings read with code defaults (Program.cs:58-66).
- Turkish user-facing strings, English code; error text through `TurkishErrorMessages`.
- Layers: cookie, limiter, headers, error pipeline and forwarded headers are Web. Identity, seeding,
  revocation and EF options are Infrastructure. A use-case contract change is Application
  (`IRefreshTokenService`). Nothing here needs Domain. A framework-only type (`SignInManager`) stays out
  of Infrastructure (IdentityInfrastructureExtensions.cs:36-38). No option above crosses the dependency
  rule.

## Data model touched

No schema change is chosen. Current columns on `auth.AspNetUsers`: `SecurityStamp`, `ConcurrencyStamp`
(InitialIdentitySchema.cs:44-45), `LockoutEnd`, `LockoutEnabled`, `AccessFailedCount` (:49-51).
`auth.RefreshTokens`: `RevokedAt`, `RevokedReason` (max 32), `RowVersion`; indexes `IX_RefreshTokens_UserId`,
`IX_RefreshTokens_FamilyId`, `IX_RefreshTokens_FamilyId_Live`, `IX_RefreshTokens_TokenHash`
(RefreshTokenConfiguration.cs:27-62). FK to users, cascade (AddRefreshTokens.cs:42). `auth.AspNetUserClaims`
exists (Identity default) and is unused by the app.

Options that would add schema, each a migration plus a db-reviewer pass:

- D1-C: a disabled column on `auth.AspNetUsers`, `--context EnvanexIdentityDbContext`, applied before the
  build boots (docs/roadmap.md:205). Whether the old build tolerates it during overlap depends on the
  column's shape (T1:451-453).
- S5 database option: `DataProtectionKeys` (`Id` int identity PK, `FriendlyName`, `Xml`, both
  `nvarchar(MAX)` null [M26]) on one context; the schema follows that context (`auth` or `dbo`).

A marker claim (D1) is a row, not a schema change. A new `RefreshTokenRevocationReason` member is not a
migration (RefreshTokenRevocationReason.cs:4-6).

## Risks and unknowns

**Found here, not in the brief.**

- A throwing cookie validator can make the error page unreachable: bare 500s on every cookie-carrying
  non-`/api` request during an outage (S1, by reading). This is the largest behavioural change the
  blocker fix brings to candidate (b).
- `SignInManager`'s default scheme does not exist in this host (S1). Unknown effect on option A's
  rejection path.
- Sliding re-issue may reset the validator's clock, so a poor (interval, lifetime) pair voids decision 4's
  bound without any test failing unless one is written (S1).
- D1-B's sweep can miss a family issued during the overlap (D3). `RotateAsync` does not read the stamp.
- A rotating seeder without a marker can hand a public password to a real Viewer or role-less user (D2).
- Unconditional password application can sign demo users out on every boot, and on F1 that is every idle
  unload (D2).
- `AccessFailedAsync` on a lockout-off user may produce misleading EventId 1002 lines (S4).
- In .NET 10 handled exceptions are silent by default, while the framework relies on logs (E1).
- A retrying strategy makes the "unreachable" unique branch of `RotateAsync` reachable in principle and can
  raise a reuse alarm for a committed rotation (E2).

**Contradictions in the records.**

- ADR 0006:60-63, RateLimiterTests.cs:70, LoginRateLimiterTests.cs:70-73 and debug note :224-225 give the
  body as what stops re-execution of a 429; by pipeline order the status-code middleware is never entered (L3).
- Program.cs:178-180 says the re-executed request "runs the whole pipeline"; Learn: routing plus later
  middleware only [M32].
- Provider :16-18 claims an effect on lockout that the code does not have and decision 1 now rejects.
- Routes.razor:8-10 assumes interactive routing, which App.razor:18 does not set (E1; topic 3).
- EnvanexUser.cs:6-8 says later profile data needs no "migration of the base type"; a new column on the
  table still needs a migration (D1-C).
- docs/roadmap.md:182 "unreachable by construction" holds without a retrying strategy only (E2).
- T1:630-634 omits ReconnectModal.razor.js.
- M2 allows Report-Only in `<meta>` while excluding report targets from it.

**Dependent on unread source (for the advisor).** `SignInManager.SignOutAsync`; `AddSignInManager`'s
registrations; the base-class token source and `false` path (lines 35-58, 86-94); whether the cookie handler
catches an event exception; `UserManager.CreateAsync` and `LockoutEnabled`; `AccessFailedAsync` and
`LockoutEnabled`; `RemovePasswordAsync`/`AddPasswordAsync` and the stamp; how the framework writes its
`frame-ancestors` header; Data Protection ring read and refresh timing.

**Dependent on the real host.** T1:650-665 stands. Added: the three L1 forms; the level of the Data
Protection log line; which address platform requests carry.

**Dependent on a test, no deploy needed.** The default `ExpireTimeSpan`; `IssuedUtc` on re-issue; the `await`
type at :60; lockout not touching the stamp; `RemoveFromRoleAsync` and the stamp; the bare-500 path; a
re-executed POST on `/Error`; undecryptable antiforgery; the header interaction in H1; `GET` and `POST` on
`/status/{0}`.

**Not run.** No test, build or browser check supports this file. Learn pages marked "excerpt" were not read
in full.

## Open questions for the human

Sessions

1. Cookie validator: `SecurityStampValidator` or a custom `OnValidatePrincipal` (the framework lets the
   deciding tests choose; the scheme and registration points in S1 come first).
2. What a cookie validation does when the database throws: propagate, reject, or tolerate for a bound.
3. The revalidation interval for cookie and circuit, and whether they are one value (it is decision 4's
   latency bound).
4. Cookie lifetime: `ExpireTimeSpan` value; sliding kept or off; an absolute cap or none; the rule tying it
   to the interval.
5. How a role removal reaches a circuit: flip, in-place refresh, stamp policy, or one shared verdict.
6. Circuit behaviour on a transient error: keep signing out, or tolerate, with which errors, for how long,
   and how the bound is written.
7. Whether the `OperationCanceledException` path at :60 is assessed, and by whom (after the `await` type is
   settled). Who confirms the advisor-dependent items listed under "Risks and unknowns".
8. The wording the design uses for lockout, administrative lock, disable and revocation (decision 1 asks it
   to name which it means), and that record's place in the session PR's ADR.

Key ring

9. Where the key ring lives, per candidate and OS: default, explicit file path, or database; on which context.
10. Whether keys are encrypted at rest, and by what, given the options available without widening scope.
11. Whether to widen the scope to any service for keys (Blob, Key Vault, Redis) or for circuit state.

Demo account

12. The demo disable method (D1).
13. How the demo account is identified: `Demo:Email` alone, a marker claim, or a column.
14. Whether a password rotation also rotates the stamp and revokes families.
15. What happens to an old account after `Demo:Email` changes.
16. Whether the seeder-against-seeder race is addressed by convergence or accepted, and whether the
    seeder-against-serving-process window is accepted per option.
17. Which boot-resilience option, per candidate; whether ADR 0008:212-213 is updated, or ADR 0008 reopened.

Rate limiting

18. The trust model (L1), and whether the first deploy's log evidence is a precondition for choosing it.
19. Global limiter: partition key; whether a site-wide ceiling stays; whether the limiter moves after
    authentication.
20. Exemptions: static assets, `/_blazor`, others; exempt or lighter limit.
21. The limits, and who supplies the traffic profile (C3.6 asks the same).
22. Page-class 429: HTML written in `OnRejected`, a reordered pipeline with a re-executed page, or JSON kept
    for now. Hub and asset class: exempt or keep JSON.
23. Whether the application-versus-platform 429 distinction on `/_blazor` must survive (L3).

Errors and data

24. E1 mechanism for API exceptions and for bodiless 4xx; the fallback for an `Accept` the writer rejects.
25. The shape of API ProblemDetails for new cases: `Title`, `Type`, Turkish `Detail`, and whether the three
    existing shapes are unified.
26. Access-denied route: `/status/{0}` as the roadmap says, or a variant; how 404 and `NotFoundPage` fit.
27. Retry at the data layer: which of EF strategy, connection-string settings and SqlClient logic, on which
    context, with which budget, per candidate.
28. Whether a reuse alarm after a lost commit acknowledgment is accepted (E2).

Headers

29. CSP scope for PR 7 (decision 5): full policy, `frame-ancestors` only, or deferred; report-only or enforced;
    and the acceptance criteria.
30. Header or `<meta>`; hash or nonce for the import map; or removing `<ImportMap />` if not needed.
31. The `frame-ancestors` value, and whether `X-Frame-Options: DENY` stays as it is.
32. Who establishes Radzen's CSP needs, and whether that blocks the policy's scope decision.

Inherited from topic 1 and still open here

33. Operating system for F1 under candidate (b): many answers above differ between Windows and Linux.
34. Whether Always On is used on B1 (D3, S5, L2).
