Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..6cefd0610956de7491296975d65342828485af84
Head: 6cefd0610956de7491296975d65342828485af84

## Findings

`plan:N` is line N of the plan at `6cefd06`.

### What I read and what I could not do

I read:
- the whole plan and the third re-review;
- these source files: the circuit provider, Program.cs, CookieSignInService.cs, EnvanexAuthenticationEvents.cs, JwtAuthenticationExtensions.cs, Envanex.Web.csproj, appsettings.json, and the `TimeProvider` registration (IdentityInfrastructureExtensions.cs:33-34);
- these test files: EnvanexWebApplicationFactory.cs, SqlServerFixture.cs, CookieAuthHelper.cs, DatabaseCollection.cs, RateLimitedWebApplicationFactory.cs, LoginRateLimitedWebApplicationFactory.cs:48, SecurityStampRevalidationTests.cs and DemoAccountSeederTests.cs:150-298, plus the test tree, to check that the validation filters exist;
- these Learn pages:
  - `CancellationToken.Register`;
  - `CancellationTokenRegistration.Dispose`;
  - the Thread Safety sections of the `CancellationTokenSource` and `CancellationTokenRegistration` pages;
  - `HttpResponse.OnCompleted`, `RegisterForDispose` and `RegisterForDisposeAsync`.

I have no shell, so nothing was built, run or diffed. I took the advisor's hunk map as given: the changes fall in the J1-J7, O1 and O2 sections and in the response tables. I read each of those sections and the code anchors that their text cites. `Envanex.Web.csproj:4` and `SecurityStampRevalidationTests.cs:57` match. A search for the old J4 name finds nothing.

H1 to H16 bind. Any runtime or framework claim below that no Learn page or advisor record settles is marked UNVERIFIED, with what would settle it.

### Required

**N1. After Phase 3, a signed-in page requested on the session host starts a run. The test's next clock advance can fire that run before the request's scope is disposed. A store read for the test's own user can then decide three named tests.**
plan:1211-1212, :1601-1603, :893-894, :1011-1018, :1034-1039, :1060-1074, :979, :1079-1080, :1882-1883.

- **What the plan says.**
  - B2 (plan:1211-1212): an authenticated, readable state that is set starts a run, anchored at the principal's `ValidatedAt`.
  - Static rendering makes that set on every signed-in page. plan:1601-1603 says so: "a run starts for a signed-in page, and the request scope's disposal cancels it before anything is due".
  - That holds on the shared host, where the clock is real and the run is 30 real minutes from due. On the session host, the run waits on the fake clock, and the cookie tests advance that clock right after a page response.
  - The shared-host rules (plan:893-894) dispose only the provider scopes that a test creates. A request's scope belongs to the server.
- **The premise nobody settles (UNVERIFIED).**
  - Learn says `HttpResponse.OnCompleted` runs "after the response has finished being sent to the client". `RegisterForDispose` and `RegisterForDisposeAsync` dispose "once the request has finished processing".
  - Two things are open: whether ASP.NET Core disposes the request's service scope through such a callback, and whether TestServer fires it before or after the client's `GetAsync` returns the full body. No Learn page settles either, and neither does any advisor record the plan cites.
  - If the disposal can lag, a test that advances the clock to the page principal's `ValidatedAt + I` fires the run's timer first. The run then reads the store for the same user and writes 3003, then 3202 when it signs out.
  - What settles it: reading `HttpContextBuilder` in Microsoft.AspNetCore.TestHost and `RequestServicesFeature` at the pinned version, for the order of response completion and scope disposal. Or avoid the question, as the required change below allows.
- **Where it matters.**
  - `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` (plan:1070-1074). This is M10's only bound test.
    - The last keep-alive request, at `cap - k - I`, renders a page whose run falls due at `cap - k`. That is exactly the instant the test advances to before sending its due request.
    - If the test waits for the stray read instead of the due request's read, it arms `AdvanceOnNextRead` too early. The validator's first clock read (behaviour 1, plan:979) then takes the advance, and the request is rejected by the local check at the cap: no read and no 3001. The test passes without reaching behaviour 4's re-check.
    - The evidence sentence "no Warning 3001 for the user, so the check decided `Valid`" (plan:1073-1074) holds only if the due request's own check ran.
  - `Cookie_WhenACheckSpansTheAbsoluteLifetime_ShouldStopWaitingAtTheCapAndReject` (plan:1064-1069). The stray read can be the one whose token the test checks. Its token is also cancelled at the cap, so "the store's token is cancelled" can pass on another read's state.
  - `Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater` (plan:1060-1063) and `DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest` (plan:1882-1883).
    - Each has a probe at `t0 + I - 1 s` or `V + I - 1 s` that renders a page. That page's run is anchored at `t0` or `V`, so the 1 s advance makes it due.
    - An exact read count at `t0 + I` or `V + I` can then fail without any defect.
  - The keep-alive rule (plan:1011-1018) does not name the path its requests take, so the coder would have to guess. A page is the likely guess.
- **Why no earlier record shows it.**
  - The old provider waits on the system clock. Phase 2's tester and M10's S2 proof (plan:453, :2054) both run before Phase 3, so neither can see it.
  - It first appears in Phase 3's `Sessions` run (plan:1595) and then in every later full run.
- **A path the plan already uses avoids it.** `GET /favicon.png` passes the cookie validator, renews or clears the cookie (plan:1079-1080) and renders no component.

### Observations (no change required)

- **X1. Whole seconds.**
  - The keep-alive's existence claim (plan:1015-1016) and OQ-3's "together suffice" (plan:2112-2115) are exact when `I` and `L` are whole seconds, so `D` is too:
    - `⌊D/n⌋ ≥ I`;
    - `D ≤ (n + 1)I - 1 s` gives `⌈D/n⌉ ≤ 2I - 1 s`, so `T ≥ 2I` would already suffice.
  - The guard accepts sub-second values (plan:575-578). The class rule moves the clock by whole seconds (plan:896-898). With a sub-second `I` or `L`, no set of whole-second gaps sums to `D`.
  - The shipped values are whole minutes. One clause in OQ-3, "each a whole number of seconds", would make the claim exact for whatever values H16 fixes.
- **X2. The code-review item's summary of B8 (plan:1395-1396).**
  - It says "that disposal waits for the run's completion handle". When the run is the owner, it disposes the source in its `finally`, before it completes the handle (B8, plan:1275-1276).
  - B8 itself is precise. A reviewer who checks the summary literally would flag correct code.
  - Suggested wording: "a disposal by any owner other than the run waits for that handle".
- **X3. Test 1's condition `I >= 3 s` (plan:1038-1039).**
  - It follows from OQ-3's three conditions only together with the guard's `ValidationDeadline < RevalidationInterval` (plan:576): `I > δ >= 2 s`.
  - Every host that boots satisfies the guard, so the claim holds. OQ-3 just does not say that it relies on the guard.

### Item 1. "Review response, re-review r3", row by row

| # | Pointed text exists | Resolves r3's finding as stated | What remains |
|---|---|---|---|
| J1 | yes:<br>• B7, plan:1248-1259<br>• B8, plan:1266-1288<br>• B11, plan:1320-1343 (field writes :1323-1324, `Dispose`'s section :1327-1328, after-lock order :1339-1343)<br>• code-review item, plan:1393-1399 | Yes, and more strictly than r3's suggested rule:<br>• one owner per source: whoever removes it from the field under the lock;<br>• B7 and B11 read "cancel, then attach the disposal";<br>• a run ended by a discard or by its token disposes nothing.<br>Disposal also waits for the run's completion handle. That closes r3's third consequence too: a disposal inside the canceller's `Cancel` call.<br>See Item 4. | X2 (wording) |
| J2 | yes:<br>• late-invalid case: capture plan:1464-1465, await :1470-1472<br>• disposal case: capture :1478-1479, await :1484-1485<br>• evidence standard :1531-1533 | Yes. Both cases await run A's task before any absence or state assertion. The late-invalid case asserts no 3202 for the user at all (O2, :1472) | — |
| J3 | yes:<br>• `CurrentRun`'s comment, plan:1155-1157<br>• B11, :1332-1338<br>• B12, :1349<br>• change 10, :1544-1548<br>• nested-set case, :1549-1554 | Yes:<br>• B11 states two ways to read `CurrentRun`, and its limit under concurrent writes (:1337-1338);<br>• change 10 awaits run A's task before it reads `CurrentRun` (the second way);<br>• the nested-set subscriber records `CurrentRun` right after its own set (the first way) | — |
| J4 | yes:<br>• the test, plan:1837-1850<br>• references :84, :102, :150, :171, :190, :408 | Yes. No old name remains, and the theory's text still says that M21 is not bound to it | — |
| J5 | yes:<br>• rule, plan:1528-1530<br>• late-invalid setter, :1471<br>• disposal holder, :1485<br>• exit-race holder and deliverer, :1576-1577<br>• "completes successfully" at :1559, :1564, :1582 | Yes. The expected exception is asserted from the first thread's `Completion` (:1583-1584) | — |
| J6 | yes: plan:772-783, :716-719 | Yes. The constants equal appsettings.json's values. The guard test overrides the deadline with `SessionSettingPins.RevalidationInterval` | — |
| J7 | yes:<br>• keep-alive rule, plan:1011-1018<br>• three cap tests, :1034-1039, :1064-1074<br>• OQ-3, :2112-2115 | Yes. Each schedule is computed from `host.Options`, states its condition, and ends in a stop-and-report. The arithmetic holds (Item 5) | N1 (the keep-alive's path)<br>X1, X3 |

O1 is taken in B7 (plan:1254-1257). O2 is taken in the late-invalid case (plan:1472). O3 and O4 are left as they were, as r3 allowed.

### Item 2. H1 to H16

No sentence goes against a decision. None goes beyond one in a way that matters.

- **H1, H9.** B7's new sentence (plan:1254-1257) says that a state stored after `Dispose` is never revalidated. It argues that no production writer or reader reaches a disposed provider, and marks that UNVERIFIED. That concerns a dead provider, not a live session.
- **H2.**
  - J1 adds no seam.
  - `CurrentRun` stays the one test-facing member (plan:768-769, :1344-1349).
  - The completion handle is private state, not a test member.
- **H15.** J1's interleaving is left to code review. H15's order (seam-free test first, then a seam, then argued) governs the B4 window that it names. r3 itself proposed the code-review route for this after-lock rule. The untested part is stated explicitly (plan:1393-1399).
- **H16.** J7 states conditions and a stop-and-report and approves no value (plan:1017-1018, :2104-2115).
- **H3, H4, H11 to H14.** H14 is touched only by J4's rename, which keeps "a test and a record". The rest are not touched in r4.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.

- A search for tolerance, slack, grace, leeway, approximate, margin and skew finds only prohibitions or unrelated uses: plan:223, :242, :323, :351, :2117-2118, and the existing `ClockSkew` fact at :341.
- r4's new text:
  - the keep-alive and cap schedules are test-only;
  - B8 governs disposal only;
  - B7's disposed-provider sentence is the one discussed under Item 2.

### Item 4. J1's ownership rule

Every path holds. I traced it against plan:1266-1288, :1220-1224 and :1339-1343.

**Paths that remove a source from the current-run field.** Each happens under the lock, and each has exactly one owner afterwards.
- **A superseding state set.** The writer owns the source. After its lock it cancels the source, and only once `Cancel` returns does it attach the disposal to the handle (:1272-1275, :1339-1340).
- **`Dispose`.** It owns the source, with the same order (:1251-1252).
- **The run's own sign-out write.** The run owns its source. This covers a non-`Valid` verdict, a refused `Valid`, the cap's `LifetimeExceeded`, and B6's exception path. The run cancels nothing and disposes the source in its `finally`, after its last use of the token and before it completes the handle (:1275-1276, :1341-1342).
- **Not removals.** An applied `Valid` writes no field (:1323-1324). A set after `Dispose` finds the field empty and creates nothing (:1253-1254).

**Ways a run ends.**
- **Through its token (B5), or by a discard (3204 or 3205).** A superseding writer or `Dispose` took the source. The run disposes nothing. The owner's disposal runs only after the handle completes, and the run completes the handle as the last act of a `finally` around its whole body (:1269-1270, :1276-1277).
- **By its own sign-out.** The run is the owner. No one else can take the source, because it is no longer in the field.
- **By a bug.** The handle still completes. A later owner cancels a source that is not yet disposed, then disposes it once the handle has completed.

**A source removed before its writer starts the run.**
- The writer creates the source and the handle in its lock (:1266-1268) and starts the run after it (:1340-1341). In between, a second writer or `Dispose` can take both.
- The source cannot be disposed before the handle completes, and only the run completes the handle. So the run starts with a live, already cancelled token.
- It then ends one of two ways, and in neither does it dispose anything:
  - at its first token-bound wait (B5);
  - or, when C3 or C4 (plan:669-672) returns a local verdict without consulting the token, at B4: superseded (3204) if a writer took the source, disposed (3205) if `Dispose` did.
- Aside, harmless to ownership and to every planned case: an overdue run in this position still makes one reader call, because C5 invokes the reader before the wait observes the token.

**The two safety properties.**
- No `Cancel` on a disposed source: only owners other than the run cancel, and they cancel before they attach the disposal.
- No disposal while the run may still use its token: the run's own disposal follows its last use of the token, and every other owner's disposal waits for the handle.

**The residual (plan:1281-1288) is correctly scoped and marked.**
- The only registration that outlives the run is an abandoned read's linked source on the run's token. The check's other waits are removed before the run completes.
- Learn's `CancellationTokenRegistration.Dispose` page lists no exceptions. Its remark only says that it returns once the callback is unregistered or has finished executing.
- The tolerance the plan needs rests on reading the runtime source, and is marked UNVERIFIED with the reason no test observes it.

### Item 5. J7 arithmetic

The shipped values are `I` = 1800 s, `δ` = 15 s, `T` = 28800 s and `L` = 43200 s.

**The keep-alive rule.** With whole seconds:
- `n = ⌊D/I⌋` gives `D/n ≥ I`, so every gap is at least `I`.
- `D ≤ (n + 1)I - 1 s` gives `⌈D/n⌉ ≤ 2I - 1 s`, so `T > 2I` keeps every gap within `T - 1 s`.
- The cookie stays alive between requests: each renewal sets `ExpiresUtc` to the renewal instant plus `T`, which keeps the span from sign-in (AR-C3).

**`Cookie_AtTheAbsoluteLifetime_ShouldBeRejectedWithoutReadingTheStore`.**
- `D = 43200 - 1800 + 1` = 41401 s, so `n` = 23.
- 41401 = 22 × 1800 + 1801: 22 gaps of 30 min and one of 30 min 1 s.
- The last renewal is at `S + 690 min 1 s` = `cap - I + 1 s`, so the cookie is next due at `cap + 1 s`.
- `cap - 1 s` falls after that renewal (I ≥ 3 s). It is not due, and the cookie is alive.
- The cap is not due and the cookie is still alive there, because `ExpiresUtc = cap - I + 1 s + T > cap`. So only behaviour 1 rejects it, which is what M9 needs.
- The response row's reason for fixing the renewal at `cap - I + 1 s` is right: with a renewal at `cap - I`, the cap request would be due, and C3 inside `CheckAsync` would reject it even under M9.

**The span test and the at-cap `Valid` test, `k` = 5 s.**
- `D = 43200 - 1800 - 5` = 41395 s, so `n` = 22, because 22 × 1800 ≤ 41395 < 23 × 1800.
- 41395 = 22 × 1881 + 13: 13 gaps of 31 min 22 s and 9 of 31 min 21 s.
- The last renewal is at `S + 689 min 55 s` = `cap - k - I`. The request at `cap - k` is due exactly and finds the cookie alive.
- `ApplyBefore = min(cap - k + δ, cap)` = cap, because `k < δ`.
- The largest gap, 1882 s, is within `T - 1 s` = 28799 s.

**OQ-3's sufficient conditions follow.**
- `T > 2I` gives the keep-alive bound.
- `L ≥ 2I + δ` gives `D ≥ I`:
  - for test 1, which needs `L ≥ 2I - 1 s`;
  - for the other two with any `k ≤ δ - 1 s`, which need `L ≥ 2I + k`.
- `δ ≥ 2 s` gives a whole-second `k` with `0 < k < δ`.
- Test 1's `I ≥ 3 s` follows with the guard (X3).
- The shipped values meet all three: 480 min > 60 min, 720 min ≥ 60 min 15 s, and 15 s ≥ 2 s.
- The arithmetic is exact for whole-second values (X1).

### Item 6. Claims stated as fact without a record, a Learn page or UNVERIFIED

**Settled by Learn, checked here.**
- `CancellationToken.Register` throws `ObjectDisposedException` when "The associated CancellationTokenSource has been disposed".
- The `CancellationTokenSource` Thread Safety section excepts `Dispose()`.
- `CancellationTokenRegistration.Dispose` lists no exception.
- `TaskCreationOptions.RunContinuationsAsynchronously` and lock re-entry stand as r3 confirmed them.

**Marked UNVERIFIED.**
- The runtime-source reading in B8 (plan:1284-1287).
- B7's reading that no production path reaches a disposed provider (plan:1256-1257).

**One unstated premise.**
- plan:1601-1603 is true on the shared host. Nothing states, settles or marks the same ordering on the session host, where the tests advance a fake clock right after page responses (N1).
- The scope-disposal timing that N1 depends on is UNVERIFIED, with what would settle it given there.

## Required changes

1. **N1.** Settle where the keep-alive requests and the probes go, and how the at-cap `Valid` test identifies its read.
   - **In the keep-alive rule (plan:1011-1018) and in the probes**, state that on the session host, every request whose principal a later clock advance in the same test makes due goes to a path that renders no component, for example `GET /favicon.png` (plan:1079-1080). The probes are:
     - the `t0 + I - 1 s` request (plan:1062-1063);
     - the `V + I - 1 s` request and the positive-control request of `DemoDisable_ShouldRejectTheDemoCookieAtItsNextDueRequest` (plan:1879-1883).
   - **State how acceptance is asserted there:** a renewing `Set-Cookie` on a due request, and no clearing `Set-Cookie` and no 3101 on a request that is not due.
   - **Or, instead,** settle with a record that the request scope is disposed before the client's call returns, add a stop-and-report, and qualify plan:1601-1603 to say that it holds on the session host as well.
   - **Either way, in `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession` (plan:1070-1074),** state that `AdvanceOnNextRead` is armed only after the due request's own read has been observed. That read is `WaitForCallAsync` on the call number that follows the keep-alive's reads. Its "no 3001" evidence rests on that read.
