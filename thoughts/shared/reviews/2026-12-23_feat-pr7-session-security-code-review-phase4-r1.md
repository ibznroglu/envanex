Verdict: APPROVED
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 4
Range: f288eec1a471a21182cd25df56ff4063ad698906..d04bd506733784daf33054e6acd1152dceceaa7a
Head: d04bd506733784daf33054e6acd1152dceceaa7a

## Findings

Read: the first review, `.git/p4-r2/comments.diff`, the five files, and what the changed sentences
rest on: IdentityService.cs, IdentityInfrastructureExtensions.cs, EnvanexIdentityDbContext.cs, the
initial Identity migration, RefreshTokenService.cs:55-212, DemoAccountSeederTests.cs:549-620 and
CookieAuthHelper.cs. Every changed line in that diff is a comment. I ran nothing. The build, the
crefs and the F3 SQLite run are the caller's reports, UNVERIFIED by me. Seeder lines are at d04bd50.

### Point 1: the three required changes are made as asked (high)
- F1, DemoAccountSeeder.cs:209-210: made. A new account has lockout on from CreateAsync (:184),
  because `Lockout.AllowedForNewUsers = true` (IdentityInfrastructureExtensions.cs:54). An existing
  account enters only with `LockoutEnabled: true` (:149), and past :120-127 it is marked.
- F2, :18-22: made. HasOtherRoles (:108-111) is answered before the marker read (:117), and
  NotMarked (:120-127) otherwise, which is the relation the sentence states.
- F3, :34-37: made. It is narrowed to a write to a marked account's user row, with plan:1246's two
  examples. Both reach a demo account whose lockout is off (IdentityService.cs:63-75, :91). "This
  call's first write to that row" is :168, :211 or :225, as the theory's setup note says
  (DemoAccountSeederTests.cs:558-560). IssueAsync (RefreshTokenService.cs:62-66) and rotation
  (:101-108, :165-172) write no user row, and the sentence claims nothing of them. That fits the
  caller's SQLite run.

### Point 2: each added or changed sentence is true and agrees with its neighbours (high)
- :10 (O5): "the roles, demo or not" drops "always" and agrees with :64-66, :90-91 and :144-145.
- :48-53 (O2): `EmailIndex` is unique here (EnvanexIdentityDbContext.cs:38-40; the migration's
  :207-213). The new clause is the converge race: the loser's :168, :211 or :225 after the winner
  changed or deleted that row. "For example" admits UserAlreadyInRole and PK_AspNetUserRoles.
  Every named failure returns or throws before the commit (:236).
- O3: DemoAccountOptions.cs:3-7, IdentitySeedingExtensions.cs:10-13 and Program.cs:215-216.
  Seeding runs at every boot (Program.cs:217), and the roles come before the lifecycle (:146, :161).
  Each agrees with the seeder's :11-13 and :61, and the new crefs are in scope.
- O6: DemoDisableRevocationTests.cs:34-37. The bearer case runs on the shared host (:266). The
  session-host cases sign in through the non-redirecting client (CookieAuthHelper.cs:145-148), and
  their only signed-in requests go to StaticAssetPath (:93, :107, :118).
- UNVERIFIED:
  - CreateAsync enables lockout (plan AR-C4). Reading UserManager.CreateAsync at v10.0.16 settles it.
  - A moved ConcurrencyStamp yields ConcurrencyFailure. DemoAccountSeederTests.cs:549-553 settles it.

### Observations (no change asked)
- N1, :48, low. "The loser fails" presumes a collision. Two enabled boots with different
  `Demo:Email` values write disjoint keys, so both can commit. Two marked accounts then remain until
  the next boot deletes one (:130). This is unchanged since 10f6885 and plan:3100-3104, and is for
  7c. UNVERIFIED; a two-provider race settles it.
- N2: "deleted when it is false" (Program.cs:216, IdentitySeedingExtensions.cs:12) means the marked
  account (:17-18). An unmarked account from an older build survives a disabled boot (:18-22;
  plan:3106-3109), and DemoAccountOptions.cs:6 says so exactly. Not misleading.
- N3: plan:1246 and plan:3117 cite IdentitySeedingExtensions.cs:23-27, which is now :24-28. No file
  under src/, tests/ or docs/ cites the shifted files by line (grep).

## Required changes

None.
