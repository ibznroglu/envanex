Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..fded922d7b1984e183dbc1d772006bde4583ed68
Head: fded922d7b1984e183dbc1d772006bde4583ed68

## Findings

`plan:N` is line N of the plan at `fded922`.

### What I read and what I could not do

I read:
- the whole plan, the fifth re-review, and the third re-review's J3, where B11's `CurrentRun` rule comes from;
- these source files:
  - Program.cs, JwtAuthenticationExtensions.cs and CookieSignInService.cs;
  - the current RevalidatingIdentityAuthenticationStateProvider.cs;
  - Login.razor, NotFound.razor and Error.razor;
  - Envanex.Web.csproj and the `wwwroot` listing;
- these test files:
  - CookieAuthHelper.cs, SqlServerFixture.cs, EnvanexWebApplicationFactory.cs and DatabaseCollection.cs;
  - AnonymousExemptionTests.cs:28-48 and :140-179;
  - the host each Blazor test class uses;
- these Learn pages:
  - `CookieValidatePrincipalContext.ShouldRenew`;
  - `CookieSlidingExpirationContext.ShouldRenew`;
  - the server-side section of "ASP.NET Core Blazor authentication and authorization".

I have no shell, so I built, ran and diffed nothing. I took the advisor's hunk map as given and read every section it names.

The code anchors in r6's new text match the files:
- Program.cs:152, :171, :186, :193 and :217;
- JwtAuthenticationExtensions.cs:61-64;
- CookieAuthHelper.cs:54 and :138;
- Login.razor:54-77: the handler calls `SignInService.SignInAsync`, then `NavigateTo`;
- AnonymousExemptionTests.cs:159-166, which runs on the shared Testing host (`_pageClient`, :45);
- `favicon.png` in `wwwroot`;
- SqlServerFixture.cs:50, `ConnectionString`, which `SessionTestHost.StartAsync` needs.

H1 to H16 bind. Any claim of mine that no Learn page or advisor record settles is marked UNVERIFIED, with what would settle it.

### Required

**R1. The run-await rule requires the late-invalid case to capture its newer set's run. B11 as written does not allow that capture, and whether the capture would be correct depends on something the plan does not state.**
plan:966-970, :981-983, :1575-1588, :1443-1454, :1266-1267, :1333-1335, :224.

- **The newer set starts a run.**
  - The newer value is a principal from `SessionPrincipalFactory` (plan:1516-1517).
  - The case asserts that this principal is the final state, and that no 3202 is logged for the user at all (plan:1584-1585).
  - So B2 cannot take any of its sign-out branches. It takes its last branch, which starts a run (plan:1318-1323). Call it run B.
- **The rule requires a capture that the case does not make.**
  - The run-await rule binds every case in `CircuitSessionRevalidationTests` (plan:981-983).
  - It requires the thread that made a set to capture that set's run right after the set returns, B11's first way (plan:966-969).
  - The case captures only run A's task (plan:1576-1577). It names no capture on the setter thread.
- **B11 does not allow that capture.**
  - B11 permits a read only "while no other write is in progress" (plan:1444-1449).
  - When the setter's set returns, run A may still be in B4. The setter leaves the lock, run A takes it, compares, discards and logs 3204 (plan:1581-1582).
  - B11 counts a verdict's compare-and-discard as "a write's" critical section (plan:1432-1433).
  - The rule's fallback, "such a set uses a state that starts no run" (plan:969-970), is closed to this case. The case exists to show that a reconnect's newer principal survives the late result (K1).
- **The capture is correct only if a discard stores nothing in `CurrentRun`. The plan does not say whether it does.**
  - B11's after-lock order (plan:1450-1452) does not place the `CurrentRun` store anywhere.
  - The `CurrentRun` comment (plan:1266-1267) says a writing thread stores "a completed task when it started none". Read literally, that covers a discarded verdict and an applied `Valid` too.
  - B3 says a discard "writes only its discard record" (plan:1333-1335), which points the other way.
  - Suppose a discard does store a completed task:
    - That store can land between the setter's store and its read, and the setter then captures a completed task instead of run B.
    - B11's second way, a read after awaiting run A's task and the setter's `Completion`, has the same problem, because the last store wins.
  - The Y1 row says the external-writer race is "the one such set" (plan:224). That is true only if a discard has no after-lock store.
- **The same rule is already strained in the nested-set case.**
  - That case reads `CurrentRun` during run A's delivery and calls this "B11, the first way" (plan:1664-1665), although run A's write is still in progress.
  - The read itself is sound: the subscriber runs inside run A's delivery, so no store of run A's can land between its set and its read.
  - Nothing places run A's own store before or after its delivery. If the store comes after delivery, the final `CurrentRun` is a completed task while run B is current. That contradicts the comment's "the current generation's run task" (plan:1267).
- **Severity.**
  - In effect, low. By B3 and B5, run B is in one of two states, and the disposal cancels it in either:
    - it waits for a due time the case never reaches;
    - it sits in a check whose read hangs.

    Neither of the run-await rule's two late steps applies to it, so even uncaptured it could not reach a later test. This is my reading of the plan's text, not a runtime observation.
  - Still a defect in the plan:
    - the rule binds the case, and the case's text does not comply;
    - complying requires guessing which writes store `CurrentRun`;
    - a coder who lets a discard store a completed task passes every test and leaves the comment's invariant false.

### Observations (no change required)

- **O1. Who widened Y1 (plan:211).** The section says "No new human decision". The caller reports that the human widened Y1 to both kinds of run and to both ways a run reaches a later test. The Y1 row resolves the widened scope, but the plan does not say who widened it. One clause would keep the record straight.
- **O2. The at-cap `Valid` case's last sentence (plan:1183-1185).**
  - It says another clock reader "could only make the case fail". Its own second clause then describes a pass: "after the release, the validator's read would still see the cap".
  - What the argument actually shows is that the case cannot pass unless the branch under test ran. That is all the case needs.
  - "Could not make it pass without the branch under test" would say it exactly.
- **O3. The run-await rule's second late step (plan:977-979).**
  - The step exists only if the run's continuation, after a completed due-time wait, does not run inside the `Clock.Advance` call that completed the wait.
  - No Learn page or advisor record says how `Task.Delay` on a `FakeTimeProvider` schedules that continuation (UNVERIFIED). Reading `Task.Delay(TimeSpan, TimeProvider, CancellationToken)` and `FakeTimeProvider.Advance` at the pinned versions would settle it.
  - The rule does not depend on this step. The first late step, B3's clock read after B4 applies a `Valid`, follows a read that completes on the thread pool:
    - the reader control releases reads through `RunContinuationsAsynchronously` (plan:918-919);
    - the real store's I/O is asynchronous.

    So the await is needed either way.
- **O4. Row 10 (plan:91)** describes `CircuitStateWriteTests` but does not point at r6's change to the external-writer race.
  - Row 6, row 12 and r4's N1 row do point at their r6 changes.
  - The Y1 row lists the change, so this is only traceability.

### Item 1. "Review response, re-review r5"

| # | Pointed text exists | Resolves r5's finding as stated, and the widened scope | What remains |
|---|---|---|---|
| Y1 | yes:<br>• request rule, plan:933-964;<br>• run-await rule, plan:966-983;<br>• shared-host clause, plan:924-925;<br>• the five favicon cases, plan:1114-1118, :1122-1124 and :1145-1151;<br>• re-execution cases, plan:1152-1159;<br>• at-cap `Valid` evidence, plan:1178-1185;<br>• external-writer race, plan:1667-1674;<br>• Phase 3 note, plan:1715-1724 | Yes, through r5's "wider rule" option, extended:<br>• no request accepted with a signed-in principal renders a component on the shared session host, or on a host derived from its factory (plan:934-936);<br>• the re-execution cases run on hosts of their own. This is a third route beyond r5's two, and it closes both ways a run reaches a later test, because each such host has its own clock, reader control and logs;<br>• both claims r5 named are now limited to runs that a page starts (plan:958-961, :1719-1722);<br>• runs that a test starts are closed by the run-await rule;<br>• both ways a run reaches a later test, per-user records and `AdvanceOnNextRead`, are argued for both kinds of run | R1: the late-invalid setter's capture |
| Z1 | yes: plan:936-942 | Yes. It gives the three facts r5 named, and quotes Learn verbatim | — |
| Z2 | yes:<br>• rule, plan:943-944;<br>• at-cap, plan:1129-1130;<br>• stamp, plan:1164-1165;<br>• DemoDisable, plan:2003-2006 | In part, as the section says:<br>• every not-due favicon request now asserts a 200;<br>• the deciding 3101 names `UserMissing`;<br>• "no auth `Set-Cookie` at all" is declined. Learn's sliding-renewal sentence is quoted verbatim, and the reason holds: only the cap tests carry `T > 2I` | — |
| Z3 | yes: plan:946-948 | Yes. It gives the redirect reason and the anonymous POST render, settled by code and Learn (Item 5) | — |

"No mutation row changes" holds.
- M7 still bites on favicon: a not-due favicon request would read the store.
- M9 still bites: the cap request would be accepted, with no clearing `Set-Cookie` and no 3101.
- M10 is unchanged.
- M15 still binds (Item 4).

### Item 2. H1 to H16

No sentence goes against a decision, and none goes beyond one.

- **H1, H9.** The request rule, the hosts of their own, the run-await rule and the favicon assertions are all test-side. No bound or verdict moves.
- **H2.** No seam is added.
  - The run-await rule uses `CurrentRun`, the one test-facing member (plan:799-800, :1455-1460).
  - The hosts of their own use the existing `SessionTestHost.StartAsync` (plan:822).
- **H8.** The re-execution cases still assert one read per authentication pass. Only their host changes.
- **H15.** The late-invalid and disposal-discard cases keep their sequences of observed facts. The run-await rule only adds an await after the disposal.
- **H16.**
  - The hosts of their own get the same pinned values through `EnvanexWebApplicationFactory` (plan:549-550).
  - No value is approved.
- **H3 to H7 and H10 to H14.** Not touched in r6. DemoDisable's 3101 now names `UserMissing`, which is test-side.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.

- A search for tolerance, slack, grace, leeway, approximate, margin and skew finds two kinds of match:
  - prohibitions: plan:83, :254, :273, :354, :382 and :2242-2243;
  - the existing `ClockSkew` fact, plan:372.
- r6 adds no match.
- The hosts of their own and the run-await rule move no instant.

### Item 4. The shared-host rules, the request rule and the run-await rule, where applied

**Can a run that an earlier test started reach a later test, through per-user records or through `AdvanceOnNextRead`?** No, except the uncaptured run of R1, which by the plan's own text has no late step.

- **Runs a page starts on the shared host.** None exist. The request rule (plan:934-936) covers every request the plan places on the shared session host or on a host derived from it (next question).
- **Runs a page starts in the re-execution cases.**
  - These run on hosts from `SessionTestHost.StartAsync` (plan:822, :1152-1159). Each host has its own `SessionTimeProvider`, reader control and log provider.
  - The page's run never fires there. If it did, it could reach neither the shared host's records nor its trigger.
  - Each such host's boot runs `SeedIdentityAsync` (Program.cs:217). From Phase 4 on, that boot deletes marked accounts (plan:1995-1997), but the class holds no marked account.
  - The Database collection runs serially (SqlServerFixture.cs:45-47), so such a boot cannot overlap `DemoDisableRevocationTests`.
- **Runs a test starts.**
  - Each run is captured after its set and awaited after the disposal (plan:966-974).
  - Its task completes only after its `finally` (B8), so neither late step can come after the await.
  - The one gap is R1's run B.
- **The clock trigger.**
  - `AdvanceOnNextRead` is armed only at plan:1176.
  - Phase 3's `...Under` triggers take only reads made while the reading thread holds that one provider's lock (plan:844-847).
  - `AdvanceClockDuringNextCall` (plan:878, used at :780-782) is per user. The per-class users and the run-await rule cover it.

**Does any test on the shared session host, or on a host derived from its factory, still render a component for an accepted signed-in principal?** No.

- **Phase 1.**
  - `SessionVerdictServiceTests` calls the service directly. The wrong passwords of its lockout case render nothing for a signed-in principal (plan:769-770).
  - `CookieSignInSessionTimesTests` reads the ticket off the sign-in response (plan:792-797).
- **Phase 2.**
  - These go to favicon: the five Y1 cases, the keep-alives, and the not-due probes of the at-cap and stamp tests.
  - These are rejected: the due requests of the revocation, hang, throw, span and at-cap `Valid` cases.
  - `GET /Error`, sent after a `StoreFailed` rejection, renders anonymous (plan:1138-1140).
  - The re-execution cases run on hosts of their own.
  - Four cases leave their path open: idle (plan:1134), token (plan:1137), abort (plan:1141-1144) and logs (plan:1192). None of them expects an accepted request, and the general rule governs them.
- **Phase 3.**
  - Provider-level only.
  - `StaticRender_ShouldWriteTheAuthenticationStateOnce` runs on a host from `_fixture.WebApplicationFactory`, which has a real clock (plan:1525-1526). It is outside the rule, and the Blazor shell classes use that host too.
- **Phase 4.**
  - DemoDisable's positive control and its `V + I - 1 s` probe go to favicon, and its deciding request is rejected (plan:2003-2006).
  - Both sign-in doors render anonymous (Z3).
  - The form-door deletion case runs on a derived host (plan:2019-2020). After its sign-in it sends only a request that is rejected (plan:2027-2031).
- **Under M10.** The at-cap `Valid` request is accepted at the cap. B2 then publishes anonymous and starts no run (plan:1318-1321).

**Can every case under the run-await rule capture each run it starts within B11's rules?** Every case but one.

- **Change 10:** its later set is on the test thread, after run A is awaited (plan:1656-1660).
- **Nested set:** the subscriber captures its own run (plan:1664-1665). The read is sound; B11's wording around it is R1's second point.
- **External-writer race:** its newer state starts no run.
- **Notification-order, two-states, exit-race and exception-path cases:** they use unauthenticated states and start no run (plan:1651-1652).
- **Disposal-discard case:** no second set.
- **`CircuitSessionRevalidationTests` sets:** they are on the test thread with no write in flight. A superseded run ends through its token (B5) and writes nothing.
- **DemoDisable's circuit case:** test thread.
- **The exception is the late-invalid setter: R1.**

**Does M15 still bind the external-writer race?** Yes.

- Under M15 the writer's write lands without the lock while run A sits in B4, already past its generation compare (B4's order, plan:1338-1340).
- So run A's anonymous overwrites the newer state, and "the final state is the newer one" fails.
- The writer's clock read is no longer under the lock, so the recorded in-lock reads are [the verdict's] alone.
- If the mutated set blocks nowhere, `WaitUntilBlockedAsync` fails within its bound.
- Whether the newer state is authenticated plays no part. Every set reads the clock once inside the lock, authenticated or not (B2, plan:1306-1307; B11, plan:1434).

### Item 5. Claims stated as fact without a record, a Learn page or UNVERIFIED

- **Settled by Learn:**
  - plan:939-940 is verbatim from `CookieValidatePrincipalContext.ShouldRenew`;
  - plan:218-219 is verbatim from `CookieSlidingExpirationContext.ShouldRenew`. The page adds "(e.g. more than 50% expired)".
- **Settled by Learn and code, at the level the sentence needs:** Z3's anonymous POST render.
  - Learn: "The built-in or custom AuthenticationStateProvider service obtains authentication state data from ASP.NET Core's HttpContext.User".
  - Code: the POST comes from a fresh client that holds no auth cookie (CookieAuthHelper.cs:138).
- **Settled by code:** the favicon footing (Item 1, Z1).
- **Marked UNVERIFIED:**
  - the lag of the request scope's disposal (plan:950-954, :1718-1719);
  - the `PreserveExecutionContext` reading in the Y1 row (plan:224).
- **Not marked, but not relied on:** O3.
- **My own claims, UNVERIFIED:**
  - R1's severity: run B has no late step. This is a reading of B3 and B5, settled by the case's first run with the capture in place.
  - O3's dependency on how the continuation is scheduled.

## Required changes

1. **R1. B11, the `CurrentRun` comment and the late-invalid case** (plan:1266-1267, :1443-1454, :1575-1588).
   - **Which writes store, and where.** State which writes store into `CurrentRun`, what each stores, and where the store sits in B11's after-lock order. For example:
     - a state set stores its run's task, or a completed task when it starts no run, right after "start the new run if any" and before "deliver";
     - a run's own sign-out write stores a completed task at the same point;
     - a verdict that B4 discards stores nothing, and so does a `Valid` that B4 applies.
   - **The late-invalid capture.** Name the capture of the newer set's run in the late-invalid case. Make the run-await rule, B11's read rule and that capture agree. Do one of the following:
     - let the run-await rule use B11's second way for this case: a read on the test thread after awaiting run A's task and the setter's `Completion`;
     - or restate B11's read rule as what the cases rely on: no other write's store can land between the set and the read. That also covers the nested-set read (plan:1664-1665).

     Either way, give the reason the capture is safe: run A's discard stores nothing.
   - **"The one such set."** Keep "the one such set" (plan:224) true through that statement, or correct it.
