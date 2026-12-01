Verdict: APPROVED
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 2
Range: 10fc45f6e871705b3ca606ae6c74a07426ee999f..87cad93cf5c94d34513b365abf70142b09b81822
Head: 87cad93cf5c94d34513b365abf70142b09b81822

## Findings

### How this re-review was done

- **Scope.**
  - This review covers the fix commit 87cad93 (parent b2e67fd). It answers re-review r1's R3 and R4 (NEEDS_REVISION on 63c1ac3,
    committed as b2e67fd).
  - The rest of Phase 2 stands as the Phase 2 code review and r1 found it.
- **Citations.**
  - Every file:line refers to that file at HEAD as I read it. `plan:N` is line N of the plan at HEAD (blob 9425486a, per the
    caller). `r1 :N` and `r15 :N` are lines of those review files.
  - R3 replaces two lines with three, so r1's citations into CookieSessionRevalidationTests.cs after its old :460 are one
    lower here. The H24 case is :447-513, the event call is :490, `WaitForCallAsync(1)` is :491, and the null check is :499.
  - EnvanexAuthenticationEvents.cs keeps r1's numbers.
- **Read in full:**
  - EnvanexAuthenticationEvents.cs and JwtAuthenticationExtensions.cs at HEAD;
  - re-review r1.
- **Read in part:**
  - CookieSessionRevalidationTests.cs:84-103 and :420-529;
  - CookieSchemeOptionsTests.cs:55-99;
  - SessionReaderControl.cs:67-75 and :157-182;
  - r15 :137-196 (section 4) and :250-411 (Q1, Q2, the observations and the UNVERIFIED list);
  - the plan at :450-469 and :1518-1557.
- **Grep:**
  - in src:
    - `.Events =`, `EventsType`, `ConfigureApplicationCookie`, `PostConfigure` and `Configure<`/`ConfigureAll<CookieAuthenticationOptions>`;
    - `IConfigureOptions`, `IConfigureNamedOptions`, `IPostConfigureOptions`, `AddOptions<` and `CookieAuthenticationOptions`;
  - in tests: the same terms;
  - `AddCookie`, `AddAuthentication`, `AddScheme` and `AddPolicyScheme` in src and tests;
  - "unreadable" in src, case-insensitive, and `ISessionStateReader` in src;
  - in the plan: "unreadable", "never reaches", "named options", "options' `Events`", and the old R3 comment's phrases
    ("raises OnValidatePrincipal", "instance the cookie handler", "handler raises").
- **Learn.**
  - Fetched:
    - `CookieAuthenticationEvents.ValidatePrincipal` and `CookieAuthenticationEvents.OnValidatePrincipal` (aspnetcore-10.0);
    - `AuthenticationBuilder.AddScheme` (aspnetcore-10.0);
    - `IOptionsMonitor<TOptions>.Get(String)` (net-10.0-pp).
  - Searched: the `CookieExtensions.AddCookie` overloads.
- **No shell.**
  - I built, ran, diffed and mutated nothing.
  - The commits, blobs, name-status, diff stat and diff are the caller's, taken as given.
  - Every runtime claim below is UNVERIFIED and names what settles it.
  - The cookie handler's ASP.NET Core version stays UNVERIFIED, as r15's Q2 found.
- No connection string, password, password hash or security stamp is quoted here.

### Summary

- **R3 (r1 F5)** is met.
  - The comment is r1's wording word for word.
  - Each claim in it holds in Envanex's code at HEAD.
  - It no longer states as settled anything r15's Q2 left UNVERIFIED.
- **R4 (r1 F6)** is met.
  - The remark ends exactly as r1 asks.
  - "unreadable" is gone, and nothing states the unprotectable-cookie case as settled.
- **Point 3** is met. Only those comment lines changed, nothing else was rewrapped, and no plan text is needed.
- No new finding.

### F1 - R3, CookieSessionRevalidationTests.cs:459-461 - met

**The wording.**
- Joined, :459-461 read: "The real cookie scheme and its named options. Every events instance the scheme's AddCookie
  callback assigns has the same method as its OnValidatePrincipal, so the call below reaches the scheme's session check."
- That is r1's R3 wording (r1 :402-404) word for word, and it keeps everything R3 said to keep (r1 :398).

**Each claim, against Envanex's code at HEAD.**
- **"The real cookie scheme."** :462-464 takes it from the host's `IAuthenticationSchemeProvider`, behind the control at
  :464.
- **"and its named options."**
  - :465-467 reads `IOptionsMonitor<CookieAuthenticationOptions>.Get(EnvanexAuthenticationSchemes.Cookie)` from the
    host's root services, as :93-95 reads them.
  - Learn, `IOptionsMonitor<TOptions>.Get`: "Returns a configured `TOptions` instance with the given `name`."
  - Learn, `AuthenticationBuilder.AddScheme`: `authenticationScheme` is "The name of this scheme", and
    `configureOptions` is "Used to configure the scheme options."
  - CookieSchemeOptionsTests.cs:78-88 already reads the same named instance from the root monitor. It asserts the
    callback's `ExpireTimeSpan` and `SlidingExpiration` (JwtAuthenticationExtensions.cs:90-91), values that no other code
    sets. That shows the scheme-level wiring once the test is green in /gate.
- **"the scheme's AddCookie callback."**
  - This is JwtAuthenticationExtensions.cs:76-102, the only `AddCookie` in src or tests. Tests add no scheme and no
    authentication of their own (Grep).
  - "AddCookie callback" is that file's own term (:37).
- **"Every events instance [it] assigns."**
  - The callback assigns `cookie.Events = EnvanexAuthenticationEvents.Cookie` (:101). That is the only assignment of
    cookie events in src: the other `.Events =` hit is the bearer's, at :107.
  - `Cookie` is `=> new() { ... }` (EnvanexAuthenticationEvents.cs:56-60; :48, "A new instance per call"). So each run of
    the callback assigns a fresh instance, and "every" is the right quantifier.
- **"has the same method as its OnValidatePrincipal."**
  - Each instance sets `OnValidatePrincipal = ValidateCookiePrincipalAsync` (:59).
  - The comment says "same method", not "same delegate", so it holds whether or not the compiler caches the
    method-group delegate.
- **"so the call below reaches the scheme's session check."**
  - "The call below" is :490's `options.Events.ValidatePrincipal(context)`, the case's only event call. The phrase
    "reaches the scheme's session check" fixes that referent.
  - `ValidateCookiePrincipalAsync` resolves `SessionCookieValidator` from `RequestServices` and calls its
    `ValidatePrincipalAsync` (:83-84). That is the session check that :15 names.
  - Nothing in Envanex replaces the callback's instance on the named options. src has none of these: `EventsType`,
    `ConfigureApplicationCookie`, `PostConfigure`, `Configure<CookieAuthenticationOptions>`, or an options-configurator
    type. Tests only read the cookie options (Grep). r15 section 4 (r15 :153-165) found the same.
  - Learn's aspnetcore-10.0 pages do not spell out the step from `ValidatePrincipal` to `OnValidatePrincipal`. Both say
    only "Invoked to validate the principal." r15 section 4 relied on that step, and it is not in Q2's UNVERIFIED list.
  - The case checks the whole conclusion itself:
    - :491's `WaitForCallAsync(1)` fails after a 10 s real-time bound (SessionReaderControl.cs:71, :157-182);
    - the only resolver of `ISessionStateReader` in src is SessionVerdictService.cs:253;
    - so a call that did not reach the check would make no read and would fail at :491. It could not pass.
  - Under r1 O3 (r1 :353-360), this sentence is therefore of the first kind: it states what the annotated case rests on,
    and the case checks it. It is UNVERIFIED until the /gate record shows the case green.

**Against r15 Q2's UNVERIFIED handler-side list (r15 :389-397), item by item.**
- The context the handler builds from `Context, Scheme, Options, result.Ticket`: not mentioned.
- The handler's `await Events.ValidatePrincipal(context)`: not mentioned. "The call below" is the test's own call.
- `Events` taken from `Options.Events` when `EventsType` is null: not mentioned. The comment names only what the callback
  assigns.
- Nothing read from the context after a throw: not mentioned.
- The handler's options being the cached named instance: not claimed. "Every events instance" makes the sentence true
  whichever instance the handler holds. That is r15's own "every instance the callback builds carries the same delegate"
  (r15 :396-397).
- The word "handler" no longer appears in the comment. The old second half ("the options' Events are the instance the
  cookie handler raises OnValidatePrincipal on"), which r1 F5 found stated as settled, is gone.

So the comment says only what Envanex's code at HEAD shows, and no longer states as settled anything Q2 left UNVERIFIED.

### F2 - R4, EnvanexAuthenticationEvents.cs:15-17 - met

- **The text.** :16-17 now end "…whose auth cookie the handler reads as / an unexpired ticket; an expired cookie never
  reaches it." That is the ending r1's R4 gives (r1 :405-406), word for word.
- **No "unreadable".**
  - The word no longer appears in the file. The remaining hits in src are:
    - `SessionVerdict.PrincipalUnreadable` and its uses (SessionVerdict.cs:12; SessionVerdictService.cs:52, :62, :68,
      :102);
    - an unrelated message at RefreshToken.cs:143;
    - vendored bootstrap source maps.
  - So the remark no longer collides with `SessionVerdict.PrincipalUnreadable`, the second defect r1 F6 named
    (r1 :315-320).
- **Nothing states the unprotectable-cookie case as settled.**
  - Neither the remark nor any other comment in the file says what happens to an auth cookie the handler cannot
    unprotect. The other remarks, at :47-55, :65-74 and :81-82, concern the 302, the bearer challenge and the per-request
    resolution.
  - The positive clause is unchanged from R1 and was approved in r1 F1. It covers that case only by implication, which
    r1 F6 accepted (r1 :311-313).
  - Point B's standard is met.
- **Nothing else changed in the remark.**
  - :15 and :16 are untouched, and the `<see cref>` and `<c>` elements are intact.
  - The coder reports that `dotnet build -warnaserror` succeeded on it. That stays UNVERIFIED until the /gate record.

### F3 - Only those comment lines changed; nothing rewrapped; no plan text needed - met

- **The diff (the caller's).**
  - EnvanexAuthenticationEvents.cs `@@ -14,7 +14,7 @@`: one `///` line is replaced by one (:17), with :14-16 and :18-20
    as unchanged context.
  - CookieSessionRevalidationTests.cs `@@ -456,8 +456,9 @@`: two `//` lines are replaced by three (:459-461), with
    :456-458 and :462-464 as unchanged context.
  - `--stat` shows 4 insertions and 3 deletions, exactly those lines.
- **Nothing else.**
  - No code line, attribute, member or using directive changed.
  - :16 was not rewrapped to absorb the shortened :17. Nothing outside the two comments was reflowed.
  - `git diff --name-status 63c1ac3 HEAD -- src tests` lists only these two files, and `.claude` is unchanged since
    1286ea1 (the caller's output).
- **Consistency.**
  - The blob ids the caller gives for HEAD (ab79e9d…, 7982128…) match the diff's `index` lines.
  - The text I read at :15-17 and :459-461 matches the diff's `+` lines.
- **No plan text.**
  - The plan quotes neither old comment (Grep). Its only "never reaches", at plan:243, concerns another case.
  - plan:1528 ("called on those options' `Events` as the cookie handler calls it", citing Learn) and plan:1536-1537
    ("The test reaches that object as the `Events` of those options") describe the call and the scheme-level wiring. The
    new comment agrees with both and contradicts neither.
  - So, as r1 said (r1 :393-394), R3 and R4 are like the Phase 2 code review's R1 and R2, which changed no plan text
    (plan:458-459).
- **Line shift.** Lines of CookieSessionRevalidationTests.cs after the old :460 moved one lower, as the caller states. The
  null check is now :499. This is not a finding.

### F4 - Validation - the coder's account only

- **What the coder reports.**
  - `dotnet build -warnaserror` and `dotnet format --verify-no-changes` succeeded.
  - Read-only checks of the diff, the worktree, the line endings and the BOMs were clean.
  - No tests ran in this comment-only turn, as in Phase 1 (260cb61).
- **None of this is evidence; the tester's /gate record is.** R3 and R4 change comments only and should change no test
  count. r1 F7 records Sessions 80, and 155, 169 and 517 in the full run.

### Observations (no change required)

- **O1 - r1's open items carry forward with the shifted numbers.**
  - r1 F3 found that S2-abort turns the H24 case red at its null check alone. That check is now :499, not :498, so
    `mutations/S2-abort.txt` should show the red there.
  - r1 O1 (the HTTP case's :424 under S2-abort) and r1's handler-side UNVERIFIED items stand as r1 left them.

### UNVERIFIED claims and what settles each

- **The commits, blobs, name-status, diff stat and diff:** the caller's output, taken as given.
- **The coder's build and format results:** the tester's /gate record.
- **That both files are LF with no BOM:**
  - `git ls-files --eol -- src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs tests/Envanex.IntegrationTests/Sessions/CookieSessionRevalidationTests.cs`;
  - `git diff --check HEAD~1 HEAD`;
  - `dotnet format --verify-no-changes` in /gate.
- **That the H24 case is green at HEAD,** which is what makes :491 show that the call reaches the session check: the
  /gate record.
- **That CookieSchemeOptionsTests.cs:78-88 is green,** which shows the callback's settings on the root monitor's named
  instance: the same record.
- **That `CookieAuthenticationEvents.ValidatePrincipal` invokes `OnValidatePrincipal` at the project's runtime, and that no
  framework post-configure replaces `Events` on the named cookie options:**
  - the case's :491, green in /gate;
  - or the source at the handler's version, found as r15 Q2 says.
- **That S2-abort turns the H24 case red at :499 alone, and that the HTTP case stays green under it (r1 F3, O1):**
  `mutations/S2-abort.txt`.
- **The handler side (r15 Q2; r1 :371-380):** unchanged. It is settled by the handler's version and its source at that
  commit. The version itself stays UNVERIFIED.
- **That an expired cookie never reaches the check, and the once-per-pass counts:** the idle case and the two
  re-execution cases, green in /gate (r1 F6).
- **That a cookie the handler cannot unprotect never reaches the check:**
  - This is still UNVERIFIED, and the remark no longer states it.
  - Either of r1's two ways settles it (r1 :381-383): reading the handler's source at its version, or a test that replays
    a tampered auth cookie.

This verdict is on the fix commit 87cad93. It approves no deploy, and no finding loosens #16 or any other deploy gate.

## Required changes

None.
