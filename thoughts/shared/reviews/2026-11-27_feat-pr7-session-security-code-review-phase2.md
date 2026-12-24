Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 2
Range: 10fc45f6e871705b3ca606ae6c74a07426ee999f..6e13500b5efae00f76f3a8fb77d354a1cf64eecc
Head: 6e13500b5efae00f76f3a8fb77d354a1cf64eecc

## Findings

### How this review was done

- `plan:N` is line N of the plan at HEAD (blob 7bbf552, per the caller). Every other file:line is the file at
  HEAD as I read it.
- Read in full:
  - the eight changed files;
  - the Phase 1 code that Phase 2 calls: SessionVerdictService.cs, SessionTimes.cs, SessionPrincipal.cs and
    CookieSignInService.cs;
  - the fixtures the tests use: SessionTestHost.cs, SessionTimeProvider.cs, SessionReaderControl.cs,
    ControllableSessionStateReader.cs, CapturingLoggerProvider.cs, EnvanexWebApplicationFactory.cs and
    SessionSettingPins.cs;
  - Program.cs, Error.razor, NotFound.razor, Routes.razor, appsettings.json and
    RevalidatingIdentityAuthenticationStateProvider.cs.
- Read in part:
  - the plan: :1-785, :787-1549 and :2595-2749;
  - SessionVerdictServiceTests.cs:225-305 and :570-729;
  - IdentitySeeder.cs:110-160;
  - plan review r14, and Phase 1's first code review and its r2.
- Grep:
  - for other controllers in the test assembly (there are none);
  - for loggers and EventIds in src/Envanex.Web;
  - for the analysis settings (Directory.Build.props:7-9);
  - for the email prefixes in Sessions/.
- Learn:
  - `CancellationTokenSource.Cancel`: "Callbacks are executed synchronously in LIFO order.";
  - `CancelAsync`;
  - CA1822.
- No shell.
  - I built, ran, diffed and mutated nothing.
  - The commit, its file list and its diff are the caller's output, taken as given.
  - Where I describe framework behaviour "by reading", that is my reading of the ASP.NET Core and TestHost
    source from memory, not a record, and it is UNVERIFIED.
- The human's decisions: H1, H2, H8, H9, H17, H18 and H23 bear on Phase 2 and bind as recorded.
  - Nothing here moves `I + δ`, the cap or G = 0.
  - No finding loosens #16 or any other deploy gate.

### Summary

- **The production code** implements behaviours 1-7 and the planned signatures (F1). One comment over-claims
  when the check runs (F2, R1).
- **The tests.** All 22 planned names exist; with the two theories that is 26 cases. The CookieSchemeOptionsTests
  case exists too. Each asserts what its plan entry asks, under the shared-host and request rules (F3).
- **Item 1.** The three additions hold under the plan's rules and weaken nothing. Two of them add claims the plan
  should record (F4).
- **Item 2.** No fixture signals that an aborted request's pipeline has finished. Learn's LIFO callback order lets
  the absence check catch a regression that rejects or reports the abort synchronously. It cannot catch a
  regression that swallows the abort and accepts the principal. The plan should record this (F5, P1). The
  case's two `ShouldBeAssignableTo` calls lack the null check that Phase 1 established (F5, R2).
- **Item 3.** The controller matches the plan's signature. `Request.Path` is Learn's documented CA1822 fix (F6).
- **Item 4.** The coder's report is not evidence. F7 lists which UNVERIFIED premises the committed tests settle
  once the tester's record exists.

### F1 - The production code against Phase 2's Files, Signatures and behaviours - correct

- **Signatures** (plan:1351-1363):
  - The class, its four-parameter constructor (SessionCookieValidator.cs:29-41) and `ValidatePrincipalAsync`
    (:49) match.
  - `ValidateCookiePrincipalAsync` resolves the validator from `context.HttpContext.RequestServices`
    (EnvanexAuthenticationEvents.cs:82-83) and is wired at :58.
  - The constructor guards only the `IOptions` it dereferences, as SessionVerdictService.cs:40-41 does.
- **Behaviour 1** (plan:1381): one clock read (:62), `CheckLocally` (:63), and a non-`Valid` verdict rejects with no
  store access (:65-69).
- **Behaviour 2** (plan:1382): when `now < DueAt(ValidatedAt)`, it returns without setting `ShouldRenew` (:71-75).
- **Behaviour 3** (plan:1383-1385): `CheckAsync(principal, latestVerdictAt: null, RequestAborted)` (:79).
  `ApplyBefore = min(t_c + δ, cap)` comes from SessionVerdictService.cs:108-111.
- **Behaviour 4** (plan:1386-1391): one clock read after the await (:83).
  - A `Valid` read before `ApplyBefore` is applied with `new SessionTimes(StartedAt, check.ValidatedAt)` and
    `ShouldRenew = true` (:85-92).
  - A `Valid` read at or after `ApplyBefore` becomes `LifetimeExceeded` when `appliedAt >= EndsAt`, and
    `DeadlineExceeded` otherwise.
  - Every other verdict passes through unchanged (:94-101).
- **Behaviour 5** (plan:1392-1395): `RejectPrincipal`, then `SignOutAsync(Cookie)`, then Information 3101 with the
  user id (null when it cannot be read) and the verdict (:107-124).
- **Behaviours 6-7** (plan:1396-1400):
  - The validator has no catch, so the request's `OperationCanceledException` (SessionVerdictService.cs:165-170)
    propagates.
  - A store failure arrives as `StoreFailed`, which is a verdict.
- **JwtAuthenticationExtensions.cs:**
  - `ExpireTimeSpan = sessionOptions.IdleTimeout`, taken from the instance the guard checked (:90);
  - `SlidingExpiration` stays true (:91);
  - `AddSingleton<SessionCookieValidator>()` (:49);
  - no `TimeProvider` line and no contingency line (:76-102).
- **Clean on the review checklist:**
  - The validator is a singleton with readonly fields, and every dependency is a singleton.
  - No Infrastructure type, no seam in src (H2), no exception for an expected failure, and no missing await or
    token.
- **The renewal's `ValidatedAt` never falls below `StartedAt` or the principal's own `ValidatedAt`.** Both are whole
  seconds at or before `now`, and `t_c >= now`.

### F2 - EnvanexAuthenticationEvents.cs:15-16 - the remark over-claims when the session check runs - low, required (R1)

- It says the check is "raised as the cookie scheme's `OnValidatePrincipal` on every request that carries the
  auth cookie."
- The handler does not raise it for an expired auth cookie.
  - `Cookie_IdleLongerThanTheIdleTimeout_ShouldBeIgnored` asserts exactly that: a request carrying an expired
    cookie makes no read and writes no 3101 (CookieSessionRevalidationTests.cs:285-288).
  - By reading, a cookie the handler cannot unprotect never reaches it either. That half is UNVERIFIED.
- A re-executed request raises it once per authentication pass, not once per request (H8, plan:1402-1409). The two
  re-execution cases assert two reads (:544, :561).
- SessionCookieValidator.cs:8 already says "once per authentication pass", so the two classes now disagree.
- Phase 1's code review (R1) set the precedent: a factual error in prose is a required change.

### F3 - The tests against Phase 2's Tests to add - present and as planned

- **Names.** All 22 names in plan:1432-1532 exist. With the theories (four revocations, two hub paths) they make 26
  cases. CookieSchemeOptionsTests.cs:77-88 matches plan:1536-1537.
- **The shared-host and request rules** (plan:1224-1267) hold:
  - `InitializeAsync` resets the host (:75-79).
  - The class uses one email prefix, `cookie-session-`, and the lockout case has a user of its own (:182).
  - Every request accepted with a signed-in principal goes to `/favicon.png`. Every page request is a rejected
    one.
  - The two re-execution cases run on hosts of their own, disposed by `await using` (:534, :551).
  - Instants come from `host.Clock` and spans from `host.Options`.
  - Every advance is a whole second under H17's values.
  - Every scope a test opens is disposed, and no access token is used.
- **The keep-alive** (:914-948):
  - It checks `n >= 1` and `longest gap <= T - 1 s` before it sends.
  - With H17's values, the at-cap case sends 47 requests (46 gaps of 900 s and one of 901 s). Each span case sends
    46 (21 gaps of 920 s and 25 of 919 s). Both match plan:1446-1447 and :1488-1489.
  - Its conditions are checked with `ConditionNotMet`: `I >= 3 s` (:219), `δ >= 2 s` (:958) and `I + δ < L`
    (:735).
- **Mutations.** By reading, each of M7-M11 (plan:2614-2618) turns its named test red, at :115/:119, :167, :249,
  :708 and :95. M10 also turns the deadline case red (r14 O3). UNVERIFIED until S2's logs exist.

### F4 - Item 1: the three additions - each holds and none weakens its case

**(a) The idle control (:266-276).**
- It follows the rules:
  - the accepted request goes to `/favicon.png`;
  - the user is the case's own;
  - both instants are built from `signedInAt` and `IdleTimeout`.
- It strengthens the case.
  - Without the control, the final 302 could come from a cookie value that was malformed or never replayed.
  - With it, the same value is shown alive, due and renewed one second inside the idle timeout. So the expiry is
    what turns it away at `T + 1 s`.
- The decisive assertions are unchanged: a 302 to `/login`, no further read and no 3101 (:285-288).
- It has an unstated condition: the control is due only if `T >= I + 1 s`. OQ-3's `T > 2I` implies it (O4).
- The plan should record this addition. plan:1454 names the case and gives no construction (P2).

**(b) The renewal's `IssuedUtc` and `ExpiresUtc` (:145-147).**
- It holds.
  - By reading, the handler stamps the refresh with its own clock read during the request.
  - The clock does not move during the request.
  - The ticket format keeps whole seconds, and `checkStart` is one.
- It strengthens the case. Two claims are now tested, not only argued:
  - behaviour 4's "the renewal moves `IssuedUtc` and `ExpiresUtc`" (plan:1388-1389);
  - Session policy's `ExpiresUtc = now + IdleTimeout` (plan:665-667).
- For the record: `IssuedUtc` is the instant of the renewing request. It equals the check start here only because
  nothing advances the clock during the request.
- The plan should record this addition (P3).

**(c) The arming cases' control (:707, :765) and `Disarm()` in `finally` (:723, :782).**
- The control cannot fail falsely.
  - The clock reaches its target only if some read took the trigger, and the test's own reads go to `host.Clock`,
    which takes none.
  - In correct code the validator's application-time read takes the trigger.
- It shows only that some read took the advance, not which one. The plan's argument about any other reader
  (plan:1503-1505, :1522-1525) still carries that.
- `Disarm` runs before `ReleaseAsync`, mirroring `ResetAsync` (SessionTestHost.cs:120-125).
- Recording this is optional (P4).

### F5 - Item 2: the aborted-request case (:398-441)

**No fixture signals that an aborted request's pipeline has finished.** By reading:
- The client gets no response.
- The app's session loggers write nothing for the request in correct code. The only Web EventIds are 3001-3003
  and 3101 (Grep).
- `Microsoft.AspNetCore` categories are filtered at Warning (appsettings.json:39), so the host's request-end record
  never reaches `CapturingLoggerProvider`.
- Nothing in `SessionTestHost` wraps the pipeline.

The absence checks at :433-435 therefore run once the read has ended. The comment at :430-432 says so.

**What still orders them:**
- Learn says `Cancel` runs callbacks "synchronously in LIFO order".
- The fixture registers its wait on the read token inside the reader call at SessionVerdictService.cs:151. The
  check's `read.WaitAsync(readToken)` registers after it, at :157. So the abort reaches the check's wait first.
- The fixture's wait (SessionReaderControl.cs:291) is reached second, and it is what completes `read.Completion`
  (:255-257).
- So if the check's continuation runs inline through the validator, a regression that rejects (3101) or reports
  (3002) the abort synchronously logs before `read.Completion` completes, and the case catches it.
- Whether the continuation runs inline is UNVERIFIED. The usual behaviour is inline, on a completing thread that
  has no synchronization context and enough stack.

**Residual risk:**
- **(i)** The case cannot fail falsely.
- **(ii)** It misses a regression whose 3101 or 3002 follows a genuine asynchronous yield. It also misses one on a
  run where the runtime schedules the continuation instead of inlining it.
- **(iii)** Whatever the timing, it misses a regression that swallows the request's `OperationCanceledException`
  and accepts the principal.
  - Such a regression logs nothing, and the token is still cancelled (:427).
  - So behaviour 6's "propagates" is reached at the validator but not shown there. Phase 1 shows it for
    `CheckAsync` only.
  - Under that regression, an aborted request with a due cookie would reach its endpoint, server-side, with a
    principal nothing checked.

**Where the plan should record it (P1):**
- In the case's entry (plan:1461-1464).
- Against row 17's per-branch rule (plan:99), the planner should choose between two options:
  - record the validator's propagation as reached but not observed, with its reason;
  - add a test-only observation, added in `SessionTestHost` as the throw controller is. Examples are an outermost
    test middleware, or a recording endpoint.

**R2 - :422 and :428 - `ShouldBeAssignableTo` without a preceding null check - low, required.**
- `exception` (:421) and `outcome` (:425) are nullable.
- This suite's own records show that `ShouldBeAssignableTo` passes on null.
  - Under M3, the abandoned-read case stayed green.
  - M3-rerun turned it red only at the `ShouldNotBeNull` that was added (plan:2607, :2611).
  - f20b8c1 then added that check at every such site in Phase 1 (SessionVerdictServiceTests.cs:595-596, :656-659).
- By reading, no src change can make either value null here, so both are controls. The change is for consistency,
  and so that the two messages are actually enforced.

### F6 - Item 3: SessionTestThrowController.cs:15-23 - matches the plan's signature

- **Shape.** It matches plan:1372-1376 point by point:
  - the route is `session-test/throw`;
  - the class is `public sealed` and derives from `ControllerBase`;
  - the action is `[HttpGet] public IActionResult Throw()`;
  - the action throws `InvalidOperationException`;
  - the route is outside `/api`.
- **The CA1822 workaround.** Using `Request.Path` makes the body use instance data. Learn gives "use 'this'/'Me' in
  the method body" as a fix for CA1822. Nothing is suppressed, and the comment at :18-19 gives the reason.
- **Effects.**
  - The path is test data.
  - The logs case reads only the validator's and verdict service's categories (:846), so the exception handler's
    own log does not affect it.
  - The test assembly holds no other controller (Grep).
- **UNVERIFIED:** that CA1822 fires here under `latest-recommended` with `TreatWarningsAsErrors`
  (Directory.Build.props:7, :9), and that MVC skips static actions. A scratch build settles the first. Neither
  changes the verdict.

### F7 - Item 4: the validation report, and the premises the tests settle

- **The coder's report is narrative.**
  - It elides the restore and build lines. CLAUDE.md requires raw output, not narration.
  - So none of these are evidence until the tester's /gate record shows them:
    - the build with 0 warnings;
    - the filter counts 79, 19, 14 and 7;
    - `dotnet format` exit 0;
    - the full run's 155/169/516 and the 1 m 16 s.
  - The format failure and its whitespace-only fix both predate the commit.
- **Settled by the committed tests,** once that record shows them green:
  - The DI `TimeProvider` reaches the cookie options with no contingency line (plan:1332-1337): :83-98.
  - The application part is discovered (plan:1343-1344): :559. A 404 there would fail the case.
  - TestServer raises `RequestAborted` on a client cancellation (plan:1463-1464): :425 and :427. The clock never
    moves in that case, so only `RequestAborted` can cancel the linked token.
  - The re-execution counts (plan:1407-1409): :544 and :561.
  - Z1's renewal and clearing on `/favicon.png` (plan:1241-1245): :139, :208, :455, :508 and :940; clearing at
    :824.
  - r14's claim that the H23 test passes, Phase 2's half: :728-785.
  - `/Error` stays reachable (plan:1396-1398): :394.
  - Deletion while serving's cookie row (plan:715): the theory's `Deletion` row.
- **Still open:**
  - M7-M11, waiting on S2's logs;
  - that no other reader takes the armed advance;
  - the TestHost ordering behind the request rule;
  - F5's inlining;
  - O1 and O2.

### Observations (no change required)

- **O1 - Re-executed passes and the final cookie (H8 with G = 0).** By reading, and UNVERIFIED:
  - Each pass's handler writes its renewal when the response starts, and the earlier pass's callback runs last.
  - The exception handler's `Response.Clear()` removes headers already written, but not those callbacks.
  - So in one re-executed response, the earlier pass's renewal can follow the later pass's clearing header.
  - The Session bound still holds, because each renewal's `V` comes from its own read. G = 0 holds per pass, not
    per response. ADR 0009 could say so.
- **O2 - The renewal's span.** By reading, and UNVERIFIED:
  - A renewal sets `ExpiresUtc` to now plus the ticket's own `ExpiresUtc - IssuedUtc`, not `ExpireTimeSpan`.
  - So JwtAuthenticationExtensions.cs:81-85 and Session policy (plan:665-667) hold only for cookies issued under
    the current `IdleTimeout`.
  - Phase 1's 14-day cookies already carried session claims, and so would a cookie issued before a later
    configuration change. Either kind keeps its old span until its cap.
  - The cap bounds the effect.
  - Reading `CookieAuthenticationHandler.RequestRefresh` at the pinned version settles it.
- **O3 - The unreadable principal on the cookie path has no Phase 2 case of its own.**
  - It shares :65-69 with `LifetimeExceeded`, which the at-cap case reaches; M9 covers that branch.
  - The null user id that its 3101 carries (:104-105) is not asserted.
  - The Rollback note's "rejected once" (plan:2643-2644) rests on Phase 1's verdict-level test plus that shared
    branch.
- **O4 - Implicit conditions that no `ConditionNotMet` checks.**
  - The assertion at :115 needs `T >= 2I - 2 s`, so that the framework's own sliding renewal does not fire at
    `I - 1 s`.
  - :587 needs `δ >= 2 s`.
  - The idle control needs `T >= I + 1 s`.
  - OQ-3 implies all three, and H17 meets them.
- **O5 - The Phase 2 db-review comes first.** It is due before Phase 2's tester (plan:527), with H20's DBR-1
  inputs (plan:575-577).

### UNVERIFIED claims and what settles each

- **The commit and its diff:** the caller's output, taken as given.
- **The coder's build, format and test results:** the tester's /gate record.
- **M7-M11 red:** S2's logs.
- **That an expired cookie never reaches the validator:** the idle case, green in that record.
- **That an unreadable cookie never reaches it:** reading `CookieAuthenticationHandler.ReadCookieTicket`.
- **That `SignOutAsync` stops this pass's sliding refresh, as the comment at SessionCookieValidator.cs:111-112
  says:** reading `FinishResponseAsync` at the pinned version. No test makes a rejection at a moment when the
  framework's own sliding renewal fires.
- **Inlining on the abort path:** an S2 mutation that rejects on the abort, run more than once.
- **O1 and O2:** as each states.
- **CA1822, and MVC's handling of static actions:** a scratch build.
- **`ShouldBeAssignableTo` on null:** plan:2607 and :2611, or Shouldly 4.3.0's source.

## Required changes

**Code.** Both are low severity, comment and test only. A re-review needs to read only these hunks.

- **R1 - EnvanexAuthenticationEvents.cs:15-16.** Restate when the check runs.
  - What it must say: once per authentication pass whose auth cookie the handler reads as an unexpired ticket;
    an expired or unreadable cookie never reaches it.
  - One possible wording: "raised as the cookie scheme's `OnValidatePrincipal` once per authentication pass whose
    auth cookie the handler reads as an unexpired ticket; an expired or unreadable cookie never reaches it."
  - Comment only.
- **R2 - CookieSessionRevalidationTests.cs:422 and :428.** Add a null check before each
  `ShouldBeAssignableTo<OperationCanceledException>`.
  - At :422 the check is `exception.ShouldNotBeNull(...)`, and at :428 it is `outcome.ShouldNotBeNull(...)`.
  - Each takes the message of the line it guards.
  - Follow SessionVerdictServiceTests.cs:595-596 and :656-659.

**Plan.** These go to the planner's next revision, which the plan-reviewer reads.

- **P1 (required) - plan:1461-1464 and row 17 (plan:99).** Record four things:
  - The case checks its absences once the read has ended.
  - Learn's LIFO order is why that catches a regression that rejects or reports the abort synchronously.
  - Whether the continuation runs inline stays UNVERIFIED.
  - The case does not show behaviour 6's propagation at the validator (F5 (iii)).
  Then decide whether that branch is recorded as reached but not observed, with its reason, or gets a test-only
  observation. An S2 mutation row is optional.
- **P2 (recommended) - plan:1454.** Record the idle case's construction, with its condition `T >= I + 1 s`:
  - the cookie value is replayed with `CreateClientWithAuthCookie`;
  - the control request at `S + T - 1 s` on `/favicon.png`: it is accepted, is due, reads once and renews;
  - the original value at `S + T + 1 s` on a page: it answers 302 to `/login`, with no read and no 3101.
- **P3 (recommended) - plan:1436-1438.** Record two more assertions: the renewed `IssuedUtc` is the renewing
  request's instant, and the renewed `ExpiresUtc` is that instant plus `IdleTimeout`.
- **P4 (optional).** Note F4(c), together with r14 O2's update to plan:229.
