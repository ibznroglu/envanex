Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..4e40b6a9beb55fa41beb59d0c2fc6e32141dda80
Head: 4e40b6a9beb55fa41beb59d0c2fc6e32141dda80

## Findings

What I read:
- The plan: the Slicing rationale and the moved-items table (1-99), H11-H18, the revision after Phase 4 with H49-H52
  (896-1034), Goal and Non-goals, DB review (1101-1122), the ADR list (1256-1272), Session bound, Session policy,
  Deletion while serving, B1-B11, Phases 4 and 5 (3180-3528), the mutation table (3532-3577) and OQ-9 (3668-3671).
- `.git/pr7a-end/files.txt` (111 entries) and `modified.diff`; every new file under src/ in the working tree; at HEAD
  Program.cs, both extension classes, appsettings.json, CookieSignInService.cs, EnvanexAuthenticationEvents.cs,
  IdentityService.cs, RefreshTokenService.cs, RefreshTokenConfiguration.cs and DemoAccountSeeder.cs.
- Tests: every fixture under tests/Envanex.IntegrationTests/Fixtures/, and the Sessions and Identity classes where the
  phases meet.
- docs/roadmap.md, ADR 0009 in full, ADR 0008's new line 3, journal 0012 in full; the Phase 4 code review and its r1,
  the Phase 4 db-review, and the Phase 3 code re-review r1 and db-review where the revision cites them.

I compiled and ran nothing and opened nothing under TestResults/. Every runtime claim is UNVERIFIED by me; the green
runs are the tester's on 0b8547e. The code holds on all ten points. The four findings that ask for a change are one
stale comment and three documents that are wrong, incomplete or contradict the plan. None changes behaviour.

### 1. Seams between the phases (high)
- `ValidatedAt` means one thing on every path: the floored first clock read of a check (SessionVerdictService.cs:97-98),
  and for a fresh session the floored sign-in start (CookieSignInService.cs:63, :96-97). The cookie renews with
  `check.ValidatedAt` and keeps `StartedAt` (SessionCookieValidator.cs:89); the circuit re-anchors on it (provider :463).
- `ApplyBefore` is min(t_c + δ, cap) for the cookie, which passes `latestVerdictAt: null` (SessionCookieValidator.cs:79),
  and min(a + I + δ, cap) for the circuit (provider :456-457; SessionVerdictService.cs:108-111). Both apply a Valid only
  strictly before it, from one clock read after the answer (SessionCookieValidator.cs:83-85; the in-lock read at
  provider :211), and both turn a late Valid into LifetimeExceeded at the cap and DeadlineExceeded before it
  (SessionCookieValidator.cs:94-99; M10, M17, M17-cap).
- Cancellation: the cookie hands over RequestAborted and lets OperationCanceledException leave
  (SessionVerdictService.cs:165-174; H25, S2-abort); the circuit hands over its run token and ends quietly on it
  (provider :474-477). On both, the deadline is classified before a store failure (SessionVerdictService.cs:178-194).
- Phase 4 on Phase 1's sign-in: H12's early return (IdentityService.cs:91-101) comes back to CookieSignInService.cs:66-71
  before FindByIdAsync (:80) and SignInAsync (:99), so the form door sets no cookie and the REST door issues no token.
  The marker is a user claim; the verdict compares only the stamp and the role set, so demo sessions follow the same
  rules as any Viewer's.

### 2. Leftovers (high)
- IdentityInfrastructureExtensions.cs:11: F1.
- No comment under src/ still describes the pre-PR session behaviour (grep for the old interval, the base class,
  SecurityStampValidator, ValidateSecurityStampAsync, "not revalidated", Decision 11: no match). The unsliced "PR 7" at
  LoginRateLimitPartition.cs:5, :11, :25, Routes.razor:9 and EnvanexAuthenticationEvents.cs:35 predates the branch and
  still holds for PR 7 as a whole, which the roadmap now splits into 7b and 7c for unsliced names (Phase 5 item 2).
- The deleted SecurityStampRevalidationTests leaves no gap: its registration assertion lives on at
  CircuitSessionRevalidationTests.cs:87-88 and :97-98, and the stamp case is covered on both paths. Every fixture is
  referenced (grep). Auth:Session has one binding and no second reader (point 3).

### 3. Registration and settings at HEAD (high)
- Auth:Session is bound once, guarded and served as the one IOptions instance (JwtAuthenticationExtensions.cs:44-47).
  No Configure, IOptionsMonitor or IOptionsSnapshot of it exists in src/ or tests/ (grep). SessionVerdictService and
  SessionCookieValidator are singletons (:48-49) over singletons; the reader is scoped
  (IdentityInfrastructureExtensions.cs:60) and resolved in the check's own scope, so nothing is captive.
- The cookie's ExpireTimeSpan and sliding come from that instance, with no TimeProvider set (:87-91; M11).
- Program.cs:54-56: one scoped AuthenticationStateProvider, and no IHostEnvironmentAuthenticationStateProvider (M27).
- appsettings.json:28-35 equals H17 and the initializers (EnvanexSessionOptions.cs:19-34); SessionAppSettingsTests reads
  the shipped file.

### 4. Fail closed, end to end (high on the code; the runtime UNVERIFIED)
- Every non-Valid verdict rejects the cookie (SessionCookieValidator.cs:94-101) and signs the circuit out through the one
  Write. A store exception becomes StoreFailed (SessionVerdictService.cs:189-194), not a 500, as
  Cookie_WhenTheStoreThrows_ShouldRejectTheSessionAndStillServeTheErrorPage pins. A pending, faulted or cancelled state
  task publishes anonymous at the set (provider :238-299).
- One path stays open by reading, under an absurd configuration only: O1.

### 5. Logs and error texts (high)
- 1001-1002, 2004, 3001-3003, 3101, and 3201, 3202, 3204 and 3205 carry a user id and a verdict or failure kind,
  nothing else. The seeder's error texts name demo addresses and Identity codes and never the password
  (plan :3264-3268). No stamp value reaches a log, and DeletionWhileServingTests redacts it in test output.

### 6. The tests as a whole (high on the code; the green runs UNVERIFIED)
- DemoDisableRevocationTests boots both shared hosts before any demo write (:72-79). DemoAccountSeederTests resets the
  identity store before and after each case (:68-70). The session pins come before a class's overrides, and
  DeletionWhileServingTests' derived hosts share the session host's singletons.
- H12 changes nothing for the earlier phases' sign-ins. By reading, ResetAccessFailedCountAsync writes nothing when the
  count is already 0. Reading UserManager.ResetAccessFailedCountAsync at v10.0.16 settles that.
- I found no case that can pass for the wrong reason across the phases; each refusal still has its positive control.

### 7. Phase 5, docs/roadmap.md (high)
- All twelve listed changes are present, word for word: :62-64, the paragraph from :76, :180-182, :188, :211, :212,
  :216, :217, and :221-223 directly above :224. Every setting and test name in them exists, and the five LiveCircuit and
  Invoker names are 7b's, as plan :52-57 names them.
- The gate sentences are unchanged and count as plan :3519-3522 expects. "PR 7 (a)" and "\r" have no match. Whether
  either file starts with a BOM is UNVERIFIED; `head -c3 docs/roadmap.md | od -An -tx1` settles it.
- One row that Phase 4 made stale is outside Phase 5's list: F4.

### 8. ADR 0009 and ADR 0008 (high)
- ADR 0009 covers every item of plan :1263-1272. Its mechanism table agrees with the code: RotateAsync checks neither
  lockout nor stamp, and the deletion cascades (RefreshTokenConfiguration.cs:55). One fact is missing: F3.
- ADR 0008:3 agrees with the code. The cookie is revalidated, a lockout ends no session
  (Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid), and a disabled boot deletes every marked account.

### 9. Journal 0012 (high)
- Its line references, test names, the 12:00:14 to 12:29:45 arithmetic, the seven non-Valid verdicts, M21's 12 of 39,
  M15's 7 of 57 and the mechanism claims match the code, apart from F2.

### 10. The revision after Phase 4 and Observed (high)
- H51(1)-(4) and (6) restate the Phase 4 db-review's O1, O2 and O4, and the Phase 3 db-review's DBR-7. H51(5) is N1 of
  the Phase 4 code re-review (r1:45-48). H49's five comment-only files are r1's five.
- The Observed totals agree with the class sizes: 26, 27, 57, 39, 16, 37 (28 + 9) and 9. Sessions grows from 137 to 152
  by DemoDisableRevocationTests' 6 and DeletionWhileServingTests' 9.

### Findings that ask for a change

- **F1: src/Envanex.Infrastructure/Identity/IdentityInfrastructureExtensions.cs:11. Low (comment), high confidence.**
  The summary still says "the three authentication services". Phase 1 added a fourth, ISessionStateReader at :60, next
  to IIdentityService, IRefreshTokenService and IAccessTokenIssuer (:59-62). The line itself predates the branch, and
  the diff touched only :60.
- **F2: docs/journal/0012-session-revalidation-and-the-demo-account.md. Low (document), high confidence.**
  - (a) :205 versus :210. The command is `git diff main...HEAD --stat -- src/ tests/`. Its pathspec limits it to src/
    and tests/, so it omits the four files under docs/ and Directory.Packages.props. The sentence at :210 says that the
    third command lists the files changed outside `thoughts/`.
  - (b) :143-144 says that an enabled boot fails with `DemoAccount.NotMarked` when an unmarked account holds the
    address. If that account holds a role other than Viewer, it fails with `DemoAccount.HasOtherRoles` instead
    (DemoAccountSeeder.cs:104-111, before the marker read at :117). This is the journal's twin of Phase 4's F2, which
    DemoAccountSeeder.cs:18-21 now states correctly.
- **F3: docs/adr/0009-session-revalidation-and-the-demo-account-lifecycle.md:253-254. Low (missing fact), high
  confidence on the plan; the runtime case is UNVERIFIED.**
  - The ADR records the accepted seeder race as "The loser rolls back and fails, and the next boot converges".
  - Plan H51(5) (:944-946) puts a case with no loser into that same race: two enabled boots with different `Demo:Email`
    values can both commit. Two marked accounts then exist until the next boot deletes every marked account not at its
    address (DemoAccountSeeder.cs:130).
  - The plan's ADR list asks for "the accepted seeder-against-seeder race" (:1271), and the ADR does not state this case.
  - A two-provider race settles the runtime case.
- **F4: docs/roadmap.md:213. Low (document contradicts the plan), high confidence.**
  - The row is old :206, which Phase 5 left unchanged. It says that the race "matters only when both are first-seeding
    with the demo on", and it closes in "not scheduled — accepted while production is a single instance".
  - The restriction is stale. Since Phase 4, a disabling boot and a converging boot also write in the lifecycle. Two
    disabling boots both delete the marked accounts, and the loser's delete finds nothing. Two converging boots race on
    one user row. DemoAccountSeeder.cs:48-51 and plan :3248-3252 already name both cases; the race behaviour itself is
    by reading, UNVERIFIED.
  - The closing cell contradicts the plan. The moved-items table sends the race to 7c (:92), and :3252 and OQ-9
    (:3668-3670) say "decided in 7c with the restart model". Every other row whose item the plan sends to 7c now names
    7c: :180, :212 and the new :222. No other "not scheduled" row is a moved item (grep).
  - The coder was right to leave the row, because Phase 5's list is "exactly these changes and no others" (:3432). The
    gap is in that list.
  - H51 kept the two-address case (5) out of Phase 5's texts, so this finding does not ask for that case.

### Observations (no change asked)

- **O1: EnvanexSessionOptionsGuard (as plan :1569-1571 specifies) has no upper bound. UNVERIFIED.**
  - By my reading of Task.Delay's validation, a RevalidationInterval or AbsoluteLifetime above the timer maximum (about
    49.7 days) makes `Task.Delay` at provider :504 throw ArgumentOutOfRangeException.
  - RunAsync's catch-all (:478-482) would log it as SubscriberThrew and end the run. The circuit would then keep its
    authenticated state with no further check and no cap. The same catch takes any other non-cancellation exception,
    such as a logger provider that throws inside CheckAsync. On the cookie path, that exception would be a 500.
  - Only an absurd configuration or a broken contract reaches it. A provider test pinned at I = 50 days and L = 60 days
    settles it. For the planner: an upper bound in the guard would close it.
- **O2: DemoAccountSeeder.cs:48-51 ("The loser fails") omits the same case as F3.** This is r1's N1, which H51(5)
  routed to 7c. If the human adds the case to the ADR, the comment would then say less than the ADR. Changing it is a
  src/ change, with F1's cost (see Required changes, item 1).
- **O3: ADR 0009:232-233, "One query per cookie request that is due".** A re-executed request reads once per
  authentication pass, which is twice: CookieSessionRevalidationTests.cs:602-634 and plan :84. The human may fold this
  into F3's edit.
- **O4: JwtAuthenticationExtensions.cs:12-21.** The summary names the three schemes but not the session services that
  :44-49 now register. It is incomplete, not wrong.
- **O5: the journal's simplifications.**
  - :120 calls M15 "lock'suz", but as applied the mutation took a lock of its own (plan :3560).
  - :154-155 and :181 say that the next boot recovers, but H14 says it does so only if no new conflict occurs. Plan H51(1)
    uses the same loose wording.
  - :111-112 says that the fields change inside one lock, but the test-only `_currentRunTask` is written outside it on
    purpose (provider :52-53, :314).

## Required changes

1. **F1, through the planner.**
   - Correct the summary at IdentityInfrastructureExtensions.cs:11 to name the four services that it registers. Leave
     the code unchanged.
   - Because the file is under src/ and the change lands after d04bd50, item 3 of the PR-end DB check
     (plan :1117-1119) would report it as a code change, and "that phase's db-review runs again". Before the coder
     makes the change, the planner either records the commit beside d04bd50 as H49 does, or has the Phase 1 db-review
     re-run.
   - Then run `dotnet build -warnaserror` and `dotnet format --verify-no-changes`. The comment goes in a commit of its
     own, apart from the docs.
2. **F2, the journal, written by the explainer or the human.**
   - (a) Make :210 match :205. Either the sentence says that the third command lists the files changed under `src/` and
     `tests/`, or the command lists everything outside `thoughts/`, for example
     `git diff main...HEAD --stat -- . ':(exclude)thoughts'`. That command's output is UNVERIFIED until it is run.
   - (b) At :143-144, add that an unmarked account at the address that holds a role other than Viewer fails with
     `DemoAccount.HasOtherRoles`.
3. **F3, the human's decision.** Decide whether ADR 0009:253-254 states H51(5)'s case: both boots commit, and two marked
   accounts exist until the next boot. No agent writes the ADR. If it is added, O2 and O3 can go into the same edit.
4. **F4, through the planner.**
   - Add roadmap :213 to Phase 5's list, or record why it stays as it is.
   - Its text covers every lifecycle write that two boots can race on since Phase 4, not only the first seeding.
   - Its "Closes in" cell agrees with plan :92 and :3252, which say 7c with the restart model, or the plan's routing
     changes instead.
   - The coder then applies the amended list.

After these, a re-review only needs the commits that make them.
