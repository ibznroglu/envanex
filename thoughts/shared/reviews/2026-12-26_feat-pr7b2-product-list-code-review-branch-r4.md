Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..8b4274c4a645e634e3016683d7a955aeeff54577
Head: 8b4274c4a645e634e3016683d7a955aeeff54577

This is the fourth review (r4) of `feat/pr7b2-product-list`, against `thoughts/shared/plans/2026-12-25_pr7b2-product-list.md`.

## Findings

### What this review rests on

**What I read for it.**
- Both parts of `TestResults/7b2-v6.patch`: the two test classes (from line 7) and the plan (from line 170).
- At head:
  - `RefreshTokenConcurrencyTests.cs` and `RefreshTokenRevocationRetryTests.cs`;
  - the plan;
  - `RefreshTokenService.cs`, for the traces only.
- What the new tests and sentences depend on:
  - `RefreshToken.cs`, `RefreshTokenRevocationReason.cs`, `Result.cs`, `Error.cs`, `AuthErrors.cs` and `RotatedRefreshToken.cs`;
  - `SqlServerFixture.cs` and `DatabaseCollection.cs`.
- For the plan's totals:
  - the nine created integration test classes, and the modified ones;
  - the test hunks of `TestResults/7b2-v3.patch` and `7b2-v4.patch`;
  - the logs `7b2-check.txt` to `7b2-check-5.txt`, `7b2-ci-failed.txt` and `feat-pr7b1b-visual-identity/gates.txt`.
- For "PR 6a (#11)": `docs/roadmap.md:56`.

**What rests on the first three rounds.** I did not read, trace or judge these again:
- Everything outside the patch:
  - all of `src/`. The service is unchanged, and I read it only for the traces;
  - the browser tests, the fixtures and the other documents.
- The replay race's four orders, as the third round traced them (r3 Q1). I traced only the expiry race, which this patch changes.
- The five other tests of `RefreshTokenConcurrencyTests`, and the two older tests of `RefreshTokenRevocationRetryTests`.
- The plan outside its changed hunks. All three rounds' findings on it stand.

**What the caller reports.** None of this is my evidence:
- the build without warnings and the format check;
- the run of the two classes. `7b2-check-5.txt:14-16`, `:69-71` and `:107-109` show 0 warnings, then 7 and 4 tests passed, but I cannot tell which code produced it;
- the git facts: the two race tests came with 83f6cef, and nothing changed under the two Identity folders between main and 51a4dc6;
- the author's trial of O1's fault.

I ran nothing. Every claim below about EF Core's command order, SQL Server's locking or git history is UNVERIFIED unless a file or a log is named for it.

### Q1. The third round's required changes

- **R1: met. `RefreshTokenConcurrencyTests.cs:174-179`.**
  - The comment now states two conditions:
    - reading the parent before the revocation brings both requests to the reuse branch (`:174-176`);
    - only if both also load the live rows before either has saved does the second save match zero rows (`:176-177`).
  - So r3's order 2 no longer contradicts it. There the second request loads the rows after the commit and saves nothing.
  - It follows r3's example. "Both come here" became "both come to the reuse branch", because the first sentence already uses "here" for the test's situation. "Can put" is also more exact than "put".
- **R2: met. Plan `:219-223`.**
  - It now says "That happened twice" (`:222`).
  - The list of patches ends "and then the answer to CI's first run" (`:221`).
  - The two times:
    - the first full run, where 1 of 66 browser tests failed (`7b2-check.txt:85`);
    - CI's first run (`7b2-ci-failed.txt:85`).
  - No other check log shows a failure: `7b2-check-2.txt:43-45`, `7b2-check-3.txt:43-45`, `7b2-check-4.txt` (five runs, `:69-71` to `:281-283`), `7b2-check-5.txt:69-71` and `:107-109`.
  - "Once a patch is applied" replaces "after that". After the longer list, "after that" would have pointed at the CI answer alone.

### Q2. O1, and the expiry race

**Both new tests force the loss, one for each branch.**
- **The replay** (`RefreshTokenRevocationRetryTests.cs:111-133`).
  - The setup rotation (`:116`) runs before the interceptor is armed (`:122`). So R is rotated and C is live.
  - The replay reads R (`RefreshTokenService.cs:101-108`), passes `:125` and enters the reuse branch at `:130`.
  - Each of the three saves of its revocation (`:327`) is failed by the interceptor (`RefreshTokenRevocationRetryTests.cs:302-311`).
  - Before the third throws, `RevokeOutOfBandAsync` (`:191-205`) commits a revocation of R and C. It uses a context of its own without the interceptor (`SqlServerFixture.cs:69-77`).
  - The re-read after the loop (`RefreshTokenService.cs:289`) finds no live row, so the answer is `Auth.RefreshTokenReused` (`:146`).
- **The expiry** (`RefreshTokenRevocationRetryTests.cs:135-152`).
  - R alone, live, 8 days after issue against an idle window of 7 (`:140`, `:239`).
  - The request enters the expiry branch at `RefreshTokenService.cs:149`, and the same three losses follow.
  - The answer is `Auth.RefreshTokenExpired` (`:159`).
- **Three saves, exactly.** Nothing reaches the database before the third interception, so every attempt reloads live rows and has something to stamp. Both tests assert the count (`:129`, `:148`).
- **The winner differs from a racer's.** The stand-in winner revokes for `Logout` (`:201`), not for the loser's own reason as a racing replay would. The service's answer does not depend on who won (`RefreshTokenService.cs:136-139`), so the tests hold that as well. Their names say "another writer".

**Each fails on the fault that O1 names.** Take a catch in place of the retry, returning `Auth.InvalidRefreshToken` on a loss:
- The first save throws and the catch answers `Auth.InvalidRefreshToken`. The replay test fails at `:126`, the expiry test at `:147`.
- Each test enters only its own branch:
  - a fault in the reuse branch fails only the replay test;
  - a fault in the expiry branch fails only the expiry test.

  That agrees with the author's trial as the caller reports it.
- Two near variants fail as well:
  - **A catch that re-reads and answers `Auth.InvalidRefreshToken` only once the family is dead.** The third loss comes after a real revocation, so the test fails at the same line.
  - **A catch that keeps the right answer but drops the retry.** `Attempts` is 1, so `:129` or `:148` fails.
- The race tests stay green under the same fault (r3 O1). So these two are the only tests that hold `RefreshTokenService.cs:136-139` and `:151-152`.
- That each fails at runtime is UNVERIFIED. To settle it, put the fault into one branch, then run `dotnet test tests/Envanex.IntegrationTests --filter "FullyQualifiedName~RefreshTokenRevocationRetryTests|FullyQualifiedName~RefreshTokenConcurrencyTests"`.

**Neither can fail without a fault in the code.** Nothing in them races or reads real time:
- **The clock.** It is the fake one, moved only by the test thread (`RefreshTokenRevocationRetryTests.cs:35`, `:140`).
- **The interceptor.**
  - It is disarmed while the user, the token and the setup rotation are written (`:281`, `:297-300`).
  - `Arm` resets its count (`:285-290`).
- **The out-of-band writer.**
  - It revokes rows that the service has only read.
  - The service's save was stopped before it sent anything, so the writer cannot block or lose.
  - The older test at `:54-83` does the same and passed (`7b2-check-5.txt:103`).
- **The double-revocation guard.** `Revoke` throws on a revoked row (`RefreshToken.cs:146-152`). That cannot happen here:
  - every pass reloads after `ChangeTracker.Clear()` (`RefreshTokenService.cs:272`);
  - the writer loads only live rows (`RefreshTokenRevocationRetryTests.cs:195-197`).
- **Isolation.** The class runs in the serial `DatabaseCollection`, and `ResetIdentityAsync` clears the identity tables before each test (`:43-49`, `SqlServerFixture.cs:202-219`).

**The expiry race holds in all four orders.** It now starts with a rotation, as O3 proposed.
- **The setup** (`RefreshTokenConcurrencyTests.cs:208-209`).
  - The family is R, rotated, and C, live.
  - The clock is 8 days on (`:213`), past C's idle window (`RefreshToken.cs:92`).
  - Both racers present C (`:217`).
- **The orders.** A is the racer that reads C first.
  1. **B reads C after the family's revocation is committed.** `RevokedAt` is set, so B is told `Auth.InvalidRefreshToken` (`RefreshTokenService.cs:125-128`). This is the order that CI met.
  2. **B reads C before the commit and loads the live rows after it.** There is nothing to stamp, the check at `:276` passes, and B is told `Auth.RefreshTokenExpired` (`:159`).
  3. **B loads R and C, or one of them, before A saves.**
     - Its UPDATE matches zero rows, and the catch at `:267-274` clears the tracker.
     - The second pass finds nothing, so B is told `Auth.RefreshTokenExpired`.
  4. **B revokes first.** This is order 2 or 3 with A and B swapped. Both are told `Auth.RefreshTokenExpired`.
- **What holds in every order.**
  - `ShouldRefuseBoth` (`RefreshTokenConcurrencyTests.cs:299-309`) accepts the result, and A is always told the reason.
  - Neither racer reaches the rotation (`RefreshTokenService.cs:162`), so no third row is written.
  - C is never rotated, so nobody can be told `Auth.RefreshTokenReused`.
  - R and C end revoked for `Expired` (`RefreshToken.cs:154-155`), which is the list at `RefreshTokenConcurrencyTests.cs:226`.
  - The retry cannot run out: there is only one other writer, and no new child.
- **What the second row adds.** The test can now tell the family's revocation from the token's. A revocation of C alone would leave R's reason null and fail `:226`.

### Q3. Comments and sentences

True:
- **`RefreshTokenConcurrencyTests.cs`:**
  - `:174-179` (R1), `:189`, `:207` and `:224`;
  - `:211-212`, which still holds with the new token;
  - `:287-292`, O2's wording;
  - `:293-297`, which names r3 O1's gap and the class that closes it.
- **`RefreshTokenRevocationRetryTests.cs`:**
  - `:18-25`. The new tests also lose on the final attempt, so "the interleaving it needs" fits all four tests;
  - `:119-121`, `:128` and `:142`;
  - both test names.
- **The plan's paragraphs on CI's first run.**
  - `:219-223` (R2, above).
  - `:265`.
    - "PR 6a (#11)": the roadmap records 6a as #11 (`docs/roadmap.md:56`).
    - "Came with" is git history, reported by the caller as 83f6cef, and UNVERIFIED by me.
    - "Changed neither them nor what they test": no hunk of v3 to v5 touches `src/Envanex.Infrastructure/Identity`, `src/Envanex.Application/Authentication` or `src/Envanex.Domain`. The one Infrastructure file that the race tests pass through, `DependencyInjection.cs`, gains only `SampleCatalogueOptions` (`7b2-v3.patch:695-701`).
    - To settle it from git: `git diff --stat 493f2c4 51a4dc6 -- src/Envanex.Infrastructure/Identity src/Envanex.Application/Authentication src/Envanex.Domain tests/Envanex.IntegrationTests/Identity` should print nothing.
  - `:266-268`, "only if both read the token before its family's revocation is committed", and the later request's `Auth.InvalidRefreshToken`. See r3 Q1 and the expiry trace above.
  - `:268-270`.
    - CI started the browser and the integration tests together (`7b2-ci-failed.txt:9-10`). That was the first CI run of the browser project, which this branch creates.
    - The owner's full runs passed the old tests with the two side by side: `7b2-check.txt:83-85`, `7b2-check-2.txt:43-45`, `7b2-check-3.txt:43-45`, and r3 O6.
  - `:272-277`.
    - "Accept either order".
    - "Every row of the family is revoked, for the right reason": the lists at `:191` and `:226` hold a reason for every row, and `Revoke` sets the reason and the time together.
    - "Neither request was issued a token": there is no third row, and `ShouldRefuseBoth` holds both requests to a failure.
    - The sentence on what the tests cannot see any more (r3 O1).
    - "Two new tests … force that loss … and hold the answer" (Q2).
    - "The service is unchanged": v5 and v6 have no hunk under `src/`.
    - Steps 4 to 6 without the db-review, as `:474-476` now say.
- **The plan's other changed hunks.**
  - Files (`:375-376`), Tests to add (`:427-428`) and Validation (`:450`).
  - The totals 131 = 129 + 2 and 817 = 686 + 131.
    - 686 is the integration count in the last PR's gates (`feat-pr7b1b-visual-identity/gates.txt:347`).
    - The measured 808 (`7b2-check-2.txt:43`) and 815 (`7b2-check-3.txt:43`, `7b2-ci-failed.txt:85`) are 686 + 122 and 686 + 129.
  - Step 6 (`:474-476`): this answer changes neither a query nor a page.
  - The Code review response (`:535-538`). R1 and R2 are made as proposed. O1 went to the retry tests, O2 and O3 to the race tests, and O4 to O6 to the two paragraphs.

False: one number, at `:399-400` (R1).

### Observations

- **O1 (observation, low) at plan `:219-221`.** The list of patches ends with the answer to CI's first run.
  - This patch, the answer to the third round, came after that and is not named.
  - "The answers to the code review" stands before CI's answer, so it does not cover this one.
  - One more clause would complete it.
- **O2 (observation, low) at `RefreshTokenRevocationRetryTests.cs:131-132` and `:150-151`.**
  - `liveRows.ShouldBeEmpty()` holds by the out-of-band writer alone. It revokes every live row on the final attempt (`:191-205`), and nothing writes after it.
  - So the line confirms the arrangement: the family is dead when the last save loses. It does not test the service.
  - The older test does the same at `:72-73`. The answer and the count are what protect.
- **O3 (observation, UNVERIFIED) at `RefreshTokenConcurrencyTests.cs:197-230`. The expiry race now has the replay race's lock-order exposure.**
  - Both racers save two rows now. The old one-row family had no such exposure.
  - Both contexts update the same two rows, so they take their locks in the same order, whether EF Core sorts the commands by key or by tracking order:
    - each context tracks C first (`RefreshTokenService.cs:101-108`);
    - then R (`:318-320`).
  - A deadlock (1205) would need opposite orders, and it would get past the retry.
  - This is r3's argument for the replay race, and EF Core's command order stays UNVERIFIED. To settle it, log `Microsoft.EntityFrameworkCore.Database.Command` for both racers' saves in a few iterations.
- **O4 (observation, low) at `RefreshTokenRevocationRetryTests.cs:135-152`.**
  - The expiry test's family is one row, so it cannot tell the family's revocation from the token's.
  - Its subject is the answer, and the race test now covers the family.
  - `RefreshTokenServiceTests.RotateAsync_ExpiredToken_ShouldRevokeTheFamily` still has a one-row family (r3 O3).

## Required changes

1. **R1, plan `:399-400`. A false statement that this patch makes.**
   - The plan says: "Of the 131, 67 need no host and no database." I count 66.
   - **Need neither, 66.** None of these classes has a collection, a fixture, a host or a database context:

     | Class | Cases |
     |---|---|
     | `ComponentRulesTests` (`:28`, `:35`, `:48`) | 3 |
     | `ProductListAddressTests` (`:16-104`) | 32 |
     | `ProductListNavigationTests` | 9 |
     | `ProductTextTests` | 12 |
     | `LatestCallTests` | 5 |
     | Of the modified classes: `ShelfLabelTests` (`:49-50`) | 1 |
     | Of the modified classes: `StyleSheetTests` (`:77`, `:149-151`) | 4 |

   - **Need the database, 65.** Of these, `ProductPagesTests`, `UseCaseInvokerTests`, `LoginPageTests` and three of `SampleCatalogueSeederTests` also start a host:

     | Class | Cases |
     |---|---|
     | `ProductPageTests` | 20 |
     | `SampleCatalogueSeederTests` | 5 |
     | `ProductPagesTests` | 22 |
     | `UseCaseInvokerTests` | 15 |
     | `LoginPageTests` (`:156`) | 1 |
     | `RefreshTokenRevocationRetryTests` | 2 |

   - 66 + 65 = 131.
   - **Where the cases come from.** I took which cases the branch added to the modified classes from the test hunks of `7b2-v3.patch` and `7b2-v4.patch`: 122 and 7 cases, which match the measured totals above.
     - This comes from the patches, not from git, so it is UNVERIFIED as history.
     - To settle it, compare `dotnet test tests/Envanex.IntegrationTests --list-tests` at `493f2c4` and at `8b4274c`.
   - **Counted by test bodies, it is 68.** `SampleCatalogueSeederTests.cs:33-43` and `:104-116` touch neither a host nor a database themselves, but their class resets the database before and after each case (`:27`, `:30`). No consistent reading gives 67.
   - **The fix.** Change only the number, to 66. If those two are meant to count, write 68 and say that they are counted.
   - The predicate that this patch introduces is the right one. The old one was further off: 88 of the 129 started no host.

Nothing else must change before the merge:
- R1 and R2 of the third round are met.
- The two new tests close O1 for both branches. Each fails on O1's fault, and neither can fail without a fault in the code.
- The expiry race holds in every order.
- Every other new or changed sentence in the patch is true.
