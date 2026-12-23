Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 4
Range: f288eec1a471a21182cd25df56ff4063ad698906..10f6885f11e10dc44609d1d6cf7af38b503f2fcc
Head: 10f6885f11e10dc44609d1d6cf7af38b503f2fcc

## Findings

What I read:
- Plan: plan:2941-3274 (Phase 4), plan:1202-1246 (Deletion while serving), plan:137-151 (H12-H14),
  plan:1774-1869 (session-host rules) and plan:3413-3419 (M18-M28).
- The commit: `.git/p4-r1/phase4.diff` and all 13 files at 10f6885.
- Production neighbours: LoginCommandHandler.cs, CookieSignInService.cs, Login.razor,
  IdentityRoleSeeder.cs, IdentityInfrastructureExtensions.cs, IdentitySeedingExtensions.cs,
  RefreshTokenConfiguration.cs, EnvanexIdentityDbContext.cs and both Identity migrations.
- Fixtures: CountingUserManager, IdentitySeeder, SqlServerFixture, SessionTestHost,
  SessionTimeProvider, CookieAuthHelper, CapturingLoggerProvider, SessionPrincipalFactory and
  EnvanexWebApplicationFactory, plus CircuitSessionRevalidationTests as the Phase 3 pattern.

I compiled and ran nothing. Every runtime claim below rests on the caller's report of green runs and
is UNVERIFIED by me. The code is correct on all seven points. The three findings that ask for a
change are comments in DemoAccountSeeder.cs that are false for a path the code actually takes.

### Point 1: the outcome table (high confidence, code reading)

| Row | Branch in DemoAccountSeeder.cs | What it writes |
|---|---|---|
| 1 | :105-108 returns `HasOtherRoles` | Nothing. It runs before the marker read (:114) and the roles (:143) |
| 2 | :117-124 returns `NotMarked` | Nothing |
| 3 | :129-139 returns `HasOtherRoles(Describe(account))` | Nothing |
| 4 | :143 roles; :145-147 all three flags true | :158 begin; :161-173 deletes; :179-199 create and mark; :202-215 lockout off; :217-230 Viewer; :232 commit |
| 5 | :146 flag = `LockoutEnabled`; :147 flag = no roles | When nothing is due, :149-152 returns with no transaction. The password is never touched |
| 6 | :143, then :149-152 | Roles only |
| 7 | :129-139 | Nothing, roles included |
| 8 | `configuredId` is null, so :127 takes every marked account | :161-173, then :232 |

- A refused boot writes nothing, roles included. All three refusals, and the password guard at :94,
  come before :143.
- A disabled boot never reads `Demo:Email`. `FindByEmailAsync` sits inside `if (options.Enabled)`
  (:92-110). Every later use of `options.Email` (:121, :187, :198, :213, :227) needs either `create`
  (which requires Enabled) or a non-null `configured`.

### Point 2: the transaction (high on the code; the runtime is UNVERIFIED)

- Every lifecycle write runs between `BeginTransactionAsync` (:158) and `CommitAsync` (:232):
  DeleteAsync :165, CreateAsync :181, AddClaimAsync :192, SetLockoutEnabledAsync :207, AddToRoleAsync
  :221. They come in the plan's order.
- The context and the manager both come from the one lifecycle scope (:82, :84-85).
  `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext`
  (DemoAccountSeederTests.cs:624) checks that they share it.
- The roles commit before the transaction, in their own scope (:143; IdentityRoleSeeder.cs:25).
- No failure reaches the commit:
  - every `IdentityResult` failure returns before :232 (:167-172, :183-188, :194-199, :209-214,
    :223-229);
  - SeedAsync has no catch, so an exception leaves through the `await using` at :158, which disposes
    the transaction before the scope.
- That this disposal rolls back is UNVERIFIED by me. The rollback theories (:477, :519) settle it.

### Point 3: unmarked accounts (high)

- Deletions come only from `toDelete`, which is a subset of `marked` (:114, :127).
- The marker is added only to the account created at :179.
- Lockout and Viewer touch only `configured`, which is either that new account or, by :117-124, a
  marked one.
- An unmarked account at `Demo:Email` that holds another role is refused at :105, before anything
  else runs.

### Point 4: IdentityService (high)

- :83 is the plan's condition.
- :91-101 keeps the reset's result and returns `InvalidCredentials` before `GetRolesAsync` (:107).
- What follows the early return at each door:
  - REST: it stops at LoginCommandHandler.cs:41-45, with no IssueAsync and no token.
  - Form: it stops at CookieSignInService.cs:66-71, with no `FindByIdAsync` (:80) and no
    `SignInAsync` (:99). Login.razor:66-75 then only sets the error message.
- No code in Envanex.Web references `EnvanexIdentityDbContext` or calls `SaveChanges` (grep), so
  nothing later in the request resends the stale update.
- The success path calls in the same order as before (:50, :61, :63, :91, :107).

### Point 5: IssueAsync (high)

- The filter (:68, :347-348) catches only an inner `SqlException` 547.
- The table has one FK (`FK_RefreshTokens_AspNetUsers_UserId`, AddRefreshTokens.cs:36-37) and no
  check constraint in either Identity migration, so the remark at :342-346 holds today.
- :74 clears the tracker, as RotateAsync does at :184.
- :76 logs 2004 at Information, with the user id and no email (:369-373).
- RefreshTokenServiceTests.cs:99 asserts the same error instance, an empty tracker and no row.

### Point 6: tests and fixtures (high on the code; the green runs are UNVERIFIED)

- **Declarations.** All 31 plan-named tests are declared exactly once (17, 2, 1, 6 and 5 per class),
  and each asserts what its plan line says.
- **Theory rows** match the plan:
  - 10 step-by-kind rows (:477);
  - both kinds failing at call 2 (:519);
  - 3 serving-write rows, each with the plan's setup (:553);
  - 3 interference rows per door (DeletionWhileServingTests.cs:156, :188).
- **Positive controls.** Every refusal is paired with a positive control:
  - the interference happened: StoreOutcome is not null (DeletionWhileServingTests.cs:176, :210, :240);
  - the user was deleted (:98, :136);
  - each DemoDisable case checks access before the disable.
- **FailingDemoUserManager.**
  - IsDue (:67-77) counts only matching steps and answers `Armed && call == CallNumber`.
  - When the real call fails, the manager returns that real result (:160-167). So neither failure
    kind can pass on a real failure: ShouldFailAsInjectedAsync needs "InjectedFailure" or the
    injected exception.
  - The serving write's own manager is a FailingDemoUserManager as well. It calls only methods the
    fixture does not override, so it never counts.
- **InterferingUserManager.**
  - The static AsyncLocal (:73) is set inside the async InterfereAsync (:146), so the change does not
    flow back into the request; :169-172 resets it as well.
  - It cannot suppress the request's own interference. If it did, StoreOutcome would stay null, and
    every case asserts it is not null.
- **The reset in DemoAccountSeederTests.DisposeAsync (:70)** runs after the case's assertions, so it
  cannot make that case pass. Later classes get the same empty store that InitializeAsync already
  gives every case.
- **Session-host rules:**
  - both classes reset in InitializeAsync, use per-class emails, and filter reads on the case's own user;
  - on the session host, every accepted signed-in request goes to /favicon.png;
  - DeletionWhileServingTests.cs:141 requests a page only once the cookie is due and rejected, which
    plan:1786 allows;
  - run-await rule: DemoDisableRevocationTests.cs:160-161 and :197-202;
  - registration rule: :172, then :184;
  - the circuit case follows CircuitSessionRevalidationTests.cs:263-294.

### Point 7: comments

Apart from F1 to F3 below, every sentence is true of the code. That covers DemoAccountSeeder.cs:9-67
and its inline comments, IdentityService.cs:80-82 and :95-99, RefreshTokenService.cs:70-79 and
:342-346, and DemoAccountMarker.cs:5-14.

### Findings that ask for a change

- **F1 — DemoAccountSeeder.cs:206 — low (comment), high confidence.** The comment "CreateAsync has
  just enabled it, since lockout is allowed for new users." is false on the converge path. `disableLockout`
  (:146) is also true for an existing marked account that still has lockout on (row 5), and in that
  case no CreateAsync ran in this call. DemoAccountSeederTests.cs:292 and the serving-write LockoutOff
  row both take this path.
- **F2 — DemoAccountSeeder.cs:18-19 — low (comment), high confidence.** "An enabled boot fails with
  DemoAccount.NotMarked" is false for an unmarked account at `Demo:Email` that holds another role.
  :105-108 answers `HasOtherRoles` first (table row 1, "marked or not"; the existing case at
  DemoAccountSeederTests.cs:163).
- **F3 — DemoAccountSeeder.cs:33-35 — low (comment), medium confidence.** "A serving write that lands
  between the read and a lifecycle write makes that write report ConcurrencyFailure" holds only for a
  write to that account's AspNetUsers row: AccessFailedAsync or ResetAccessFailedCountAsync, which
  move its ConcurrencyStamp (plan:1246). An IssueAsync insert or a rotation for the account changes
  no user row. By reading, the boot's DeleteAsync then succeeds and the cascade removes the new token.
  UNVERIFIED: a ServingWriteBefore variant that issues a refresh token instead would settle it.

### Observations (no change asked)

- **O1 — DemoAccountSeeder.cs:114, :127.** GetUsersForClaimAsync returns one row per claim. A user
  carrying the marker twice would therefore appear in `toDelete` twice. Only an out-of-band write can
  do that, because AspNetUserClaims has no unique key on type and value.
  - The second DeleteAsync, on the now-detached entity, would report ConcurrencyFailure, so every
    deleting boot would fail.
  - UNVERIFIED that the store's query has no Distinct. Reading UserStore.GetUsersForClaimAsync at
    v10.0.16, or running a disabled boot on a user with two marker rows, would settle it.
  - `DistinctBy(account => account.Id)` at :127 would close it. For the planner.
- **O2 — DemoAccountSeeder.cs:46-48.** The seeder-against-seeder list fits every state a Phase 4 boot
  can leave. A marked account left lockable or roleless by hand adds a converge race, which the old
  remark named: ConcurrencyFailure, UserAlreadyInRole, or a PK_AspNetUserRoles exception. The
  conclusion still holds. plan:3100-3104 has the same list. UNVERIFIED.
- **O3 — stale neighbour docs.** IdentitySeedingExtensions.cs:11, Program.cs:215 and
  DemoAccountOptions.cs:4-5 still describe the boot as only creating the demo account. None says that
  a disabled boot deletes every marked account. These files are outside Phase 4's list, so this is for
  Phase 5 or the planner.
- **O4 — IdentityServiceTests.cs:209.** No test anywhere asserts that 1002 is written on a lockable
  account. The absence check at :225-227 relies on the EventId plumbing (:324, :370), which no
  positive case exercises. M22 should still kill it; a lockable control in the same case would make
  it airtight.
- **O5 — DemoAccountSeeder.cs:10.** "The two roles always" is not quite true: a refused boot writes no
  roles, as :61-62 says. The wording predates this phase.
- **O6 — DemoDisableRevocationTests.cs:34-36.** The remark sends "every request accepted with a
  signed-in principal" to /favicon.png. The bearer case (:261) reads /api on the shared host, which the
  rule does not bind, so only the wording is off.
- **Not assessed here:** the db-review's questions, namely the insert-against-delete interleaving and
  how far the 547 classification can be trusted.

## Required changes

1. **DemoAccountSeeder.cs:206.** Reword the comment to cover both ways into the block: a new account
   has lockout enabled by CreateAsync (`Lockout.AllowedForNewUsers`), and an existing marked account
   may still have it on. The code stays as it is.
2. **DemoAccountSeeder.cs:18-19.** State that an enabled boot refuses an unmarked account at
   `Demo:Email` with `DemoAccount.NotMarked`, or with `DemoAccount.HasOtherRoles` when it holds a role
   other than Viewer.
3. **DemoAccountSeeder.cs:33-35.** Narrow "a serving write" to a serving write to that account's row
   (a sign-in's AccessFailedAsync or ResetAccessFailedCountAsync), which is the plan:1246 case.

All three changes touch comments only, all under src/, so by the caller's rule the db-review runs
again on the commit that makes them. After it, run `dotnet build -warnaserror`, `dotnet format
--verify-no-changes` and the DemoAccountSeederTests filter.
