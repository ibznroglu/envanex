Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 2
Range: 10fc45f6e871705b3ca606ae6c74a07426ee999f..63c1ac396951c20c49c44db4fc98213c4cd576cb
Head: 63c1ac396951c20c49c44db4fc98213c4cd576cb

## Findings

### How this re-review was done

- **Scope.** The fix commit 63c1ac3 (parent a595857). It answers the Phase 2 code review (NEEDS_REVISION on
  6e13500) with R1, R2 and the H24 case. The rest of Phase 2 stands as that review found it.
- **Citations.**
  - `plan:N` is line N of the plan at HEAD (blob 9425486a, per the caller). Every other file:line is that file at
    HEAD as I read it.
  - The plan's citations into EnvanexAuthenticationEvents.cs were read at 9537076. R1 adds one line after :16,
    so their :55-59, :58, :82-83 and :83 are :56-60, :59, :83-84 and :84 here (r15, section 7). Each still
    points at the member it names.
- **Read in full:**
  - both changed files at HEAD;
  - SessionTestHost.cs, SessionReaderControl.cs, ControllableSessionStateReader.cs, SessionPrincipalFactory.cs,
    CapturingLoggerProvider.cs, SessionTimeProvider.cs, EnvanexWebApplicationFactory.cs and SessionSettingPins.cs;
  - SessionCookieValidator.cs, SessionVerdictService.cs, SessionTimes.cs, SessionVerdict.cs,
    EnvanexSessionOptions.cs and JwtAuthenticationExtensions.cs;
  - the Phase 2 code review, and re-review r15.
- **Read in part:**
  - the plan at :452-483, :1255-1353, :1425-1640 and :2680-2719;
  - SessionVerdictServiceTests.cs:575-665, SqlServerFixture.cs:226-251 and CookieAuthHelper.cs:280-329.
- **Grep:**
  - registrations of `IOptions<EnvanexSessionOptions>` and calls to `Options.Create(` in src and tests;
  - `ISessionStateReader` in src, and "unreadable" in src;
  - "UNVERIFIED", "by reading" and "Learn" in src and tests: none appears in any code comment;
  - tampered or unprotectable cookies in tests: none.
- **Learn, fetched or searched:**
  - `CookieAuthenticationOptions.Events` and `AuthenticationSchemeOptions.EventsType` (aspnetcore-10.0);
  - `AuthenticationHandler<TOptions>`: `Options`, the constructor's `options` parameter, `InitializeAsync` and
    `InitializeEventsAsync`;
  - the `CookieValidatePrincipalContext` constructors (aspnetcore-10.0);
  - `CookieAuthenticationEvents.ValidatePrincipal` and `OnValidatePrincipal`, and the 1.1-only
    `ICookieAuthenticationEvents.ValidatePrincipal`;
  - the options pattern's text on `IOptionsMonitor` and `IOptionsMonitorCache`.
- **No shell.**
  - I built, ran, diffed and mutated nothing.
  - The commits, blobs, name-status and fix diff are the caller's, taken as given.
  - Every runtime claim below is UNVERIFIED and names what settles it.
  - The cookie handler's ASP.NET Core version stays UNVERIFIED, as r15's Q2 found.
- No connection string, password, password hash or security stamp is quoted here.

### Summary

- **R1 (F1)** is met as prescribed, and only comment lines changed.
- **R1's "or unreadable" half (F6, R4).** Held to point B's standard, it states as settled what the prescribing
  review left UNVERIFIED. Its word "unreadable" also names `SessionVerdict.PrincipalUnreadable`, and principals
  with that verdict do reach the check.
- **R2 (F2)** is met.
- **The H24 case (F3)** holds against plan:1518-1555, H24 and the shared-host rules on every point the caller
  listed. The two choices the coder flagged are sound. By reading, S2-abort turns it red at :498 and nowhere else.
- **Point A (F4).** The span is the shared host's own options instance, the one the validator reads.
- **Point B (F5, R3).** The comment at :459-460 states as settled the handler-side identity that r15 left
  UNVERIFIED. The case does not need it.

### F1 - R1, EnvanexAuthenticationEvents.cs:15-17 - met as prescribed; comment lines only

- **The change.**
  - The diff replaces one `///` line with two, inside the `<remarks>` at :14-23.
  - No member, attribute or code line changed.
- **The wording.**
  - :15-17 matches R1's "one possible wording" (code review :320-321) word for word, so it says everything R1's
    "What it must say" asks.
  - It now agrees with SessionCookieValidator.cs:8 ("once per authentication pass").
- F6 weighs one of its halves against the evidence.

### F2 - R2, CookieSessionRevalidationTests.cs:424 and :431 - met

- **Placement and messages.**
  - :424 `exception.ShouldNotBeNull(...)` comes right before :425's `ShouldBeAssignableTo`, with the same message.
  - :431 `outcome.ShouldNotBeNull(...)` comes right before :432's, with the same message.
  - This follows SessionVerdictServiceTests.cs:656-659, which repeats the message, and the adjacency at :595-596.
- **Nothing else in the case changed.**
  - :430's token check stays between :428's await and the guarded pair.
  - The hunk adds exactly the two lines. Its +2 offset comes from the two new using directives at :8 and :10.

### F3 - The H24 case, :447-512, against plan:1518-1555, H24 and plan:1263-1340 - holds

**Setting.**
- **Host.** It uses the shared session host `_host` (:79; SqlServerFixture.cs:238-239), never a host of its own.
- **Scope.** `services.CreateScope()` at :468, in the form of :1126.
  - It is disposed by `using` at the method's end, after the `finally` has released and awaited the read
    (:508-511).
  - r15 O6 is moot here: the case follows the class's own pattern at HEAD.
- **User.** The class's user, from `EnsureClassUserAsync` (:451, :967-974). Reads are filtered on that user
  (:452).
- **Principal.** Built at :457, with `StartedAt = ValidatedAt = FloorToSecond(now - I)` (:456) and `now` from
  `_host.Clock` (:455).
  - The factory reads no session state (SessionPrincipalFactory.cs:27-36).
  - The only resolver of `ISessionStateReader` in src is SessionVerdictService.cs:253.
  - So the event's read is the user's call 1.
- **What the case does not do.** It moves no clock, arms nothing and sends no request.
  - So neither the request rule (plan:1275-1306) nor the run-await rule (plan:1308-1340) has anything to bind.
  - "With no HTTP request" is covered by plan:1467-1469's "unless a case says otherwise" (r15, section 7).

**Wiring.**
- **The objects.**
  - The scheme comes from the host's `IAuthenticationSchemeProvider`, behind a control (:461-463).
  - The options come from `IOptionsMonitor<CookieAuthenticationOptions>.Get(EnvanexAuthenticationSchemes.Cookie)`
    (:464-466), in the form of :93-95.
  - The event is called as `options.Events.ValidatePrincipal(context)` (:489).
- **The wiring at HEAD.**
  - The callback sets `cookie.Events = EnvanexAuthenticationEvents.Cookie` (JwtAuthenticationExtensions.cs:101)
    and no `EventsType` (:76-102).
  - `Cookie` (EnvanexAuthenticationEvents.cs:56-60) sets `OnValidatePrincipal = ValidateCookiePrincipalAsync`
    (:59).
  - `ValidateCookiePrincipalAsync` resolves the validator from `RequestServices` (:83-84).
  - The fix commit changes none of this.

**Context.**
- **Construction.**
  - `DefaultHttpContext { RequestServices = scope.ServiceProvider, RequestAborted = abort.Token }` (:473-477).
  - The four-argument constructor (:478-482), which Learn lists for aspnetcore-10.0. Its ticket "Contains the
    initial values for identity and extra data".
- **What the path reads.**
  - `RequestServices` (EnvanexAuthenticationEvents.cs:84), `Principal` (SessionCookieValidator.cs:53) and
    `RequestAborted` (:79).
  - Nothing else is read before :79 throws.
  - r15 section 4 verified this line by line, and the fix commit leaves it unchanged.

**Order (H24).**
- The steps:
  - :485 sets `Hang(observeToken: true)` before the event;
  - :489 starts the event's task;
  - :490 awaits the user's call 1 with `WaitForCallAsync(1)`;
  - only then does :492 cancel.
- By reading, the event runs synchronously up to the read's hang (r15 section 4, "Order"). The case does not
  depend on that, because `WaitForCallAsync` waits up to 10 s.

**Bound.**
- :496 awaits `validating.WaitAsync(RealTimeBound)`, 10 s (:58).
- A `TimeoutException` is not an `OperationCanceledException`, so :499 fails it.
- The bound is reachable. A validator that did not hand `RequestAborted` to the check would leave the read hung.

**Checks, only after the task.**
- **Placement.**
  - All of them sit at :498-506, after :496.
  - :500-506 are reached only when :499 has passed.
  - `WaitAsync(TimeSpan)` has no token of its own, so an `OperationCanceledException` there means the event's
    task has completed.
- **Each check the entry lists, in its order:**
  - the null check, then the `OperationCanceledException` check, with one message (:498-499);
  - the read's token cancelled (:500);
  - no 3101 (:501, through `RejectionsFor`, :1050-1051);
  - no 3002 for the user (:502-503);
  - the principal not rejected (:504), still the one the context was built with (:505), and `ShouldRenew` false
    (:506).
- **The comment at :494-495** restates plan:1544-1545. r15 section 4 verified that statement at HEAD.

**Identity (r15 O1).**
- :483 keeps `context.Principal` right after the constructor at :478-482. :505 compares with `ShouldBeSameAs`
  after the task.
- :504's null check comes first, so a rejection (null) and a replacement fail with different messages.
- It cannot pass falsely.
  - In correct code the path writes nothing to the context (SessionCookieValidator.cs:83-116 is not reached).
  - A null `builtWith` would return at :53-57 with no read, and :490 would then fail on its 10 s bound.

**Only one new member; no file, fixture member or signature.**
- **The files.** The name-status lists two files.
- **The test file gains:**
  - two using directives (:8, :10), both needed: the generated GlobalUsings.g.cs in obj lists neither namespace;
  - one method (:447-512).
- **The method uses only members that already existed:**
  - the class's `RealTimeBound`, `ClassUserEmail`, `SessionOptions`, `Carries`, `EnsureClassUserAsync`,
    `RejectionsFor` and `StoreFailedEventId`;
  - the host's `Factory`, `Clock`, `Reader` and `Logs`;
  - `Hang`, `WaitForCallAsync` and `ReleaseAsync`;
  - `SessionPrincipalFactory.CreateAsync`, `SessionTimes.FloorToSecond` and `EnvanexAuthenticationSchemes.Cookie`.

**The coder's two choices.**
- **`SessionTimes.FloorToSecond` for "in whole seconds" (plan:1521): sound.**
  - Flooring moves `validatedAt` earlier, so `DueAt(validatedAt) <= now` (SessionTimes.cs:93;
    SessionCookieValidator.cs:71), and the principal stays due even for a fractional `I`.
  - Under the class's rules it is a no-op:
    - the shared clock starts at a floored instant (SessionTestHost.cs:70) and moves by whole seconds
      (plan:1270-1272);
    - `I` is pinned to 900 s (SessionSettingPins.cs:17).
  - It equals what the claims carry anyway: `ApplyTo` writes `ToUnixTimeSeconds()` (SessionTimes.cs:145).
  - It builds input only. No expected value is computed with it, so it adds no tautology.
  - The class already uses it at :145, and so does the host at SessionTestHost.cs:70.
- **No pre-cancel control like the HTTP case's :419: sound.**
  - The entry lists only checks made after the task (plan:1540-1544).
  - Here such a control would hold by construction. Only two things can cancel the read's token:
    - `abort`, which is fresh and is cancelled only at :492;
    - the deadline source, which runs on the fake clock (SessionVerdictService.cs:134, :139). Nothing in the case
      advances that clock, and `ResetAsync` disarmed `AdvanceOnNextRead` (SessionTestHost.cs:120-125).
  - The one regression the control would add is a validator that hands `CheckAsync` an already-cancelled token.
    - This case passes under it.
    - The HTTP case's control at :419 and every due-request case (for example :136-139) turn red under it.
    - So the suite does not rely on this case for it.

**S2-abort (plan:2710; r15 section 5): red at :498 alone, by reading.**
- Under the mutation:
  - the read still starts, so :490 passes;
  - the abort cancels the linked token, and `CheckAsync` rethrows (SessionVerdictService.cs:165-170);
  - the mutation's catch around SessionCookieValidator.cs:79 returns, so the event's task completes normally;
  - `Record.ExceptionAsync` returns null, and :498 fails.
- :498 is the only line that turns red:
  - without :498, :499 would pass on null, by the suite's own record (plan:2698, :2702);
  - :500-506 hold under the mutation.
- So the null check is load-bearing. UNVERIFIED until `mutations/S2-abort.txt`.

### F4 - Point A: the span at :456 is the shared host's own options, the values the validator reads - holds

The trace:
1. `SessionOptions` at :456 is the class's instance property (:72). Simple-name lookup finds the member before
   any type, and no type of that name is imported.
2. :72 is `=> _host.Options`.
3. `_host` is the shared session host (:79 → SqlServerFixture.cs:238-239). The case resolves every service from
   it (:450).
4. `SessionTestHost.Options` (:60) is set at :45 from :98:
   `factory.Services.GetRequiredService<IOptions<EnvanexSessionOptions>>().Value`. That `factory` is the object
   stored as `Factory` (:40, :100).
5. **Registration.** JwtAuthenticationExtensions.cs:44-47 binds `Auth:Session`, guards it, and registers
   `Options.Create(sessionOptions)`. Grep finds no other registration of `IOptions<EnvanexSessionOptions>` in src
   or tests.
6. **Source of the value.**
   - The session host derives from `EnvanexWebApplicationFactory` (SessionTestHost.cs:74, :79).
   - That factory's `ConfigureWebHost` applies the pins (EnvanexWebApplicationFactory.cs:79):
     `Auth:Session:RevalidationInterval = 00:15:00` (SessionSettingPins.cs:17, :32).
   - That is H17's value, as appsettings.json:30 and EnvanexSessionOptions.cs:19 hold it.
7. **The validator.**
   - It is a singleton (JwtAuthenticationExtensions.cs:49), resolved through `scope.ServiceProvider`
     (EnvanexAuthenticationEvents.cs:84), and that scope comes from `_host.Factory.Services`.
   - It keeps `options.Value` from the same service (SessionCookieValidator.cs:38).
   - It adds `RevalidationInterval` in its due decision (:71; SessionTimes.cs:93).
   - The verdict service reads the same singleton (SessionVerdictService.cs:45).

Both reads resolve one singleton service type from one root provider. So `_host.Options` and the validator's
`_options` are one instance, whichever registration the container picks. The span the case subtracts is the one
the validator adds, so plan:1268-1269 holds. No finding.

### F5 - Point B: CookieSessionRevalidationTests.cs:459-460 states as settled what r15's Q2 left UNVERIFIED - low, required (R3)

**What the comment says.** "The real cookie scheme and its options; the options' Events are the instance the
cookie handler raises OnValidatePrincipal on."

**The first half is evidenced.**
- The control at :463 and the monitor's named options, read as :93-95 reads them.
- r15 section 4 verified the wiring at the scheme level: reading "the Events of those options" "is what reaches
  the instance that the scheme holds".

**The second half is a claim about the handler.** It says the handler's events are this options object's
`Events`. That needs two things:
- (a) the handler's `Options` is the very instance the root monitor's `Get` returned here;
- (b) the handler takes `Events` from `Options.Events` when `EventsType` is null, and raises `OnValidatePrincipal`
  through it.

**Stated as settled what Q2 left UNVERIFIED: yes.**
- r15 holds both for the project's runtime as UNVERIFIED. Its UNVERIFIED list names "`Events` taken from
  `Options.Events` when `EventsType` is null" and "the handler's options being the cached named instance".
- Learn documents (b) as a contract:
  - `CookieAuthenticationOptions.Events`: "The handler calls methods on the provider…";
  - `EventsType`: "If set, will be used as the service type to get the Events instance instead of the property."
- Learn does not state (a). It says:
  - that the handler's constructor takes "The monitor for the options instance";
  - that `InitializeAsync` will "resolve the options";
  - that `IOptionsMonitorCache` caches instances for the monitor.
  It never says that the handler's `Options` is the instance `Get(Scheme.Name)` returns to another caller.
- So the identity is a reading, and the comment states it as fact.

**Does the test need it: no.**
- `Cookie` builds a new events instance on every call (EnvanexAuthenticationEvents.cs:48, :56-60). Every such
  instance has the same method as `OnValidatePrincipal` (:59).
- So whichever instance the handler holds, the direct call reaches the same `ValidateCookiePrincipalAsync`.
  r15: "Behaviour does not depend on the last one: every instance the callback builds carries the same delegate."
- The case tests the validator. The handler path belongs to the HTTP case.

**The plan's text stops short of the claim.**
- "called on those options' `Events` as the cookie handler calls it" (plan:1528) describes the manner of the
  call and cites Learn.
- "The test reaches that object as the `Events` of those options" (plan:1536-1537) is about the scheme's events.
- The comment goes one step further, from the scheme to the handler.

**Wording that matches the evidence.** It states only Envanex's wiring, which is verifiable at HEAD. See R3.

**Severity and why it is required.**
- Low severity, and comment only.
- It is required because committed code now records as fact a reading that the approving review lists as
  UNVERIFIED, and nothing in the case rests on it.
- The Phase 2 code review made prose in code that says more than the evidence a required change (F2, R1).

### F6 - R1's "or unreadable" half, held to the same standard - low, required (R4)

**What the remark claims, and what shows it:**
- "once per authentication pass": the two re-execution cases (:615, :632);
- "whose auth cookie the handler reads as an unexpired ticket": every due-request case reaches the check, and the
  at-cap case shows a not-due request reaching its local check (:246-255);
- "an expired … cookie never reaches it": the idle case (:282-290);
- all three hold once the tester's record shows those cases green.

**"or unreadable": stated as settled, though left UNVERIFIED: yes.**
- The Phase 2 code review prescribed it and left it UNVERIFIED:
  - F2: "By reading, a cookie the handler cannot unprotect never reaches it either. That half is UNVERIFIED.";
  - its UNVERIFIED list: settled by reading `CookieAuthenticationHandler.ReadCookieTicket`.
- Nothing has settled it since.
  - No test replays an unprotectable auth cookie (Grep).
  - Learn's `CookieAuthenticationEvents.ValidatePrincipal` and `OnValidatePrincipal` say only "Invoked to
    validate the principal". "Called each time a request principal has been validated by the middleware" is the
    1.1-only `ICookieAuthenticationEvents` page's text.
  - Learn's constructor shows that the event carries a ticket, so a cookie that yields none cannot supply its
    principal. That the handler then raises no event at all is still a reading.

**Does the remark need it: no.**
- The remark describes. No code rests on the unreadable half.
- With it dropped, the positive clause carries the unprotectable case only by implication. The remark then
  states only what the cases show.

**A second defect.**
- In this codebase, "unreadable" names `SessionVerdict.PrincipalUnreadable` ("The principal carries no readable
  session", SessionVerdict.cs:11-12).
- A principal with that verdict does reach the check: the validator rejects it on every request
  (SessionCookieValidator.cs:59-69).
- So "an … unreadable cookie never reaches it" can be read as contradicting that branch.

**Not a coder defect.** The coder implemented R1 word for word. The defect is in the prescription.

**Wording that matches the evidence.** Drop "or unreadable". See R4.

**An alternative for the planner, not asked here.**
- A case that replays a tampered auth cookie value on the shared session host, and asserts no read and no 3101,
  would settle the half.
- It needs a plan entry.

### F7 - Validation - the coder's account only

- **The counts.** The coder reports Sessions 80, Blazor 19, AnonymousExemptionTests 14 and AuthPipelineTests 7,
  and 155, 169 and 517 in the full run.
- **Against the first review's F7** (79, 19, 14, 7; 155/169/516), that is one more case in the Sessions filter and
  one more in Envanex.IntegrationTests. That is the one `[Fact]` this commit adds, so the counts are consistent.
- **They are not evidence.** The tester's /gate record is. R3 and R4 change comments only and should change no
  count.

### Observations (no change required)

- **O1 - R2's :424 and S2-abort (r15 O2).**
  - After R2, the HTTP case's client side begins with `exception.ShouldNotBeNull` at :424.
  - Under S2-abort, that case stays green only if `GetAsync` still ends with an `OperationCanceledException` under
    the client's cancelled token. r15 O2 reads it so, and leaves it UNVERIFIED.
  - If :424 turned red there, plan:1515-1517 would need revisiting.
  - `mutations/S2-abort.txt` settles it. S2's filter must include `CookieSessionRevalidationTests` (r15 O3).
- **O2 - :454's "well inside its cap".**
  - It holds under the pins: the cap is 11 h 45 min after `now` (SessionSettingPins.cs:17, :23).
  - In general it needs `I < L` (r15 O5).
  - A violation fails the case at :490's bound and never passes it falsely.
  - No `ConditionNotMet` guard is asked, as neither r15 O5 nor the first review's O4 asked one.
- **O3 - The standard applied in F5 and F6.**
  - A comment may state the framework behaviour that the code it annotates rests on. SessionCookieValidator.cs:111-112
    does that: it gives the reason for the `SignOutAsync` call. The first review listed that reason UNVERIFIED
    and asked no change.
  - A comment should not state as settled a reading that the approving record lists UNVERIFIED and that nothing
    in the annotated code or test rests on.
  - F5's identity and F6's unreadable half are of that second kind.
  - SessionCookieValidator.cs:111-112 is outside the fix commit and of the first kind, so nothing is asked of it.

### UNVERIFIED claims and what settles each

- **The commits, blobs, name-status and diff:** the caller's output, taken as given.
- **The coder's build, format and test results, and the counts in F7:** the tester's /gate record.
- **That the new case is green on Phase 2's code:** the same record.
- **That S2-abort turns the new case red at :498 alone, and that the HTTP case stays green under it (O1):**
  `mutations/S2-abort.txt`.
- **That `ShouldBeAssignableTo` passes on null, which makes :498 load-bearing:** the suite's record (plan:2698,
  :2702), or Shouldly 4.3.0's source.
- **The handler side, in F5 and r15's Q2:**
  - the handler's `Options` being the root monitor's cached named instance;
  - `Events` taken from `Options.Events` when `EventsType` is null;
  - `await Events.ValidatePrincipal(context)`;
  - nothing read from the context after a throw.
  All are settled by the cookie handler's version and its source at that commit. Two ways to find the version:
  - the `AssemblyInformationalVersionAttribute` of `typeof(CookieAuthenticationHandler).Assembly`, printed from
    the test host;
  - `dotnet --list-runtimes` on the test machine, with the test output's runtimeconfig.json.
  The version itself stays UNVERIFIED.
- **That a cookie the handler cannot unprotect never reaches the check (F6):** either of
  - reading `CookieAuthenticationHandler.ReadCookieTicket` and `HandleAuthenticateAsync` at that commit;
  - a test that replays a tampered auth cookie on the session host.
- **That an expired cookie never reaches it, and the once-per-pass counts:** the idle case and the two
  re-execution cases, green in the /gate record.
- **That the event runs synchronously up to the read's hang (F3, Order):** a reading of Envanex's code and the
  fixture. The case does not depend on it.

This verdict is on the fix commit. It approves no deploy, and no finding loosens #16 or any other deploy gate.

## Required changes

Both changes are low severity and touch comments only. A re-review needs to read only these two hunks. Neither
needs plan text, just as R1 and R2 needed none (plan:458-459).

- **R3 - CookieSessionRevalidationTests.cs:459-460.** Restate the comment so that it says only what Envanex's
  code at HEAD shows.
  - Keep: the real cookie scheme, and its named options, read as :93-95 reads them.
  - Drop: that these options' `Events` are the instance the cookie handler raises `OnValidatePrincipal` on.
  - If the comment says why the direct call stands for the scheme, name the wiring: every events instance the
    scheme's `AddCookie` callback assigns has the same method as its `OnValidatePrincipal`.
  - One possible wording: "The real cookie scheme and its named options. Every events instance the scheme's
    AddCookie callback assigns has the same method as its OnValidatePrincipal, so the call below reaches the
    scheme's session check."
- **R4 - EnvanexAuthenticationEvents.cs:16-17.** Drop "or unreadable", so that the remark ends "…whose auth cookie
  the handler reads as an unexpired ticket; an expired cookie never reaches it."
  - This corrects the Phase 2 code review's own R1 wording. The coder implemented R1 word for word.
  - Any other wording must not state the unprotectable-cookie case as settled. It must not reuse "unreadable"
    either, because that word names `SessionVerdict.PrincipalUnreadable`.
