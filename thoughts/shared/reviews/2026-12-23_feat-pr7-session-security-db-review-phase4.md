Verdict: DB_APPROVED
Reviewer: db-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 4
Range: f288eec1a471a21182cd25df56ff4063ad698906..10f6885f11e10dc44609d1d6cf7af38b503f2fcc
Head: 10f6885f11e10dc44609d1d6cf7af38b503f2fcc

Read: plan:126-151, :893-1110 (row 4 at :965), :1202-1246, :2941-3274; `.git/p4-r1/phase4.diff` in full; at the head the
three changed sources, IdentityRoleSeeder.cs, IdentitySeedingExtensions.cs, LoginCommandHandler.cs, CookieSignInService.cs,
UnitOfWork.cs, DependencyInjection.cs, IdentityInfrastructureExtensions.cs, EnvanexIdentityDbContext.cs,
RefreshTokenConfiguration.cs, both identity migrations, the model snapshot, roadmap :168-212; the Learn pages named below.
Taken as given: the caller's v10.0.16 reading of UserStore (UserStore.cs:212-254) and the coder's StoreOutcome report.
Nothing was run. Identity internals beyond that reading, and every engine behaviour below, are reading, UNVERIFIED: EF's
command log (`Microsoft.EntityFrameworkCore.Database.Command` at Information) during the named tests settles the statement
lists, and actual plans captured the DBR-1 way (Extended Events) settle the plan shapes.

## Findings

No finding needs a change. Points 1 to 7 hold at the demo's scale; O1 to O4 at the end are records.

**1. `GetUsersForClaimAsync` at every boot** (DemoAccountSeeder.cs:114, after the `Enabled` block :92-110, so demo on or
off). By reading, one tracking SELECT of every `auth.AspNetUsers` column, `auth.AspNetUserClaims` inner-joined to
`auth.AspNetUsers` on `UserId = Id`, filtered by `ClaimValue = @value AND ClaimType = @type`. Both columns are
`nvarchar(max)` (InitialIdentitySchema.cs:89-90) and cannot be index keys; the table has the clustered `PK_AspNetUserClaims`
on `Id` (:94) and `IX_AspNetUserClaims_UserId` (:189-193). So the predicate is a residual on a full scan of the clustered
index, each match joined to `PK_AspNetUsers` by key (shape UNVERIFIED). plan:965 calls `IX_AspNetUserClaims_UserId` the only
index; the clustered key is the other one, and the conclusion stands. Acceptable: :192 is the only `AddClaimAsync` in
`src/`, so the table holds one row per marked account (0 or 1, 2 during an address change), one page, read once per boot.
With RCSI off the scan takes and drops shared locks row by row, and only another boot's uncommitted claim write can make it
wait (seeder against seeder, plan:3100-3104). It would matter if (a) a feature wrote user claims at volume (admin-assigned
claims, stored external-login claims, claim-based permissions): every boot would then scan users x claims and, with RCSI
off, wait behind each uncommitted claim write; or (b) the lookup moved onto a request path: 7b's badge must read the marker
from the principal (plan:3142-3145), not through this call. The remedy then is a schema change (a bounded, indexed
`ClaimType`, or a dedicated marker column), with its own migration and the plan note a narrowing of `nvarchar(max)` needs.

**2. The lifecycle transaction** (DemoAccountSeeder.cs:158-232) opens only when something is to be written (:145-152), on
the lifecycle context's one connection; nothing inside opens a second one, so the boot cannot wait on itself (the G3
reason, plan:3177-3180). Each `UserManager` write saves into it at once (the caller's reading of `UpdateAsync` and
`DeleteAsync`; `CreateAsync` by mine); `LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext` pins the
shared context. EF sets a savepoint before each save in a user transaction and rolls back to it on failure (Learn, Using
Transactions; MARS disables savepoints, and the deployed connection string is not in the repository). The seeder never
goes on after a failure and the disposal rolls back the rest, so either way a failed step commits nothing. Statements in
order, per writing row of plan:3059-3068:
- Enabled, account absent: BEGIN; per other marked account, DELETE `AspNetUsers` WHERE `Id` AND `ConcurrencyStamp`,
  cascading (point 3); `CreateAsync`: PBKDF2 hash, validator SELECTs on `UserNameIndex` and `EmailIndex`, INSERT
  `AspNetUsers`; `AddClaimAsync`: validator SELECTs, one save of INSERT `AspNetUserClaims` and UPDATE `AspNetUsers` WHERE
  `Id` AND `ConcurrencyStamp`; `SetLockoutEnabledAsync(false)`: validator SELECTs, UPDATE; `AddToRoleAsync(Viewer)`:
  SELECTs on `RoleNameIndex` and `PK_AspNetUserRoles`, validator SELECTs, one save of INSERT `AspNetUserRoles` and UPDATE;
  COMMIT.
- Enabled, marked account at `Demo:Email`: BEGIN; the other deletions; the UPDATE if lockout is on; the role INSERT and
  UPDATE if it holds no role; COMMIT. A converged account opens no transaction (:149-152).
- Disabled, each marked account Viewer or no role: BEGIN; DELETE each, cascading; COMMIT.
Held until COMMIT, RCSI on or off ("A transaction always gets an exclusive lock on any data it modifies, and holds that
lock until the transaction completes", Learn, SET TRANSACTION ISOLATION LEVEL): X key locks on each deleted user in
`PK_AspNetUsers`, `EmailIndex` and `UserNameIndex` and on every cascaded child key in every index of its table; on the
created user (the same three indexes), its claim (`PK_AspNetUserClaims`, `IX_AspNetUserClaims_UserId`) and its user role
(`PK_AspNetUserRoles`, `IX_AspNetUserRoles_RoleId`); on the updated user's row; IX on pages and tables. Not held: the
SELECTs' shared locks (released at statement end; none with RCSI on), nor the foreign-key checks' reads of the Viewer
role. How long: first write to COMMIT, some 10 to 20 statements plus a savepoint per save and, on the create row, one
PBKDF2 hash; tens to low hundreds of milliseconds, UNVERIFIED (statement timestamps from Extended Events settle it, on the
container and again on the host). Roles first is right (:141-143; IdentityRoleSeeder.cs:25): every refusal returns before
them, so a refused boot writes nothing (the snapshot tests pin it); a role left by a lifecycle that then fails is the right
state anyway; and since the transaction writes no `AspNetRoles` row, `AddToRoleAsync`'s foreign-key check and every
serving role join read a committed role and never wait on the boot, as they would on a first boot with RCSI off if the
role were inserted inside it. RCSI (plan:1215-1230): off, a serving read of any key above waits until COMMIT, then sees the
account gone or converged; on, it does not wait and sees the pre-boot state, which the Session bound covers as a read
before R; writes wait either way. The paragraph is right. It omits optimized locking, always on in Azure SQL Database and
absent from SQL Server 2022 (Learn, Optimized locking): only a transaction-ID lock is then held to commit, and other
writers still wait on it, so the plan's waiting claims hold, while escalation (O2) and point 4's cycle become less likely.
Like DBR-2, a host property for 7c to read:
`SELECT is_read_committed_snapshot_on, is_optimized_locking_on FROM sys.databases WHERE name = DB_NAME();`.

**3. The cascade.** Every foreign key to `auth.AspNetUsers` deletes by cascade: `FK_AspNetUserClaims_AspNetUsers_UserId`
(InitialIdentitySchema.cs:95-101), `FK_AspNetUserLogins_AspNetUsers_UserId` (:117-123),
`FK_AspNetUserRoles_AspNetUsers_UserId` (:144-150), `FK_AspNetUserTokens_AspNetUsers_UserId` (:166-172),
`FK_RefreshTokens_AspNetUsers_UserId` (AddRefreshTokens.cs:36-42; RefreshTokenConfiguration.cs:52-56). The snapshot
agrees (EnvanexIdentityDbContextModelSnapshot.cs:295-353) and maps no passkey table. Each child lookup has an index led by
`UserId`: `IX_AspNetUserClaims_UserId` (:189-193), `IX_AspNetUserLogins_UserId` (:195-199), `PK_AspNetUserRoles` (:136),
`PK_AspNetUserTokens` (:165), `IX_RefreshTokens_UserId` (AddRefreshTokens.cs:73-77). Nothing cascades further:
`RefreshTokens` has no child, and `ReplacedByTokenId` no foreign key (:27). EF sends one DELETE per account and leaves the
children to the database, because the lifecycle context tracks no dependent (`GetRolesAsync` projects names); reading,
settled by the command log and the DELETE's actual plan during
`SeedAsync_WhenDemoIsDisabled_ShouldDeleteEveryMarkedAccountWithItsClaimsRolesAndRefreshTokens`. The cascade into
`auth.RefreshTokens` is the plan's revocation by deletion (plan:923-925), not a ledger's; the rows' reuse history goes
with the account, which a demo account can lose.

**4. A sign-in's token insert against a disabling deletion** (not named in the plan). It can deadlock, by reading, with
locking writes (SQL Server 2022, the container), RCSI on or off: a DML statement selects its rows "using a blocking scan
where an update (U) lock is acquired on the data row" either way (Learn, Transaction locking and row versioning guide,
Modify data without optimized locking). `IssueAsync`'s one INSERT (RefreshTokenService.cs:62-66; a single command, so EF
opens no transaction) places the new keys in every index of `auth.RefreshTokens`, then checks
`FK_RefreshTokens_AspNetUsers_UserId` with a locked read of the user's key (locked under RCSI too: UNVERIFIED). The boot's
DELETE (DemoAccountSeeder.cs:165) takes X on that key, and its cascade then seeks `IX_RefreshTokens_UserId` and asks for a
U lock on the new key. An insert landing between the DELETE's parent lock and the cascade's arrival makes each wait on the
other. Both halves sit inside single statements, so no deterministic test can force it; the operator order (insert before
the foreign-key Assert, parent delete before the cascade's seek) and the cycle are settled by both statements' actual
plans and a stress loop of concurrent `IssueAsync` calls and disable boots on the container, reading `xml_deadlock_report`
from the `system_health` session. The victim is the cheaper rollback by log used (Learn, SET DEADLOCK_PRIORITY), likely the
one-row insert:
- Sign-in chosen: its statement rolls back; the `DbUpdateException` carries 1205, `IsMissingUser` (:347-348) is false, and
  it leaves `IssueAsync` and LoginCommandHandler.cs:50 as a 500. The boot commits; the disable succeeds, no token row left.
- Boot chosen: its whole transaction rolls back (Learn, Deadlocks guide); `UserStore.DeleteAsync` catches only
  `DbUpdateConcurrencyException` (the caller's reading), so the exception leaves `SeedAsync` and the boot fails as a whole
  (IdentitySeedingExtensions.cs:21). The sign-in then inserts and answers 200; account and token stay until the next boot
  deletes both.
Within what is accepted. The boot case is H14's shape (plan:147-151, :1246): it fails as a whole, rolls back every write,
reports no disable, and the next boot converges if no new conflict occurs; the account staying usable after a failed
disable boot is the recorded gap. The sign-in case is one request's 500, as the refresh row already accepts (plan:1241),
and 7c's retrying strategy covers it: a retried 1205 meets the committed deletion, gets 547 and answers 401 (that the
strategy counts 1205 as transient is UNVERIFIED; reading `SqlServerTransientExceptionDetector` at the pinned EF Core
version settles it). Neither case leaves wrong data or a demo account after a successful disable: the engine enforces the
foreign key in every interleaving, so no token outlives its user, and the boot reports success only after `CommitAsync`
(DemoAccountSeeder.cs:232-234). Recorded as O1; no change.

**5. `IsMissingUser`** (RefreshTokenService.cs:347-348) holds. The save at :66 sends every pending change of the request's
context; in the login flow that is the root INSERT only, because a passed credential check leaves the user Unchanged and
the new early return keeps a failed reset from reaching `IssueAsync` (LoginCommandHandler.cs:41-50). `auth.RefreshTokens`
has one foreign key, to `auth.AspNetUsers` (AddRefreshTokens.cs:36-42); no check constraint (none in the migration, the
configuration or the snapshot); no trigger (there is no `db/` directory, and no migration in `src/` names the table but
its own); `ReplacedByTokenId` has no foreign key; the other constraints raise 2627 or 2601. So 547 there means the user row
is absent, deleted or never there. An open deletion makes the check wait rather than fail, so one that later rolls back
raises no 547 (reading). That the number arrives as 547 is pinned by
`IssueAsync_ForAUserThatNoLongerExists_ShouldReturnInvalidCredentialsAndTrackNothing`, which also asserts an empty tracker
on the same scoped context. A 1205, a timeout or any other error is not classified and propagates (point 4).

**6. The early return after a failed reset** (IdentityService.cs:91-101) holds by reading. The user stays Modified in the
request's context (the store returns `ConcurrencyFailure`, as the StoreOutcome report shows, and nothing resets the
tracker). In a request only `UserStore`, through `UserManager`, and `RefreshTokenService` (:66, :172, :327) save
`EnvanexIdentityDbContext`; `IUnitOfWork` saves `EnvanexDbContext` only (UnitOfWork.cs:10-21), and nothing else in `src/`
calls `SaveChanges`. After the return the REST handler stops at LoginCommandHandler.cs:41-45, before `IssueAsync` (:50),
and the form at CookieSignInService.cs:66-70, before `FindByIdAsync` (:80) and the sign-in (:99). plan:3135-3136 cites
CookieSignInService.cs:59-64 and plan:1239 cites :68; the lines are now :66-70 and :80. Were a future caller to save
later, the stale UPDATE carries the `ConcurrencyStamp` read at the credential check, so it matches no row, deleted or
changed, and can only fail with `DbUpdateConcurrencyException`, never overwrite. The theories assert 401, no 500 and no
refresh-token row, so a later save that threw would show.

**7. A later retrying strategy** (plan:3093-3098). The attempt can be retried as a whole: it owns its scope (:82), context
(:84), manager (:85) and transaction (:158), nothing it tracks outlives the call, and the role seeder opens a scope of its
own and is idempotent (IdentityRoleSeeder.cs:25-58). Each attempt re-reads and re-derives its steps, so a retry after an
ambiguous commit finds either the committed end state (nothing to write, :149-152) or the old one, and needs no
`verifySucceeded`. For 7c, by reading EF Core (UNVERIFIED; 7c's test settles it): (a) the strategy must wrap the call from
outside, for instance around `SeedAsync` at IdentitySeedingExtensions.cs:21 through an identity context's
`Database.CreateExecutionStrategy()`; enabled on the context alone, it throws on the first operation inside the user
transaction ("does not support user initiated transactions", Learn, Implement resilient EF Core SQL connections);
(b) operations nested in a wrapped execution run without a retry of their own, so the inner context's queries and saves do
not throw; (c) outcomes returned as a `Result` (`ConcurrencyFailure`, `HasOtherRoles`, `NotMarked`) are not exceptions and
are not retried, which keeps H14's "fails as a whole".

**8. Checklist**, items that do not apply or hold trivially:
- Money, quantity, `RowVersion`, model-to-database nullability: no schema change. N/A.
- Unique constraints: `EmailIndex` and `UserNameIndex` back the create path; nothing new is unique by the domain (O3).
- Foreign keys: explicit, cascade intended (point 3); no ledger or transactional table cascades.
- Immutability: `StockMovement` untouched; no update path on an append-only table; refresh tokens go only with their user.
- Migrations: none, and the model is unchanged, so no drift (UNVERIFIED; settled by `dotnet ef migrations
  has-pending-model-changes -p src/Envanex.Infrastructure -s src/Envanex.Web --context EnvanexIdentityDbContext`). Data
  removal is the feature, limited to marked accounts (H4); an unmarked account at `Demo:Email` is refused, not migrated
  (plan:3106-3114).
- Index coverage: point 1's scan is accepted; the rest seek (`EmailIndex`, `UserNameIndex`, `RoleNameIndex`, the primary
  keys, the cascade's indexes).
- N+1: `GetRolesAsync` per marked account (:129-139), bounded by the marked count (1, at most 2 in practice). Accepted.
- `IQueryable` escaping, DevExtreme `DataSourceLoader`, outbox: none touched. N/A.
- `AsNoTracking`: the boot's reads track because its writes need the tracked entities and their stamps; no new read-only
  request query.
- External call inside a transaction: none; the PBKDF2 hash inside `CreateAsync` is CPU.

**Observations** (records; no change asked):
- O1, for 7c and the known-gap row Phase 5 writes: point 4's cycle. The REST login door answers 500 instead of 401 when its
  token insert is the 1205 victim; a boot chosen as victim fails and converges on the next one. The same shape exists for
  `RotateAsync`'s save (plan:1241, already deferred) and for logout, whose row (plan:1242) reads "No failure by reading":
  `RevokeLiveFamilyRowsAsync`'s UPDATEs reach the rows through other indexes and in another order than the cascade, so
  they can deadlock with it too, and the loop catches only `DbUpdateConcurrencyException` (RefreshTokenService.cs:267); a
  1205 answers 500 while the cascade deletes the family either way (reading, UNVERIFIED). With optimized locking and RCSI,
  lock after qualification takes no U lock on a row with no committed version, which may remove these cycles (UNVERIFIED).
- O2, for the pruning row (roadmap :181): nothing prunes `auth.RefreshTokens`, so the demo account gathers a row per API
  sign-in and per refresh, and the disable deletes them all in one statement. At 5,000 locks on one index (about 5,000
  rows) SQL Server can escalate to an X table lock on `auth.RefreshTokens` held until COMMIT (Learn, lock escalation
  thresholds), so every user's sign-in, refresh and logout waits for the rest of the boot's transaction. Not at today's
  scale; settled by `SELECT UserId, COUNT(*) FROM auth.RefreshTokens GROUP BY UserId` on the target before a disable, and
  the `lock_escalation` event.
- O3, hardening: an account carrying the marker twice would be returned twice (the join has no DISTINCT, by reading), its
  second `DeleteAsync` would match no row and fail with `ConcurrencyFailure`, and every boot would fail the same way until
  the data is fixed. Nothing writes a second marker (:192 runs once per created account, inside its transaction), so it is
  unreachable today; `.DistinctBy(account => account.Id)` at :127 would close it.
- O4, a hot row: every wrong password at the public demo address is an UPDATE of the one demo row (IdentityService.cs:75),
  and the count stays non-zero until the next correct sign-in or fifth failure, so a correct sign-in after one also writes
  (:91). With concurrent visitors, H12's refusal is that account's ordinary contention outcome, not only a deletion race.
  Accepted by H12 (plan:137-141); 7b's one-click door inherits it.

## Required changes

None. O1 to O4 are for the human to route: O1 to 7c and to Phase 5's known-gap row, O2 to roadmap :181, O3 as optional
hardening, O4 as a note under H12; the stale CookieSignInService citations (point 6) to the planner if wanted. This review
approves no deploy and loosens no deploy gate, #16 included; DBR-2 stays open.
