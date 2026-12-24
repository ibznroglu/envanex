Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..e47648694e571e483043f17939b2b83d055ff963
Head: e47648694e571e483043f17939b2b83d055ff963

## Findings

`plan:N` is line N of the plan at `e476486`.

What I read:
- the whole plan and the first re-review;
- the source and test files that the revision's new text cites.

What I reused: evidence that the stopped reviewer had already retrieved, where it was complete. That covers the Learn pages on `UserStore` and on SQL Server isolation, the `InternalsVisibleTo` entries and the roadmap counts.

I have no shell, so nothing was built, run or queried. H1 to H16 bind. A runtime or framework claim that no advisor record or Learn page settles is marked UNVERIFIED, with what settles it.

Anchors I re-checked at HEAD for the revision's new text. All of them match:
- Identity and auth code:
  - IdentityService.cs:50, :75, :82, :90, :96;
  - CookieSignInService.cs:58, :59-64, :66-73, :68, :76-78, :80;
  - LoginCommandHandler.cs:41-45, :50-54;
  - IdentityInfrastructureExtensions.cs:54, :57, :59;
  - IdentitySeedingExtensions.cs:23-27;
  - IdentityRoleSeeder.cs:25.
- Host and authentication setup:
  - Program.cs:52-56, :152, :171;
  - JwtAuthenticationExtensions.cs:38-39, :66-81, :100.
- Test fixtures:
  - EnvanexWebApplicationFactory.cs:63, :76, :78-82. The environment is "Testing", so `UseExceptionHandler` is active for the re-execution test.
  - SqlServerFixture.cs:228-236.
- Project files: Envanex.Web.csproj:4 and Envanex.Infrastructure.csproj:3 both grant `InternalsVisibleTo` to the integration tests.
- Existing tests that the plan names:
  - AuthApiTests.cs:342;
  - RefreshTokenServiceTests.cs:407;
  - RefreshTokenRevocationRetryTests.cs:53;
  - AuthenticatedShellTests.cs:24;
  - AuthPipelineTests.cs:92.
- Phase 4's validation targets: IdentitySeedingScopeTests and DemoAppSettingsTests.
- roadmap :68.

`CountingUserManager` delegates every override (CountingUserManager.cs:59-96). So the early return after a failed reset leaves IdentityServiceTimingOrderTests' assertions as they are (:94-101, :138-142).

### Blocking

**G1. `Dispose`'s generation advance is a third kind of critical section that B10 and B11 do not account for, and no test reaches B4's disposal branch (advisor point a, confirmed and widened).**
plan:1165-1169, :1182-1214, :1150-1159, :1113, :1245-1261, :1342-1344.

- **The re-raise.**
  - B7 has `Dispose` advance the generation inside the lock without writing a state.
  - B10's delivery loop releases the role only when "the raised generation equals the current one". Otherwise "it records the current generation as raised and takes the current state" and raises it (plan:1194-1197).
  - So a deliverer that is still looping when `Dispose` lands raises the unchanged state a second time.
  - Neither B7, B10 nor any test says whether that is intended.
- **B10 and B11 do not cover it.**
  - B10 describes the generation as moved only by writes: "Each write increments the generation and replaces the state in one critical section" (plan:1183-1185). Its argument that no write is lost (plan:1197-1200) also speaks of writes only.
  - B11 lists two critical sections, a write's and a delivery's, and then says "Nothing else runs inside the lock" (plan:1208-1212).
  - Two critical sections are outside that list: `Dispose`'s (B7) and `GetAuthenticationStateAsync`'s read "under the lock" (plan:1075). A code reviewer checking B11 has no rule for either.
- **3204's text.** 3204 says "discarded: superseded" (plan:1154), but it is written for "a superseded or disposed generation's verdict" (plan:1153-1154). For a disposal the text is wrong.
- **No test reaches the disposal branch.**
  - Both dispose tests (plan:1342, :1344) end the run through its token (B5). `Dispose` cancels the source after its lock, so the hung check rethrows; neither test has a verdict waiting at B4's lock.
  - So a mutation that leaves the generation alone in `Dispose` would survive every test. UNVERIFIED; running that mutation settles it.
  - The branch is not listed under "Unreached or argued" (plan:1245-1261), against plan:1113.
- **The listed reason does not carry over.** The plan leaves the superseded Valid unreached because no log shows that a Valid check returned (plan:1255-1257). That reason does not apply here:
  - an invalid verdict writes 3003;
  - the branch is reachable without a seam, using techniques the plan already has:
    1. run A's read hangs for a deleted user;
    2. a dedicated holder thread enters the provider's lock (case 6, plan:1409-1411);
    3. read A is released and 3003 awaited (C11);
    4. the holder disposes the provider's scope while holding the lock (re-entrant, Learn);
    5. the holder releases the lock, and run A's compare discards.

**G2. `Login_AfterTheResetLostToAConcurrentWrite_ShouldSucceedWhenNoNewConflictOccurs` cannot be written as specified (advisor point b, confirmed).**
plan:1737-1739, :1533-1549, :1715-1721, :1506-1510.

- **No way to disarm.**
  - The test signs in "with the plan disarmed", but `InterferencePlan` has no way to disarm (plan:1536-1540).
  - `InterferingUserManager` interferes "for the plan's user and point only", on every call (plan:1544-1546).
  - The plan is a singleton in the host's `ConfigureTestServices` (plan:1720-1721).
  - As written, the second sign-in meets the same interference and is refused again.
- **Whose user and whose refusal.**
  - "After the third row's refusal, the same user" reads as the theory row's user and outcome. But the test is a separate method, and "Each case uses a user of its own" (plan:1715).
  - Read the first way, the test passes only on state that another test wrote.
  - Read the second way, it has to reproduce the refusal itself, which the plan does not say.
- **What the fixture needs.**
  - A stated contract: either an `Armed` property with a setter, as `DemoSeederFailure` has (plan:1509), or one-shot semantics.
  - A test that first reproduces the refusal on its own user and host (401, with `StoreOutcome` recorded), and then disarms and signs in on the same host.

**G3. The serving-write theory does not make M21 bite, and two of its rows can block on the boot's own transaction (advisor point c, confirmed and widened).**
plan:1671-1677, :1888, :1501-1504, :1565-1566, :1571-1573.

- **No row has a prior write.** The assertion "every write of the boot rolled back", and M21 with it, bite only when the boot wrote something before the failing step. None of the three rows says so:
  - the disabled row deletes "a marked account", singular, so its delete is the first lifecycle write;
  - the `LockoutOff` and `AddToRole` rows name no other marked account and no earlier step.
- **Without the transaction, the outcome is the same.**
  - The failing step's own statement affects 0 rows; that is how the concurrency failure is detected.
  - Learn (EF Core, Using Transactions): if any change in one `SaveChanges` fails, "none of the changes are applied". Inside a user transaction, EF "rolls the transaction back to the savepoint".
  - So a boot without a transaction ends in the same state. M21's expected red for this theory (plan:1888) is unsupported. UNVERIFIED; running M21 settles it.
- **M21 stays protected without this theory.** The enabled-step theory injects each failure after the real write (plan:1516-1517), so its Create row already leaves an account behind when there is no transaction.
- **A prior write cannot be on the configured account's own row.**
  - Learn (SET TRANSACTION ISOLATION LEVEL): a transaction "always gets an exclusive lock on any data it modifies, and holds that lock until the transaction completes, regardless of the isolation level".
  - Learn (Transaction locking and row versioning guide): with `READ_COMMITTED_SNAPSHOT` off, the SQL Server default, reads of such rows block too.
  - The `ServingWriteBefore` write runs from a scope of its own, while the boot's thread waits for it inside the override (plan:1501-1503). If the boot already wrote that row, each waits on the other.
  - My inference, UNVERIFIED: SQL Server's deadlock monitor cannot see this cycle, so the serving write ends only at its command timeout. Running such a row settles it.
- **The plan leaves the order open, so two rows are exposed.**
  - Outcome row 5 lists "add `Viewer` if missing, set lockout off if on" (plan:1566).
  - Outcome row 4 sets lockout off before adding `Viewer` (plan:1565).
  - Order fixes only "deletions first" (plan:1571-1573).
  - An account created through `UserManager.CreateAsync` has lockout on: AllowedForNewUsers is true (IdentityInfrastructureExtensions.cs:54), and the plan says the same at plan:1565 (AR-C4).
  - So the `AddToRole` row's "marked account with no role" also needs lockout turned off, unless its setup says otherwise.
  - The `LockoutOff` row's account also needs `AddToRole`, unless it holds `Viewer`.
  - Whichever of the two steps comes first, the second one's serving write blocks.

### Minor

**G4. B6's last sentence holds only for the case its test builds (advisor point d, confirmed).**
plan:1162-1164, :1201-1204, :1424-1426.

- B6 states without any scope: "the state stays the anonymous state the run itself wrote, raised once".
- B10's exception path keeps the deliverer looping until no newer generation exists. So if a write lands during the run's own delivery:
  - the run's thread raises that write's state too;
  - the state ends as the newer one.
- Under G1, a `Dispose` during that delivery re-raises anonymous. The throwing subscriber then throws twice, and the run's 3201 carries an `AggregateException`.
- The test builds neither case, so the sentence needs its scope: no other write and no `Dispose` during that delivery.

**G5. The scope test's cast is a runtime claim, and the plan names a settler that cannot settle it.** plan:1678-1683.

- **What Learn settles.** The API pages for v10.0.0 give this inheritance chain:
  - `UserStore<TUser,TRole,TContext,TKey>` derives from the nine-parameter `UserStore<…,TRoleClaim>`;
  - that derives from the ten-parameter `UserStore<…,TRoleClaim,TUserPasskey>`;
  - Learn shows `public TContext Context { get; }` on the ten-parameter type.
  - So "That `UserStore.Context` is public" is settled by Learn and needs no UNVERIFIED mark.
- **What is open.**
  - The context derives from `IdentityDbContext<EnvanexUser, IdentityRole<Guid>, Guid>` (EnvanexIdentityDbContext.cs:12). Learn does not say which closed store type `AddEntityFrameworkStores<EnvanexIdentityDbContext>()` registers for such a context.
  - By my reading of the framework source, not a record, it registers a multi-parameter store, not the four-parameter one. If so, the planned cast throws `InvalidCastException` at run time. UNVERIFIED.
  - `dotnet build`, the settler the plan names, cannot see a cast failure. Running the test settles it.
- **A safe target.** Cast to the ten-parameter type that Learn shows declaring `Context`. Every type in the chain derives from it.

**G6. The "serving request waiting on it" row assumes locking reads without saying so.** plan:356; roadmap :68.

- **Where the row holds.**
  - "A serving request on those rows waits, then sees the account gone" holds when `READ_COMMITTED_SNAPSHOT` is off.
  - Learn says off is the SQL Server default. That is the setting of the Testcontainers database.
  - Nothing in the repository changes it: a search for `READ_COMMITTED_SNAPSHOT`, `ALLOW_SNAPSHOT_ISOLATION` and `IsolationLevel` finds no match.
- **Where it does not.**
  - Roadmap :68 names the Azure SQL free tier as PR 7's target.
  - Learn says RCSI is on by default in Azure SQL Database, and then "statements modifying data don't block statements reading data". So a serving read sees the account until the boot commits.
  - The table's other rows then describe what happens, but this row's "No failure by reading" rests on an isolation level that the named target does not use by default.

**G7. Some literal values are tied to the unapproved defaults (H16).**
plan:663-665, :1292-1294, :514-517, :662, :833-834, :461-463.

- The guard test overrides `ValidationDeadline=00:31:00`. That value is invalid only while `RevalidationInterval` is at most 31 minutes.
- `Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_…` uses `T0 + 10 min` and `T0 + 29 min`, which assume `I` = 30 min. That goes against the shared-host rule "every span from `host.Options`".
- `AppSettings_SessionSection_ShouldBindToTheCodeDefaults` compares the shipped section with the code defaults in `EnvanexSessionOptions`. But plan:461-463 lets only appsettings.json take H16's values.
- Under H16 the human may change the values before Phase 1. Each of these then fails, or silently tests something else.

**G8. B3 does not say what a run does after B4 discards its verdict.** plan:1147-1148, :1153-1155, :1325-1336.

- B3 says: "Anything else, or a `Valid` that B4 refuses, publishes anonymous with Information 3202, and the run ends". Read literally, that covers a discarded invalid verdict too.
- B4 discards that verdict and writes 3204. A 3202 there would log a sign-out that never happened.
- The late-invalid test asserts 3204 and no anonymous notification, but not the absence of 3202, so it would not catch it.

### Item 1. "Review response, re-review r1", row by row

| # | Pointed text exists | Resolves the r1 finding | Departure, and what covers it |
|---|---|---|---|
| F1 | yes (plan:333-357, :450-453, :1452-1459, :1631-1640, :1715-1739) | yes. The mechanism is named and marked UNVERIFIED (plan:335-341). The stop rule is wider than r1 asked (plan:343-345). Each door is decided. The production change has its file and M28 | H12 (the early return) and H13 (the form door kept) decide what r1 left to the human. G2 is a defect in one of the new tests |
| F2 | yes (plan:640-642, :1150-1159, :1255-1259, :1325-1341) | yes. The invalid variant reaches the compare deterministically (item 4). The Valid variant is renamed to the token path and listed as unreached. M12 is bound to the invalid test | H15 governs. Leaving the Valid branch argued is H15's "any branch left untested is stated explicitly". H15's seam clause concerns the invalid case, which needs no seam |
| F3 | yes (plan:737, :759, :1091-1104, :1165-1169, :1376-1377) | yes, all four items | G1 is a consequence of B7's new generation advance, not of F3's items |
| F4 | yes (plan:1370-1374) | yes | — |
| F5 | yes (plan:1162-1164, :1424-1426) | yes. The clause is gone, and the test counts raises and 3201s | G4: the remaining sentence needs its scope |
| F6 | yes (plan:1190-1192, :1205-1207) | yes | — |
| F7 | yes (plan:1239-1243, :1248-1250, :1366-1369, :1409-1413) | yes, all four items | — |
| F8 | yes (plan:283-287, :399, :1963-1967) | yes | H11 decides OQ-13. So r1's "define the alternative's interim state" and "add a decision gate" no longer apply, and the row says so |
| F9 | yes (plan:357, :1501-1504, :1671-1677, :1818, :45-47) | yes in substance: the direction, its disposition, a record and 7c's input | H14 governs. G3 concerns the theory's rows and M21 |
| F10 | yes (plan:1717, :1723-1724) | yes | — |
| F11 | yes (plan:993-1002) | yes. The arithmetic checks: 22 × 31 = 682, due from 712, idle window to 1162; 23 × 31 = 713 | — |
| F12 | yes (plan:1056-1059, :1106-1110, :1275-1279) | yes | — |
| F13 | yes (plan:1678-1683) | yes, for how the test reaches the store | G5: the cast type |
| F14 | yes (plan:688-690, :708-709, :835-837) | yes | — |
| F15 | yes (plan:1260-1261) | yes | — |
| F16 | yes (plan:1785-1787) | yes | — |
| F17 | yes (plan:1857-1859) | yes; it matches mutate SKILL.md:48 | — |
| F18 | yes (plan:1600-1604) | yes | — |

### Item 2. H11 to H16

- **H11.** Applied at plan:113-116, :283-287, :1124-1132 (B2), :1162 (B6), :399 and :1963-1967, and tested at plan:1345-1357 and M26. The plan adds an Information 3202 for a pending task. That goes beyond H11's words but not against them, and nothing else goes against H11.
- **H12.** Applied at plan:351, :1456-1459, :1631-1640, :1730-1739 and M28 (plan:1891).
  - The theory's rows 2 and 3 test the two causes apart.
  - The "no guarantee" sentence is kept (plan:351, :1638-1639, :1738-1739).
  - G2 is a defect in the follow-up test, not in how H12 is applied.
- **H13.** Applied at plan:350 and :450-453, with its scope sentences carried almost verbatim. Nothing goes beyond it.
- **H14.** Applied at plan:357, :1671-1677, :1818 and :45-47.
  - "The window's size is not used as a reason" and "No deploy gate is loosened" are both kept (plan:357).
  - The known-gap row names the disable boot only, which is H14's own gap.
  - G3 concerns how the theory is built, not H14.
- **H15.** Applied at plan:640-642, :1150-1159, :1255-1259, :1325-1336 and M12. The 3204 text goes beyond the supersede case it was written for (G1).
- **H16.** Applied at plan:398-399, :462-463 and :1921-1923. G7 lists literals and code defaults that H16's choice could break.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.
- A search for tolerance, grace, slack, leeway and approximation finds only prohibitions (plan:189, :208, :289, :317, :1931-1932).
- The new H13 and H14 text keeps the bound's terms:
  - the form-door cookie has `V = S ≤ R`, so it is due by `R + I` (plan:350);
  - a failed disable boot commits no revocation. It is recorded as a known gap, and "No deploy gate is loosened" is kept (plan:357, :1818).
- B10's delivery limit concerns notifications, not the state the bound speaks of. The input to 7b keeps security decisions on the current state (plan:1205-1207).

### Item 4. H15: the late invalid test

Confirmed. The argument at plan:1325-1336, together with C11 (plan:640-642) and B4 (plan:1150-1159), shows that run A's invalid verdict reaches B4's generation compare:
1. `Entered` shows the newer set holding the provider's lock before read A is released. Its write, and the cancellation of run A's source, come only after that lock (B11, plan:1212-1213). So run A's token is still live while its check classifies.
2. 3003 shows that the outcome is fixed (C11). From there to B4's lock, the run consults no token (plan:1150-1151).
3. Run A can enter the lock only after the newer set's write. So its compare sees a newer generation and discards.

3204 is written only at that discard. plan:1154-1155 is its one writer; every other mention is a pointer or an assertion. Under M12, run A's anonymous overwrites the newer state, and the 10 s wait for 3204 fails.

Two caveats:
- The same 3204 is also specified for a disposal discard, with a "superseded" text (G1).
- B3 does not rule out a 3202 after the discard (G8).

### Item 5. Advisor points

- **a: confirmed.**
  - A delivery in progress at `Dispose` re-raises the unchanged state.
  - B10 and B11 need the third critical section, and `GetAuthenticationStateAsync`'s read as well.
  - "discarded: superseded" does not fit a disposal.
  - Widened: the disposal branch is untested and unlisted (G1).
- **b: confirmed.** As written, the test neither reproduces the refusal on its own user and host nor can disarm. The fixture needs `Armed`, as `DemoSeederFailure` has (plan:1509), or one-shot semantics, chosen and stated (G2).
- **c: confirmed.**
  - No row has the boot write before the failing step, so neither the rollback assertion nor M21 bites there.
  - Either add a prior write on another account's row, or remove the theory from M21's expected red.
  - Widened: a prior write on the same account's row makes the serving write block (G3).
- **d: confirmed.** The sentence has no scope (G4).

### Item 6. Claims stated as fact without a record, a Learn page or UNVERIFIED

- **plan:1680-1683, the cast.** It assumes the registered store's type. "dotnet build settles it" cannot settle a cast (G5).
- **plan:356, "waits, then sees the account gone".** Learn settles it for SQL Server's default, but the named deploy target defaults to RCSI (G6).
- **plan:1718-1719, "so it shares the session host's clock".** This rests on `WithWebHostBuilder` re-applying the session host's configuration, which no record settles. The stop rule (plan:343-345) catches a host that does not share the clock, because the case would answer 200 where 302 is expected. No change needed.
- **Nothing else.** Every framework reading that the revision added carries UNVERIFIED with its settler: plan:335-341, :351, :357, :1043-1052, :1127-1130, :1239-1243, :1589-1590, :1600-1604, :1622-1629, :1642.

## Required changes

1. **G1 (B7, B10, B11, B4).**
   - Choose and state how `Dispose` interacts with the delivery loop. Options:
     - B4 checks a disposed flag, and the generation moves only on writes;
     - the loop compares against the last written generation;
     - the re-raise is stated as accepted, with its reason.
   - Make B10's write-order text and B11's list cover every critical section: a write's, a delivery's, `Dispose`'s, and `GetAuthenticationStateAsync`'s read.
   - Give a disposal discard a text that fits it, or its own EventId.
   - Either test B4's disposal discard (for example with the holder-thread technique in G1), or list it under "Unreached or argued" with a reason that holds.
2. **G2 (`Login_AfterTheResetLostToAConcurrentWrite_…`).**
   - Give `InterferencePlan` a stated disarm contract: `Armed`, as `DemoSeederFailure` has, or one-shot.
   - Specify that the test first reproduces the third row's refusal on its own user and host, asserting the 401 and the recorded `StoreOutcome`. It then disarms and signs in on the same host, with 200.
3. **G3 (the serving-write theory, M21, Order).**
   - Fix the order of the configured account's steps in outcome row 5, and make Order say it.
   - For each serving-write row, state the account's setup so that the failing step is the boot's first write on that account's row:
     - the `LockoutOff` row's account holds `Viewer`;
     - the `AddToRole` row's account has lockout off.
     - Give the reason: otherwise the serving write waits on the boot's uncommitted row.
   - Then choose one:
     - Add a prior lifecycle write on another account's row to at least one row, and keep the theory in M21's expected red. For example: two marked accounts with the serving write before the second deletion (`callNumber: 2`), or an enabled boot that first deletes a previous marked account. Whether a write on a different row lets the serving write proceed is UNVERIFIED; state that the stop rule applies if it blocks.
     - Or remove the theory from M21's expected red.
4. **G4 (B6).**
   - Scope the sentence to a delivery during which no other write and no `Dispose` lands.
   - Say what holds otherwise: B10's exception path applies, the newer state is raised, 3201 is still logged once, and the run ends.
5. **G5 (the scope test).**
   - Cast to the ten-parameter `UserStore<EnvanexUser, IdentityRole<Guid>, EnvanexIdentityDbContext, Guid, IdentityUserClaim<Guid>, IdentityUserRole<Guid>, IdentityUserLogin<Guid>, IdentityUserToken<Guid>, IdentityRoleClaim<Guid>, IdentityUserPasskey<Guid>>`, the type Learn shows declaring the public `Context`.
   - Alternatively, keep the cast and mark the registered type UNVERIFIED, with a stop-and-report on `InvalidCastException`.
   - Either way, cite Learn for `Context` instead of marking it UNVERIFIED.
6. **G6 (plan:356).**
   - State the row's assumption: `READ_COMMITTED_SNAPSHOT` off, the SQL Server default.
   - Say that on the named target, which defaults to RCSI, a serving read does not wait.
   - Say which rows then apply, or that 7c verifies it.
7. **G7 (H16).**
   - Express the guard override and the new-circuit test's instants relative to the pinned options: a deadline equal to the interval, and `T0 + I - 1 min`.
   - Say that the `EnvanexSessionOptions` code defaults follow H16's values together with appsettings.json.
8. **G8 (B3).**
   - Say that a verdict B4 discards publishes nothing, writes only 3204, and ends the run.
   - Have the late-invalid test assert no 3202 for the user after 3204.
