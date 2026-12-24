# Advisor record: confirmations and corrections for the PR 7 security research (topic 2 of 3)

- **Date:** 2026-11-05
- **Read with:** `thoughts/shared/research/2026-11-05_pr7-security-architecture.md` (R2), blob
  `e92c285007cdc36947005035500951c5833d7efc`, commit `5eef993`. "R2:n" is line n of that blob. "R1:n" is
  line n of `thoughts/shared/research/2026-11-03_pr7-hosting-and-deploy.md`, which R2 calls T1.
- **Status:** facts and corrections only. This record makes no decision and no recommendation. The
  technical options are reconciled as proposals after topic 3.
- **Sources:** dotnet/aspnetcore, dotnet/efcore and dotnet/runtime at tags `v10.0.0` and `v10.0.11`
  (URLs at the end). Framework line numbers are at `v10.0.11`. Repo anchors are at main `1286ea1`;
  `chore/pr7-research` adds only research files. Nothing here was built, run or tested.

## 1. Version scope

- EF Core is package-pinned at 10.0.11 (Directory.Packages.props:17-18), so the EF facts below are those
  of the shipped version.
- The ASP.NET Core patch the deployed app will run is not recorded. R1:374-381 says who controls it, and
  R1:658 keeps it open.
- Every cited file was compared across the two tags. All are byte-identical except five, whose
  differences do not touch the cited code: CookieAuthenticationHandler.cs (an added `using` shifts its
  lines by one; `IsHostRelative` is rewritten), SignInManager.cs and UserManager.cs (metrics construction;
  a pre-sign-in check on the passkey path), ComponentHub.cs and CircuitHost.cs (circuit-state
  persistence). A runtime outside 10.0.0-10.0.11 needs the cited lines read again.

## 2. Confirmations

R2 items left to the advisor, marked UNVERIFIED, or listed as depending on unread source or on a test
(R2:1196-1208).

**C1. Option A's rejection path throws in this host.** The rejection calls `SignInManager.SignOutAsync()`
(SecurityStampValidator.cs:159). That signs out of `SignInManager.AuthenticationScheme` (SignInManager.cs:308;
default `Identity.Application`, settable, :98). The validator then signs out of `Identity.TwoFactorRememberMe`
with no condition (SecurityStampValidator.cs:160). Signing out of a scheme with no handler throws
(AuthenticationService.cs:209). `AddIdentityCore` registers `UserManager` and `IUserConfirmation<TUser>` but
no `SignInManager` (IdentityServiceCollectionExtensions.cs:33-57). `AddSignInManager` adds `SignInManager`,
`ISecurityStampValidator` and `ITwoFactorSecurityStampValidator`, and no authentication scheme
(IdentityBuilderExtensions.cs:41-48, :56-62). This host registers neither scheme: it uses `AddIdentityCore`
(IdentityInfrastructureExtensions.cs:36-39) and its own cookie scheme (JwtAuthenticationExtensions.cs:66).
Settles R2:226-228.

**C2. The cookie handler does not catch exceptions from `OnValidatePrincipal`.** `AuthenticateAsync` awaits
`HandleAuthenticateOnceAsync` (AuthenticationHandler.cs:224, :248-256), which does not catch. Only
`HandleAuthenticateOnceSafeAsync` (:263-273) converts exceptions, and `AuthenticateAsync` does not use it.
An exception from the event (CookieAuthenticationHandler.cs:215) therefore leaves `AuthenticateAsync`
unchanged. Settles the premise at R2:232-235; R2:237-249 traces what follows.

**C3. Re-issue mechanics** (CookieAuthenticationHandler.cs unless named).
- The sliding check runs only when `SlidingExpiration` and `AllowRefresh` (default true) are both true. It
  re-issues once less time remains than has elapsed (:93-115, :98-99, :106). It works on a clone (:129,
  :133-149), so a validator in the same request still sees the old `IssuedUtc`.
- A validator's `ShouldRenew` goes straight to `RequestRefresh` (:222-225), which checks neither flag. It
  computes `IssuedUtc` = now and `ExpiresUtc` = now + (`ExpiresUtc` - `IssuedUtc`), from the ticket's
  values at that moment (:117-131). `FinishResponseAsync` writes both (:253-261) unless sign-in or sign-out
  ran in the same request (:243). A re-issue therefore resets `IssuedUtc`. Settles R2:287-288.
- `SecurityStampValidator` sets `ShouldRenew` on every successful validation (SecurityStampValidator.cs:111).
  With `SlidingExpiration` off it also sets `IssuedUtc` to now before the renewal is computed (:113-118).
  The context shares the ticket's
  `Properties` (CookieValidatePrincipalContext.cs:21-22; PropertiesContext.cs:23), so the span becomes the
  remaining time and `ExpiresUtc` is kept. With sliding on, each success extends the ticket to now + the
  full window. Settles R2:288-290.
- Sign-in keeps a given `IssuedUtc` or sets it to now, sets `ExpiresUtc` only when absent, and leaves
  `AllowRefresh` as given (:312-325). The default `ExpireTimeSpan` is 14 days and `SlidingExpiration`
  defaults to true (CookieAuthenticationOptions.cs:30, :32). The repo sets sliding
  (JwtAuthenticationExtensions.cs:70) and does not set `ExpireTimeSpan` (:66-81).

**C4. Stamp and lockout** (UserManager.cs).
- Role writes do not rotate the stamp. `AddToRoleAsync` (:1307-1321) ends in `AddToRoleCoreAsync`
  (:1323-1336), and `RemoveFromRoleAsync` (:1391-1409) in an update only.
- Every password write goes through `UpdatePasswordHash`, which rotates the stamp (:2807-2822; stamp at
  :2820).
- Lockout writes do not rotate it (:2219-2228, :2198-2199).
- `CreateAsync` sets `LockoutEnabled` when `AllowedForNewUsers` is set (:511-514).
- `AccessFailedAsync` writes `LockoutEnd` without reading `LockoutEnabled` (:2219-2226).
- When lockout is off, `IsLockedOutAsync` returns false (:2098-2101) and `SetLockoutEndDateAsync` fails
  with `UserLockoutNotEnabled` (:2193-2197).

**C5. The revalidation loop's exits** (RevalidatingServerAuthenticationStateProvider.cs).
- `SetAuthenticationState` raises `AuthenticationStateChanged` synchronously
  (ServerAuthenticationStateProvider.cs:21-25; AuthenticationStateProvider.cs:27-32). The handler cancels
  and disposes the running loop's source and starts a new loop on the new state (:32-43). `Dispose` also
  cancels it (:109-113). Settles R2:362-366 and the token question at R2:311.
- A new loop waits a full `RevalidationInterval` before its first validation (:72). The repo's interval is
  30 minutes (provider :35).
- Quiet exits: a `TaskCanceledException` carrying the loop's own token (:75-82), and a `true` result after
  cancellation, at the loop condition (:66).
- `false`: `ForceSignOut()`, and the loop ends (:87-91). Settles R2:327-328. Any other exception is logged,
  then `ForceSignOut()` (:95-99). `ForceSignOut` sets an anonymous state through `SetAuthenticationState`
  (:102-107).
- The repo's :60 raises `OperationCanceledException` inside an `async` method, and the `await` rethrows
  that same exception (AsyncTaskMethodBuilderT.cs:520-522; TaskAwaiter.cs:139-146). It reaches the outer
  catch, not the quiet branch. Settles R2:354-357.
- The repo observes the token only at :60 (provider :59-60); its database work starts at :65.

**C6. Every circuit start, reconnect and resume sets the user and restarts the circuit's clock.**
- `StartCircuit` passes `Context.User` to `CreateCircuitHostAsync` (ComponentHub.cs:131-136;
  CircuitFactory.cs:46), which calls `SetCircuitUser` (CircuitFactory.cs:122).
- `ConnectCircuit` calls `SetCircuitUser(Context.User)` (ComponentHub.cs:240).
- `ResumeCircuit` goes through `CreateCircuitHostAsync` with `Context.User` (ComponentHub.cs:383-388).
- `SetCircuitUser` calls `SetAuthenticationState` (CircuitHost.cs:627-638), so C5's restart follows.
- Each new circuit gets its own DI scope (CircuitFactory.cs:50), so a resumed circuit has a new provider.
  A reconnect re-attaches to the existing circuit (ComponentHub.cs:232-236) and keeps its provider.

**C7. `frame-ancestors`.** `AddInteractiveServerRenderMode()` with defaults (Program.cs:196) appends
`frame-ancestors 'self'` to component responses (ServerRazorComponentsEndpointConventionBuilderExtensions.cs:22-25,
:45-61; default at ServerComponentsEndpointOptions.cs:32). CSP3 has browsers ignore `X-Frame-Options` when
an enforced policy carries `frame-ancestors` (WebKit r244589, which quotes the spec; Mozilla bug 1024557).
Framing of those responses is therefore governed by `'self'`, not by the `DENY` of
SecurityHeadersMiddleware.cs:18.

**C8. EF Core's SQL Server transient list and retry timing.**
- The list includes 40613, 40501, 10929 and 10928 (SqlServerTransientExceptionDetector.cs:184-187,
  :191-193, :424-428, :429-432). The client timeout -2 is not in it; its case is commented out (:699). The
  file is byte-identical at both tags. Settles R2:340-341 and R1:340.
- Defaults: 6 retries, 30 s maximum delay (ExecutionStrategy.cs:32, :37). That is 7 attempts and 6 delays.
- The base delay before retry n (n = 0..5) is min(1 s x (2^n - 1) x [1, 1.1), 30 s) (:427-443; constants
  :42-52).
- `SqlServerRetryingExecutionStrategy` adds 5 s to every delay when the error is in its throttling list
  (SqlServerRetryingExecutionStrategy.cs:36, :181-194). That list holds 40613 and 40501 (:241-242).
- Total delay with defaults:
  - 56-58.6 s for errors outside the throttling list;
  - 86-88.6 s when every failure is 40613 or 40501.
- Neither figure includes each attempt's own connection-open and command time. This settles R2:986's
  "total wait is not stated". R1:340 and R2:702 note that a retry budget used at boot must fit the start
  limit (120 s on Windows).

## 3. Corrections

**K1. A superseded revalidation loop can overwrite a newer state.** This corrects the advisor's "low
impact, only a log" (section 4). It also corrects R2:366-367, which gives the window as the synchronous
path to :60 only.
- Neither the `false` path (:87-91) nor the outer catch (:95-99) checks the loop's token before
  `ForceSignOut()`.
- A validation in flight when a newer state is set (C5, C6) keeps running after its token is cancelled.
  The repo does not observe the token after :60.
- If that validation then returns `false`, or throws anything other than a `TaskCanceledException`
  carrying its own token, the old loop replaces the newer state with an anonymous one.
- The window is therefore the whole in-flight validation: every attempt's connection open and query, and
  every retry delay (C8).
- In this host the window opens when a reconnect re-sets the user on the same circuit (C6), and on any
  `SetAuthenticationState` call the application makes on that circuit. A resume builds a new circuit with
  its own provider (C6), so it does not reach an old loop.
- The in-place refresh option (R2:311) calls `SetAuthenticationState` from inside the running validation.
  That cancels the validation's own token (C5). The refreshed state survives only if the validation then
  returns `true` without throwing; observing the token afterwards throws as in C5.
- Status: open.
  - The existing tests call `ValidateSecurityStampAsync` directly with `CancellationToken.None`
    (SecurityStampRevalidationTests.cs:39-62), so they do not exercise the loop's lifecycle.
  - R2's question 7 (R2:1227-1228) is settled on the exception type, but its scope is wider than :60.

**K2. Decision 4's bound and the kinds of failure.** This corrects the advisor's "interval + retry budget"
and "the validator never throws" (section 4), and completes R2:330-335.
- **What the time to a circuit's verdict includes.** The interval since the loop last (re)started (C5, C6),
  plus the whole validation: every attempt's connection open and query, and every delay (C8).
- **No time deadline is enforced today.**
  - The repo passes no token after :60.
  - EF's retrying strategy, if adopted, bounds attempts and delays, not total time (C8).
  - Each attempt is bounded only by the connect and command timeouts in effect.
- **Two different options.**
  - Retrying within a fixed deadline: the bound is interval + deadline, and something must stop the work
    at the deadline. R2:333's "up to T" is of this kind only if T bounds the whole call.
  - Extending the deadline: the bound is interval + whatever the retries take (R2:335), or + n intervals
    (R2:334).
- **A new circuit restarts the circuit clock** (C6). A circuit that starts, reconnects or resumes while
  the cookie path still accepts a revoked principal gets a full circuit interval. Unless the design
  prevents it, the worst case for a revocation to reach a circuit is the sum of:
  - the cookie path's acceptance window;
  - the circuit interval;
  - the validation time.
- **Kinds of failure.** R2's questions 2, 6 and 7 need an answer for each kind of failure on each path.
  What the framework does today:

| Kind | Cookie path (any `OnValidatePrincipal`) | Circuit path (base loop) |
|---|---|---|
| Transient, including retry exhaustion | Leaves `AuthenticateAsync` (C2) | `ForceSignOut`; the loop ends (C5) |
| Cancellation | Leaves `AuthenticateAsync` (C2) | Quiet only for a `TaskCanceledException` carrying the loop's own token; otherwise `ForceSignOut` (C5, K1) |
| Unexpected | Leaves `AuthenticateAsync` (C2) | `ForceSignOut`; the loop ends (C5) |

**K3. `ExpiresUtc` is not an absolute cap under renewal, and "lifetime >= 2 x interval" holds only for
`IssuedUtc` clocks.** This corrects R2:282 and the advisor's unconditional form of the rule (section 4).
- **Renewal moves `ExpiresUtc`.**
  - Any validator that sets `ShouldRenew` moves `ExpiresUtc` to now + the ticket's span, whatever
    `AllowRefresh` and `SlidingExpiration` say (C3).
  - The sliding check also moves an `ExpiresUtc` set at sign-in, unless `AllowRefresh` is false (C3).
  - Of the cases read here, only `SecurityStampValidator` with sliding off keeps the end date (C3).
- **Scope of the 2x relation.**
  - It follows from C3 only for a validator that measures from `IssuedUtc`
    (SecurityStampValidator.cs:138-147) while sliding renewal resets `IssuedUtc`.
  - The renewal comes once half the window has passed, so the interval must not exceed half of it.
  - A validator with another clock needs its own relation.

**K4. 40613.** This corrects the advisor's "add 40613 to the list" (section 4).
- 40613 is in EF's list at both tags (C8). The advisor read the UNVERIFIED mark (R1:340, R2:340-341) as an
  absence.
- EF's SQL Server strategy also treats 40613 as throttling and adds 5 s to every delay (C8). K2's
  arithmetic uses this.
- Conclusions read at v10.0.0 are matched to the shipped version as in section 1.

## 4. Advisor statements withdrawn

These were made in conversation on 2026-11-05 and are not in the repo. They are listed so that nobody
carries them forward. The quotes are paraphrased; the originals were in Turkish.

- "The `OperationCanceledException` at :60 is low impact: an unnecessary error log in a narrow window
  when a circuit closes." See K1.
- "The validator never throws." Transient, cancellation and unexpected failures are defined separately,
  per path (K2).
- "40613 is added to the list; the budget is about a minute." See C8 and K4.
- "Decision 4's bound is written as interval + retry budget." See K2.
- "For an active user to be validated, the cookie lifetime must be at least twice the validation
  interval", stated without conditions. It holds only as in K3.

## 5. Still open after this record

- K1, and the per-kind behaviour in K2.
- Data Protection key-ring read and refresh timing (R2:1200): not read here.
- The host-dependent items (R2:1202-1203).
- The test-dependent items in R2:1205-1208 that C2-C5 do not settle:
  - the rest of the bare-500 path;
  - a re-executed POST on `/Error`;
  - undecryptable antiforgery;
  - the H1 header interaction;
  - `GET` and `POST` on `/status/{0}`.

## Sources

Read at `v10.0.11` and compared with `v10.0.0`.

- dotnet/aspnetcore:
  [RevalidatingServerAuthenticationStateProvider.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Circuits/RevalidatingServerAuthenticationStateProvider.cs),
  [ServerAuthenticationStateProvider.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Endpoints/src/DependencyInjection/ServerAuthenticationStateProvider.cs),
  [AuthenticationStateProvider.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Authorization/src/AuthenticationStateProvider.cs),
  [CircuitFactory.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Circuits/CircuitFactory.cs),
  [CircuitHost.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Circuits/CircuitHost.cs),
  [ComponentHub.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/ComponentHub.cs),
  [ServerRazorComponentsEndpointConventionBuilderExtensions.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Builder/ServerRazorComponentsEndpointConventionBuilderExtensions.cs),
  [ServerComponentsEndpointOptions.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Components/Server/src/Builder/ServerComponentsEndpointOptions.cs),
  [CookieAuthenticationHandler.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Security/Authentication/Cookies/src/CookieAuthenticationHandler.cs),
  [CookieAuthenticationOptions.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Security/Authentication/Cookies/src/CookieAuthenticationOptions.cs),
  [CookieValidatePrincipalContext.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Security/Authentication/Cookies/src/CookieValidatePrincipalContext.cs),
  [PropertiesContext.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Security/Authentication/Core/src/Events/PropertiesContext.cs),
  [AuthenticationHandler.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Security/Authentication/Core/src/AuthenticationHandler.cs),
  [AuthenticationService.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Http/Authentication.Core/src/AuthenticationService.cs),
  [SignInManager.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Identity/Core/src/SignInManager.cs),
  [SecurityStampValidator.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Identity/Core/src/SecurityStampValidator.cs),
  [IdentityBuilderExtensions.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Identity/Core/src/IdentityBuilderExtensions.cs),
  [IdentityServiceCollectionExtensions.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Identity/Extensions.Core/src/IdentityServiceCollectionExtensions.cs),
  [UserManager.cs](https://github.com/dotnet/aspnetcore/blob/v10.0.11/src/Identity/Extensions.Core/src/UserManager.cs)
- dotnet/efcore:
  [SqlServerTransientExceptionDetector.cs](https://github.com/dotnet/efcore/blob/v10.0.11/src/EFCore.SqlServer/Storage/Internal/SqlServerTransientExceptionDetector.cs),
  [SqlServerRetryingExecutionStrategy.cs](https://github.com/dotnet/efcore/blob/v10.0.11/src/EFCore.SqlServer/SqlServerRetryingExecutionStrategy.cs),
  [ExecutionStrategy.cs](https://github.com/dotnet/efcore/blob/v10.0.11/src/EFCore/Storage/ExecutionStrategy.cs)
- dotnet/runtime:
  [AsyncTaskMethodBuilderT.cs](https://github.com/dotnet/runtime/blob/v10.0.11/src/libraries/System.Private.CoreLib/src/System/Runtime/CompilerServices/AsyncTaskMethodBuilderT.cs),
  [TaskAwaiter.cs](https://github.com/dotnet/runtime/blob/v10.0.11/src/libraries/System.Private.CoreLib/src/System/Runtime/CompilerServices/TaskAwaiter.cs)
- CSP3 and `X-Frame-Options`: [WebKit r244589](https://trac.webkit.org/r244589),
  [Mozilla bug 1024557](https://bugzilla.mozilla.org/show_bug.cgi?id=1024557)
