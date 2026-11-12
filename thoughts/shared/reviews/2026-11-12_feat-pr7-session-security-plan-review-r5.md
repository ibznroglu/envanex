Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..0f73ae8e28ffc1b253a8d18d97924a586f3f62e2
Head: 0f73ae8e28ffc1b253a8d18d97924a586f3f62e2

## Findings

`plan:N` is line N of the plan at `0f73ae8`.

### What I read and what I could not do

I read:
- the whole plan and the fourth re-review;
- these source files:
  - Program.cs, CookieSignInService.cs, Login.razor and EnvanexAuthenticationEvents.cs;
  - JwtAuthenticationExtensions.cs and IdentityInfrastructureExtensions.cs;
  - the current RevalidatingIdentityAuthenticationStateProvider.cs;
  - Envanex.Web.csproj:4 and the `wwwroot` listing;
- these test files:
  - CookieAuthHelper.cs, EnvanexWebApplicationFactory.cs, SqlServerFixture.cs and DatabaseCollection.cs;
  - SecurityStampRevalidationTests.cs and AnonymousExemptionTests.cs:1-200;
  - the `Demo:Enabled` pins of the two rate-limited factories;
  - the `Set-Cookie` assertions in SignOutPageTests.cs:50-53 and LoginPageTests.cs:79-133;
  - the test tree;
- the Learn pages for `CookieValidatePrincipalContext.ShouldRenew` and `CookieSlidingExpirationContext.ShouldRenew`.

I have no shell, so nothing was built, run or diffed.

I took the advisor's hunk map as given, and I read every section it names:
- the session-host request rule, the keep-alive and the five tests it changes;
- the Phase 3 note, OQ-3 and the code-review item;
- the response rows that now say "since r4".

The code anchors in those sections match the files:
- CookieAuthHelper.cs:54;
- Program.cs:152, :171, :186 and :193;
- IdentityInfrastructureExtensions.cs:34;
- EnvanexWebApplicationFactory.cs:43, :63 and :78-82;
- SqlServerFixture.cs:228-236.

H1 to H16 bind. Any runtime or framework claim below that no Learn page or advisor record settles is marked UNVERIFIED, with what would settle it.

### Required

**Y1. The session-host request rule covers clock advances in the same test only. The session host's clock is shared and only moves forward, so a later test's advance can still fire a run that an earlier test's page started.**
plan:914-929, :903-909, :1645-1651, :1041-1052, :1111-1117.

- **What the plan says.**
  - The rule (plan:916-918) sends a request to `GET /favicon.png` only when "a later clock advance in the same test" makes its principal due or brings it to its cap. A signed-in page is still allowed when no later advance in its own test makes it due.
  - Its premise (plan:924-928, UNVERIFIED) is that a request scope's disposal "can lag behind the client's call". The plan puts no bound on that lag.
  - The plan then claims more than the rule delivers: "The rule removes the dependency on that order instead of settling it" (plan:928-929), and "that rule keeps the lag from mattering" (plan:1649-1651).
- **Why the same-test scope is not enough.**
  - Every class on the session host shares one clock, and "the clock only moves forward" (plan:909). So some later test's advance makes every permitted signed-in page due.
  - If the earlier request's scope is still undisposed by then, its run fires in the later test. It checks the store for the earlier test's user.
  - Per-user filters (plan:908-909) protect the later test only if it uses a different user. But the class rules make users unique per class, not per test (plan:903-905). Only the lockout cases (plan:905) and `DeletionWhileServingTests` (plan:1943) get users of their own.
  - In `CookieSessionRevalidationTests`, these cases advance nothing after their requests, so the rule lets them render pages:
    - `Cookie_BeforeTheIntervalElapses_...` (plan:1060), `Cookie_OnceDue_...` (plan:1061-1062) and `Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid` (plan:1066-1067);
    - the sequential and parallel cases (plan:1088-1092);
    - the two re-execution cases (plan:1093-1096).

    The plan leaves the first five cases' paths to the coder.
- **When a stray run reads.**
  - A run reads only if it fires before its `ApplyBefore`. Otherwise C4 (plan:684-685) ends it with no read, and it signs out. So it reads only when the later test's first advance past `ValidatedAt + I` lands before `ValidatedAt + I + δ`.
  - Take an earlier test that ends on a freshly validated page principal, as `Cookie_OnceDue_...` and the parallel case do. Its run fires within `δ` of its due time when the next test's first gap is less than `I + δ`.
  - **With the shipped values:**
    - The span and at-cap `Valid` keep-alives use gaps of `I + 81 s` and `I + 82 s`. Those overshoot by more than `δ`, so a stray run cannot read there.
    - The at-cap keep-alive uses gaps of `I` and `I + 1 s`, and "past the interval" is `I + 1 s` (plan:1056). A stray read can land in those tests, and a test that counts reads then fails without any defect.
  - **With an interval that is short against the lifetime,** the keep-alive gaps fall within `δ` of `I`.
    - Example: `I` = 10 min, with the other shipped values. It meets every OQ-3 condition and the guard.
    - The span keep-alive then has `D` = 42595 s and `n` = 70, so its gaps are 608 s and 609 s. That is 8 s and 9 s over `I`, under `δ` = 15 s.
    - A stray run for the same user then reads at the first keep-alive request, so the user's count after the keep-alive is at least `n + 1`.
    - In `Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession`, `WaitForCallAsync(n + 1)` is then already complete when the due request is sent. So the test can arm the advance before the due request's first clock read.
    - That read then sees the cap. The local check rejects with no read and no 3001, and the test passes without reaching behaviour 4. This is M10's only bound test (plan:2104).
- **Severity.**
  - The lag would have to outlast the end of one test, the next test's set-up and its sign-in. That is far rarer than the lag that N1 removed within a test.
  - Whether it can happen is UNVERIFIED. No source reading can bound a scheduling delay, which is why N1 removed the dependency instead of settling it.
  - The fix is one sentence.

### Observations (no change required)

- **Z1. The favicon claim's footing (plan:918-919).**
  - The rule cites `StaticAssetRequest_WithARevokedSessionPastTheInterval_ShouldServeTheAssetAndClearTheCookie`, which shows clearing only.
  - Renewal on favicon rests on three facts:
    - Program.cs:186 runs `UseAuthentication` before `MapStaticAssets` at :193;
    - the selector sends every non-`/api` path to the cookie scheme (JwtAuthenticationExtensions.cs:61-64);
    - Learn's `CookieValidatePrincipalContext.ShouldRenew` says "If true, the cookie will be renewed".
  - `favicon.png` exists in `wwwroot`, and the shared Testing host serves it (AnonymousExemptionTests.cs:159-166).
  - Every keep-alive request asserts the renewal, so a wrong premise would show as a red test. Citing these three facts would make the claim's footing explicit.
- **Z2. The not-due probe observable (plan:920-922).**
  - A request shows "no clearing `Set-Cookie` and no 3101" in three cases: it was accepted, it carried no auth cookie, or it failed with a 500 before the validator rejected it.
  - Each affected test still decides on a rejection that carries the user's 3101, so nothing passes falsely.
  - Adding "answers 200" would make each probe stand on its own.
  - By my reading of Learn's sliding rule, "no auth `Set-Cookie` at all" would also hold, as at LoginPageTests.cs:93. Learn's `CookieSlidingExpirationContext.ShouldRenew` is initially true only when the cookie is more than 50% expired, and under `T > 2I` no probe's cookie is past half its idle span.
  - The DemoDisable positive control is now a not-due favicon request. It shows only that the local check passes, where the old page control also showed that the cookie authenticated. Naming `UserMissing` in that test's deciding 3101 would close the difference.
- **Z3. The sign-in sentence (plan:922-924)** gives only the redirect as its reason.
  - The POST also renders `/login` (Login.razor:54-77). It renders with the request's principal, which is anonymous because the client created at CookieAuthHelper.cs:138 holds no auth cookie when it posts.
  - By B2 (plan:1249), an unauthenticated state starts no run, so the conclusion holds.

### Item 1. "Review response, re-review r4"

| # | Pointed text exists | Resolves r4's finding as stated | What remains |
|---|---|---|---|
| N1 | yes:<br>• rule, plan:914-929<br>• keep-alive, plan:1047-1050<br>• at-cap, plan:1072-1073<br>• stamp, plan:1101-1102<br>• span, plan:1107-1109<br>• at-cap `Valid`, plan:1112-1117<br>• Phase 3 note, plan:1645-1651<br>• DemoDisable, plan:1931-1933 | Yes, r4's first option:<br>• a request whose principal a later advance in the same test makes due goes to a path that renders no component;<br>• "or brings to its cap" is stricter than r4 asked;<br>• acceptance and rejection are asserted as r4 listed;<br>• the at-cap `Valid` test arms only after the due request's own read, `WaitForCallAsync(n + 1)`, and its "no 3001" evidence rests on that read;<br>• the span test checks that read's token | Y1 (later tests)<br>Z1-Z3 |
| X1 | yes: keep-alive plan:1046-1047; OQ-3 plan:2163 | Yes | — |
| X2 | yes: plan:1439-1440, in r4's wording | Yes | — |
| X3 | yes: at-cap condition plan:1074-1076; OQ-3 plan:2165-2166 | Yes | — |

The earlier response rows that point at r4's changes now say so: row 2 (plan:83), row 12 (:93), row 16 (:97), r1 F11 (:152), r3 J1 (:187) and r3 J7 (:193).

"No mutation row changes" holds: M9 and M10 (plan:2103-2104) are unchanged, and both still bite (Item 4).

### Item 2. H1 to H16

No sentence goes against a decision, and none goes beyond one.

- **H1, H9.** The rule, the favicon assertions and the arming are all test-side. They move no bound and change no verdict.
- **H2.** No seam is added. `CurrentRun` stays the one test-facing member (plan:781-782).
- **H16.**
  - OQ-3's "each value a whole number of seconds" (plan:2163) is a premise of a sufficiency claim, not a limit on the human's choice.
  - No value is approved.
  - Values that miss a test's condition still end in a stop-and-report (plan:1050-1052, :2166-2167).
- **H3, H4, H7, H11 to H15.** Not touched in r5.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.

- A search for tolerance, slack, grace, leeway, approximate, margin and skew finds two kinds of match:
  - prohibitions: plan:83, :236, :255, :336, :364 and :2169-2170;
  - the existing `ClockSkew` fact, plan:354.
- Arming the advance "to the cap" (plan:1113-1114) is a test action. It moves the fake clock to the cap that the bound already names.

### Item 4. N1's rule and where it is applied

**Within one test, no session-host test renders a signed-in component and then advances the clock to or past that principal's due time or cap.**

- **Keep-alive** (plan:1047-1050): every request goes to favicon.
- **At-cap test** (plan:1068-1076): the keep-alive and both final requests go to favicon. The request at `cap - 1 s` is one that "brings to its cap" covers.
- **Stamp test** (plan:1097-1102):
  - the request at `t0`, in flight across both advances, goes to favicon;
  - the probe at `t0 + I - 1 s` goes to favicon;
  - the request at `t0 + I` is rejected.
- **Span and at-cap `Valid` tests** (plan:1103-1117):
  - The keep-alive goes to favicon.
  - The due request at `cap - k` goes to a page. The rule allows that for a rejected request (plan:922).
  - The advance to the cap happens during that request, so any render would come after it.
  - Under M10 the request is accepted. The render then sets a principal that is already at its cap, which B2 (plan:1250-1253) publishes as anonymous with no run.
- **DemoDisable** (plan:1930-1933): the positive control and the `V + I - 1 s` probe go to favicon. The request at `V + I` is rejected.
- **Form-door deletion case** (plan:1954-1958), on a derived host: the sign-in renders no signed-in page (Z3), and its first request after the advance is rejected.
- **Provider-level classes** make no page request on the session host.
  - `StaticRender_ShouldWriteTheAuthenticationStateOnce` runs on a host derived from the shared factory (plan:1457-1458).
  - That host's clock is real: EnvanexWebApplicationFactory.cs replaces no `TimeProvider`, IdentityInfrastructureExtensions.cs:34 registers `TimeProvider.System`, and no Blazor test uses a fake clock.
- **The other Phase 2 cases** leave their path open. The rule governs them and permits a page only when no later advance in that test makes the principal due. Across tests, that permission is Y1.

**In the cap tests, call `n + 1` is the due request's own read, within the test.**

- **The sign-in makes no read.** Neither the GET nor the POST of `CookieAuthHelper.SignInAsync` carries an auth cookie (CookieAuthHelper.cs:135-160).
- **Each keep-alive request makes exactly one read.**
  - It is due, because every gap is at least `I` after the last renewal.
  - Favicon answers 200, so nothing is re-executed and the request makes one authentication pass (plan:1030-1035).
- **No run exists for the user,** because of the rule.
- **The arming cannot land on an earlier clock read of the due request.** Every clock read before its check comes before read `n + 1`. Whichever read then takes the advance, the validator's application-time read sees the cap, so the "no 3001" evidence (plan:1115-1117) holds.
- **Across tests,** call `n + 1` can be another test's read under the conditions in Y1.

**M9 and M10 still bite.**

- **M9** (plan:2103), with no local check: the favicon request at the cap is not due, so it is accepted with no clearing `Set-Cookie` and no 3101. The test expects both.
- **M10** (plan:2104), with no re-check: the `Valid` is applied, the page passes the fallback policy, and the request answers 200 instead of 302.

**The arithmetic holds.**

| Test | `D` | `n` | Gaps | Last renewal |
|---|---|---|---|---|
| At-cap | 41401 s | 23 | 22 of 1800 s, 1 of 1801 s | `S + 690 min 1 s` |
| Span and at-cap `Valid`, `k` = 5 s | 41395 s | 22 | 13 of 1882 s, 9 of 1881 s | `S + 689 min 55 s` |

`I >= 3 s` follows from `I > δ >= 2 s` (X3).

### Item 5. Claims stated as fact without a record, a Learn page or UNVERIFIED

- **Marked:**
  - the lag premise and its TestHost reading (plan:924-929, :1648-1649);
  - the framework readings that the rule relies on through B1 and B2 (plan:1232-1233, :1243-1246, :1398-1405).
- **Settled by code and Learn rather than by the source cited:**
  - favicon passes the validator and renews (Z1);
  - the sign-in renders no signed-in page (Z3).
- **Not found:** an unmarked framework or runtime claim of consequence in r5's text.
- **My own claims, UNVERIFIED:**
  - That the lag can outlast a test boundary (Y1).
  - In Y1's second option: that the re-executing middleware disposes its scope before the response completes (Program.cs:152, :171). To settle it, read `StatusCodePagesExtensions` and `ExceptionHandlerMiddlewareImpl` at the pinned version.

## Required changes

1. **Y1.** In the session-host request rule (plan:914-929), close the case where a later test fires a run that an earlier test's page started. Take either option:
   - **Users of their own.**
     - Require that a test which renders a component with a signed-in principal on the shared session host signs in a user that no other test signs in, as each lockout case does (plan:905).
     - Give the reason: the host's clock only moves forward, so a later test's advance makes that principal due. A run whose scope disposal lags past the end of its test can then read or sign out only for that user.
   - **A wider rule.**
     - Extend the rule to advances in later tests too. Then no request accepted with a signed-in principal renders a component on the session host.
     - Say how the two re-execution cases (plan:1093-1096), which must render a page, are covered. Either give them users of their own, or state, marked UNVERIFIED, that the re-executing middleware disposes its scope before the response completes (Program.cs:152, :171).

   Either way, limit two claims to what the plan then covers: "The rule removes the dependency on that order" (plan:928-929) and "that rule keeps the lag from mattering" (plan:1649-1651).
