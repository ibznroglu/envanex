Verdict: APPROVED
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..9537076d33502a2a78622778ba6acfa211734021
Head: 9537076d33502a2a78622778ba6acfa211734021

## Findings

### How this re-review was done

- `plan:N` is line N of the plan at HEAD (blob 9425486a, per the caller). Every other file:line is that file
  at HEAD as I read it.
- **The plan, as read:**
  - the caller's raw diff HEAD~1..HEAD;
  - lines :1-110, :200-239, :355-1647 and :2589-2765;
  - Grep for `AdvanceOnNextRead`, `propagat`, `direct case`, `RealTimeBound` and `S2`, and for any raw-output
    rule.
- **Records:** the Phase 2 code review in full, and r14 in full.
- **Code at HEAD, read in full:**
  - EnvanexAuthenticationEvents.cs, SessionCookieValidator.cs, JwtAuthenticationExtensions.cs and
    SessionVerdictService.cs;
  - SessionTestHost.cs, CookieSessionRevalidationTests.cs, SessionReaderControl.cs,
    ControllableSessionStateReader.cs, SessionPrincipalFactory.cs and CapturingLoggerProvider.cs;
  - Directory.Packages.props, Directory.Build.props, global.json, and the Web and IntegrationTests csproj files.
- **Grep:**
  - src, for any other configuration of the cookie scheme (`ConfigureApplicationCookie`, `EventsType`,
    `CookieAuthenticationOptions`, `AddIdentity`);
  - tests, for `PostConfigure`, `Configure<CookieAuthenticationOptions>` and `.Events =`;
  - Program.cs, for the middleware order.
- **Learn, fetched:**
  - `CancellationTokenSource.Cancel`;
  - the `CookieValidatePrincipalContext` constructors;
  - `HttpContext.RequestAborted` and `HttpContext.RequestServices`;
  - `CookieAuthenticationOptions.Events` and `AuthenticationSchemeOptions.EventsType`;
  - `CookieAuthenticationEvents.ValidatePrincipal`;
  - `dotnet package list`, and its .NET 10 restore note;
  - `ClaimsPrincipal` (the class page and `Clone`).
- **No shell.**
  - I built, ran, mutated and queried nothing.
  - The hashes, blobs and diff, and the package-list output of 2026-11-27, are the caller's, taken as given.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.
- The human's decisions bind as recorded.
  - Nothing here re-decides H24 to H27.
  - Nothing here loosens #16 or any other deploy gate, or approves a deploy.

### 1. The Phase 2 code review's plan items

**P1 (required) - met.** The review asked for four records and a decision (code review :331-337).
- **The absences are checked once the read has ended:** plan:1510-1511. This matches the committed case
  (CookieSessionRevalidationTests.cs:425-435).
- **LIFO:** plan:1511-1514.
  - Learn's `Cancel` remarks: "Callbacks are executed synchronously in LIFO order."
  - Both waits are registered on `readSource.Token` (SessionVerdictService.cs:149).
  - The fixture registers its wait inside the reader call (SessionReaderControl.cs:291, reached from
    SessionVerdictService.cs:151 through :255).
  - The check registers its wait afterwards (:157).
- **The inline continuation stays UNVERIFIED:** plan:1514-1515.
- **Propagation at the validator is not shown:** plan:1515-1517, which is F5 (iii).
- **The decision:** a test-only observation, made as a direct test of the event (plan:1518-1555), as H24
  decides (plan:465-471).
  - The Reason cell (plan:484) says how this differs from the review's example: it adds no `SessionTestHost`
    member.
  - "met" is H24's own word.
- **Where it is recorded:**
  - Row 17 (plan:99) now names the new case for behaviour 6.
  - S2 gains the row that the review called optional (plan:2710; H25).
  - The P1 row's Where and Tests cells point at exactly these places.

**P2 - met.** plan:1495-1499 records the construction the review asked for (code review :338-341). It matches
CookieSessionRevalidationTests.cs:256-289 point by point:
- The sign-in's value (:262) is replayed with `CreateClientWithAuthCookie` (:269, :282).
- The control request at `S + T - 1 s` (:267) goes to `/favicon.png`. It answers 200 and renews (:272-273), and
  reads once (:276).
- The same value at `S + T + 1 s` (:280) goes to a page. It answers 302 to `/login` (:285-286), with no further
  read (:287) and no 3101 (:288).
- The condition `T >= I + 1 s` is stated. "Which the keep-alive's `T > 2I` implies" holds in whole seconds:
  `T >= 2I + 1 s >= I + 1 s`.

**P3 - met.** plan:1475-1479 matches :145-147: `IssuedUtc == checkStart`, and
`ExpiresUtc == checkStart + IdleTimeout`.
- "The renewing request's instant" is F4(b)'s wording. It equals the check start here only because nothing
  advances the clock during the request.
- "Tested, not only argued" is claimed for this case's cookie, which was issued under the current
  `IdleTimeout`. It takes no position on the code review's O2, which H26 leaves open.

**P4 - met.** plan:229's added sentences carry F4(c) (code review :160-168).
- They match :701/:707/:723 and :759/:765/:782.
- By Grep, these two cases are the only places in the tests that arm `AdvanceOnNextRead`.
- plan:1587 and :1602 are the plan's only entries that arm it, so "both arming cases" is exact.

**R1 and R2** are recorded only as code changes for the fix turn (plan:458-459). The new case cites R2 only as
the precedent for its null check (plan:1541-1542).

### 2. Re-review r14's O1 and O2

**O1 - met.** plan:452's Reason cell now states the two differences that r14 named (r14:289-290).
- The bullets match the cell:
  - plan:675 reads "each due request's read observes the rows R changed";
  - plan:681 reads "observes the rows R changed".
- The Lemma keeps r13's "the rows it changed" (plan:667). The cell does not claim to change it.

**O2 - met.** plan:229's note does two things, which are the two stale parts r14 named (r14:305-309):
- it withdraws "armed only by";
- it extends the singular "a host of its own for the arming test" to both cases.

(b)'s conclusion stays true:
- the deadline case's own request is rejected (plan:1603), and a rejected request starts no run
  (plan:1287-1288);
- `ResetAsync` disarms first (SessionTestHost.cs:120-125).

### 3. H24 to H27

- Each is recorded once (plan:465-480).
- Each is cited where it governs: rows P1-P4, row 17, plan:229, :452, :607, :1478, :1499, :1517, :1519 and
  :2710.
- Applying them breaks no rule the plan states.

**H24.**
- The new case sends no request, so the session-host request rule (plan:1275-1306) has nothing to bind.
- It sets no provider state, so the run-await rule (plan:1308-1340) has nothing to bind either.
- It moves no clock, takes its instant from `host.Clock` and its span from `host.Options`, and disposes its
  scope (plan:1263-1273).
- It adds no `src/` member (plan:1141-1142).
- H24's two verification asks are met at plan:1529-1537 and :1547-1555 (section 4).

**H25.**
- S2 gains one row. Its expected red is the new case alone, and its Observed is `pending` (plan:2710; H21,
  plan:400-404).
- Its ID names its log, `mutations/S2-abort.txt` (plan:2690).

**H26.**
- P2 to P4 and r14's O1 and O2 are taken (sections 1 and 2).
- The code review's O1 and O2 stay open (plan:459-460, :475-477).

**H27.** See section 6.

### 4. The new case (plan:1518-1555) - holds, and needs nothing besides the test

**Setting.**
- The class's user exists after `EnsureClassUserAsync` (:896-903).
- `InitializeAsync` clears that user's records (:75-79; SessionReaderControl.cs:43-58).
- `SessionPrincipalFactory` makes no session-state read (SessionPrincipalFactory.cs:27-36). The event's read is
  therefore the user's call 1.
- With `StartedAt = ValidatedAt = now - I`:
  - the validator's one clock read is `now` (SessionCookieValidator.cs:62);
  - the local check passes: neither time is later than `now`, and the cap `now - I + L` is after it
    (SessionVerdictService.cs:64-71);
  - `now` is not before `DueAt(now - I) = now`, so the principal is due (SessionCookieValidator.cs:71).
- `ApplyBefore` is after `now` (SessionVerdictService.cs:108-118, :127-132).
- The deadline source runs on the fake clock, which nothing advances (:134).
- The implicit condition `I < L` is O5.

**Wiring (H24): verified.**
- In src, the cookie scheme's events are set only at JwtAuthenticationExtensions.cs:101, inside
  `AddCookie("Envanex.Cookie", ...)` (:76-102; EnvanexAuthenticationSchemes.cs:18).
- Nothing sets them another way:
  - no `EventsType`;
  - no `ConfigureApplicationCookie`;
  - `AddIdentityCore`, which registers no Identity cookie scheme (IdentityInfrastructureExtensions.cs:36-39);
  - no cookie options configured by the tests (Grep).
- The events are a plain `CookieAuthenticationEvents` (EnvanexAuthenticationEvents.cs:55-59):
  - `ValidatePrincipal` is the base virtual method (Learn: "Invoked to validate the principal");
  - `OnValidatePrincipal` is `ValidateCookiePrincipalAsync` (:58, :82-83).
- `Cookie` returns a new instance per call. Reading "the `Events` of those options", as the plan does, is what
  reaches the instance that the scheme holds.

**Order.** In this case the order is deterministic, not raced. The event runs synchronously on the test thread
up to the check's await:
1. the validator (SessionCookieValidator.cs:49-79);
2. `CheckAsync`, which has no await before :157;
3. `ReadInOwnScopeAsync` (:250-255);
4. the reader control, which records and signals the call (SessionReaderControl.cs:219-231, :287) and
   registers its wait (:291);
5. back at :157, which registers the check's wait.

So both waits exist before `ValidatePrincipal` returns its task.
- `WaitForCallAsync(1)` then completes at once, and gives H24's "only after its own user's read has started".
- The checks follow the task, so nothing in this case depends on LIFO.

**Bound.**
- `RealTimeBound` is the class's own (:56).
- A `TimeoutException` is not an `OperationCanceledException`, so it fails the OCE check, as H24 asks.
- The bound is reachable. A validator that handed `CheckAsync` a token other than the request's would leave the
  read hung until the bound fires.

**Outcome, in correct code.**
- The cancel reaches `readSource`, which links the request's token (SessionVerdictService.cs:139).
- The check's wait ends and :165-170 rethrows. The validator has no catch (SessionCookieValidator.cs:79), so the
  task ends with that OCE.
- The recorded token is the linked one (ControllableSessionStateReader.cs:25-26; SessionReaderControl.cs:219).
- No 3101 is written, because `RejectAsync` (:107-116) is not reached.
- No 3002 is written, because SessionVerdictService.cs:189 is not reached.

**Evidence.** "Whatever this path logs has been logged by then" holds at HEAD.
- Every log on the path is written before its method returns or throws (SessionCookieValidator.cs:115;
  SessionVerdictService.cs:181-192, :205).
- The read's late end logs nothing: `ObserveFault` only reads `Exception` (:233-238), and the read's `finally`
  only disposes (:257-261).
- That end can trail the task. The next case's reset awaits it (SessionReaderControl.cs:53-57, :203), so nothing
  reaches a later case.

**Context premise (H24): verified line by line.**
- SessionCookieValidator.cs:53, :79, :83-101 and :107-116.
- EnvanexAuthenticationEvents.cs:83.
- SessionVerdictService.cs:165-170 and :252-253.
- JwtAuthenticationExtensions.cs:49.
- SessionTestHost.cs:84-87.
- Learn:
  - `RequestServices` and `RequestAborted` are both `{ get; set; }`;
  - the four-argument constructor applies to aspnetcore-10.0;
  - its ticket "Contains the initial values for identity and extra data".

**What it needs.** No file, fixture member or signature besides the test itself.
- Already in the code: `RealTimeBound`, `EnsureClassUserAsync`, `RejectionsFor` and `Carries` (:979-980,
  :862-863), `SessionPrincipalFactory`, `Hang` and `WaitForCallAsync`.
- From the shared framework that the test project already uses: `DefaultHttpContext`
  (SchemeSelectionTests.cs:69), `AuthenticationTicket`, `IAuthenticationSchemeProvider` and the context type.
- The file is in Phase 2's Files list (plan:1384), and the `Sessions` filter runs the case (plan:1634).

### 5. S2-abort (plan:2710) - holds by reading; Observed stays `pending`

- **The mutation is the regression that F5 (iii) names.**
  - `CheckAsync` throws an OCE only when its caller's token is cancelled (SessionVerdictService.cs:84-87,
    :165-174).
  - So a bare catch and a filtered catch behave alike.
  - The mutation changes behaviour only where `RequestAborted` is cancelled during a due check.
- **The new case goes red at `exception.ShouldNotBeNull`.** That is a Shouldly assertion, not a
  `TimeoutException`, so no H19 question arises.
- **The HTTP case stays green, by reading.**
  - The read's token is cancelled by the abort either way (:427).
  - The read ends through the fixture's own wait (:425, :428).
  - The mutation logs nothing (:433-435).
  - The row adds one premise to F5 (iii): the client side at :421-422, which begins with `ShouldNotBeNull`
    after R2. See O2.
- **No other case cancels a request during a due check.**
  - Every request in the class is awaited before its client is disposed. The ones held in flight are at
    :304-309, :340-352, :495-503, :652-660, :696-705 and :754-763.
  - So "every other case of the run stays green" holds for any filter. See O3.
- **Observed is `pending`,** as H21 and H25 require.

### 6. The resolved EF Core version (plan:607-611) - holds as H27 scopes it

- It records one command and its result, for the `Envanex.IntegrationTests` project at `10fc45f`.
- It excludes every other project and every later commit.
- It agrees with the scope bullet (plan:600-606) and with H20 (plan:397-399):
  - all three name 10.0.11, the version at which `.SqlServer` and `.Design` are pinned
    (Directory.Packages.props:17-18);
  - it claims nothing for `27c0088`, the measured commit.
- No package input changed in b33c09d..HEAD (the caller's file list).
- Learn's synopsis lists `--project`, `--include-transitive` and `--no-restore`. See O4.

### 7. The rest of phases 1 to 5

- The HTTP entry's narrowed fallback (plan:1508-1510) is consistent with the new case.
- The new case's "with no HTTP request" is covered by the class header's "unless a case says otherwise"
  (plan:1467-1469).
- Behaviour 6 (plan:1435-1437), Session policy (plan:697-699) and row 17 (plan:99) now agree that propagation
  at the validator is tested.
- The preamble of the section Revision after Phase 1 (plan:369-371) still describes that revision. This
  revision's changes are recorded in its own section.
- The new entry's line citations are explicitly "read at HEAD".
  - R1 may shift lines in EnvanexAuthenticationEvents.cs.
  - The fix turn's code review therefore reads the citations against 9537076.
- Phase 5 (plan:2589-2682) is untouched and stays true.

### The two questions to judge independently

**Q1 - "its `Principal` still the one it was built with" (plan:1543-1544).**

It is meant to fail on an equivalent replacement.
- `ClaimsPrincipal` derives from `Object` (Learn), and by reading it does not override `Equals`. So the words can
  only mean reference identity.
- A copy fails the check, for example:
  - `Clone()` (Learn: "Returns a copy of this instance");
  - `SessionTimes.ApplyTo`, which returns "A copy" (plan:942-944).

It cannot fail falsely at HEAD.
- The validator reads `Principal` at :53.
- Its only writes to the context are `ReplacePrincipal` (:89), `ShouldRenew` (:90) and `RejectPrincipal`
  (:109).
- All three lie in :83-116, which the plan's premise shows are not reached.

What it guards is that premise, not an outcome a request can see.
- By both readings, the handler awaits the event, and neither reading shows a catch around it. So once the event
  throws, the handler reads neither `Principal` nor `ShouldRenew` (UNVERIFIED).
- The checks that guard what a request sees are therefore:
  - the OCE, which is S2-abort's target;
  - the absence of 3101 and 3002, which a rejection's sign-out and log would leave.
- "Not rejected" alone would pass a write followed by a rethrow. Identity and `ShouldRenew` hold the validator to
  the premise that this path writes nothing to the context.

It should stay.
- It is cheap.
- It cannot fail falsely at HEAD.
- It is the only check on that premise.
- O1 recommends naming what it compares with.

**Q2 - the direct call against the wiring and the version.**

Against Envanex's wiring at HEAD, the direct call reaches the same delegate as the handler (section 4).
- The options are the named instance from the root `IOptionsMonitor`, which
  `CookieOptions_ShouldUseTheHostsTimeProvider` already reads (:91-93).
- The context's members, as the validator uses them, are of the same kind.

What the direct call skips:
- Everything the handler does before the event:
  - reading, unprotecting and expiry-checking the cookie;
  - the sliding check.
- Everything it does after: `NoPrincipal`, refresh, `Success`.
- The abort path reads none of the former. By both readings, none of the latter runs once the event throws.

The version cannot be matched.
- The handler ships in the shared framework (Learn: `Microsoft.AspNetCore.Authentication.Cookies.dll`,
  `Microsoft.AspNetCore.App.Ref v10.0.0`). Nothing in the repository pins it:
  - the packages are at 10.0.11 (Directory.Packages.props:8, :21, :22, :42);
  - the SDK is 10.0.400 with `rollForward: latestFeature` (global.json:3-4).
- A framework-dependent test host takes the shared framework of the machine that runs it, by default the highest
  10.0 patch installed there (UNVERIFIED).
- None of the sources is tied to a release:
  - the human's reading names no release;
  - the advisor's source.dot.net line names none;
  - Learn's source link for `ValidatePrincipal`, dotnet/aspnetcore at 3f1acb5,
    CookieAuthenticationEvents.cs:115, is not tied to one either.

So, for the handler side, "as the cookie handler calls it" rests on Learn's property texts and on readings. It
is UNVERIFIED for the project's runtime.

What settles it:
1. Find the version.
   - Either print the `AssemblyInformationalVersionAttribute` of `typeof(CookieAuthenticationHandler).Assembly`
     from the test host; it carries the source commit.
   - Or run `dotnet --list-runtimes` on the test machine and read the test output's runtimeconfig.json.
2. Then read `CookieAuthenticationHandler.HandleAuthenticateAsync` and
   `AuthenticationHandler<TOptions>.InitializeEventsAsync` at that commit.

No conclusion of the plan depends on it.
- The new case tests the validator's own behaviour.
- The HTTP case covers the real handler path as far as the read's token.

### Observations (no change required)

**O1 - plan:1543-1544: the identity check's comparand.**
- The plan does not say what the principal is compared with.
- Recommended: "`context.Principal`, captured right after the context is built, `ShouldBeSameAs`". That form
  does not depend on whether `AuthenticationTicket` or the context's constructor copies the principal. Learn
  does not say; by reading, neither does.
- The text could also say that the identity and `ShouldRenew` checks guard the premise, not an outcome the
  request sees (Q1).

**O2 - plan:2710: "the HTTP case included".**
- Under the mutation, the server pipeline continues past the validator. The HTTP case then stays green only if
  `GetAsync` still ends with an OCE.
- By reading, it does: HttpClient buffers the content under the client's cancelled token, whatever the server
  does. That is a reading of HttpClient and TestHost, not a record.
- S2-abort's log settles it.
- If the case turned red, it would show the propagation end to end, and plan:1515-1517 would need revisiting.

**O3 - plan:2686-2710: S2's filter.**
- No S2 row names a filter, and "every other case of the run" is only as wide as the filter.
- Because the row names the HTTP case, the filter must include `CookieSessionRevalidationTests`.

**O4 - plan:607-611: `--no-restore`.**
- Learn: "Don't restore before running the command". In .NET 10 the command restores by default otherwise.
- The output therefore comes from the last restore's assets file. Its tie to `10fc45f` assumes that this
  restore ran on `10fc45f`'s package inputs.
- The record has no committed raw output, unlike the DBR-1 facts files, which carry SHA-256s.
- H27 is the human's decision, and the plan states no rule that it breaks.
- A later record would stand on its own if it were:
  - taken without `--no-restore`, or after `dotnet restore`;
  - taken at a named commit;
  - saved under `TestResults/`.

**O5 - plan:1520-1521: an implicit condition.**
- The due principal must be before its cap, so `I < L`.
- The guard allows `I = T = L` (plan:924-926).
- H17's values meet the condition. The code review's O4 treated the same kind of condition as needing no change.

**O6 - plan:1520: "as Phase 3's direct cases use one".**
- This points at code that does not exist at Phase 2's fix turn.
- The pattern at HEAD is CookieSessionRevalidationTests.cs:1055 and SessionVerdictServiceTests.cs:806.

### UNVERIFIED claims and what settles each

- **That the new case is green on Phase 2's code, and red at its null check under S2-abort:** the fix turn's
  Validation (plan:1630-1640) and `mutations/S2-abort.txt`.
- **That the HTTP case stays green under S2-abort (O2):** the same log.
- **That neither `AuthenticationTicket` nor the four-argument constructor copies the principal:** reading both
  at the runtime's commit. O1's wording makes it moot.
- **The handler side:**
  - the context built from `Context, Scheme, Options, result.Ticket`;
  - `await Events.ValidatePrincipal(context)`;
  - `Events` taken from `Options.Events` when `EventsType` is null;
  - nothing read from the context after a throw;
  - the handler's options being the cached named instance.

  All of these are settled by the informational version and the source at that commit (Q2). Behaviour does not
  depend on the last one: every instance the callback builds carries the same delegate.
- **That Learn's LIFO statement for `Cancel` also orders a linked source that is cancelled through its parent:**
  reading `CancellationTokenSource` at the runtime's version.
  - The new case does not depend on it.
  - plan:1514-1515 already makes the HTTP case's conclusion conditional.
- **Where the assets that H27's `--no-restore` command read came from (O4):** the command without
  `--no-restore`, at a named commit.
- **The hashes, blobs, diffs and the output of 2026-11-27:** the caller's, taken as given.

This verdict is on the plan's text. It approves no deploy, and no finding loosens #16 or any other deploy gate.

## Required changes

None.
