Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 493f2c4a31103930525b9a62be542ffbe5f0d693..3beca317cb7733fba8d72ffd714230faf244e877
Head: 3beca317cb7733fba8d72ffd714230faf244e877

This is the third review (r3) of `feat/pr7b2-product-list`, against `thoughts/shared/plans/2026-12-25_pr7b2-product-list.md`.

## What this review rests on

**What I read for it.**
- Both parts of `TestResults/7b2-v5.patch`: the test class (from line 7) and the plan (from line 139).
- At head:
  - `tests/Envanex.IntegrationTests/Identity/RefreshTokenConcurrencyTests.cs`;
  - the plan;
  - `src/Envanex.Infrastructure/Identity/RefreshTokenService.cs`.
- What the trace and the sentences depend on:
  - the types: `RefreshToken.cs`, `RefreshTokenConfiguration.cs`, `Error.cs`, `Result.cs` and `AuthErrors.cs`;
  - for the isolation level and the execution strategy: `SqlServerFixture.cs` and `IdentityDbContextOptionsExtensions.cs`;
  - the neighbouring tests: `RefreshTokenServiceTests.cs` and `RefreshTokenRevocationRetryTests.cs`;
  - for what a client is told: `ResultExtensions.cs` and `TurkishErrorMessages.cs`;
  - for the four places of O3, O4 and O8: `app.js` and `ProductListTests.cs`;
  - the 6a plan (`2026-09-16_auth-infrastructure.md`) and the plan review's O10;
  - the logs: `TestResults/7b2-ci-failed.txt`, `7b2-check*.txt`, and `feat-pr7b2-product-list/gates.txt` and `tester-verdict.md`.

**What rests on the first two rounds.** I did not read or judge the following again:
- Everything outside the patch:
  - all of `src/`. `RefreshTokenService` is unchanged, and I traced it for Q1 but did not review it again;
  - the browser tests, the fixtures and the other documents.
- The five other tests of the class, except for whether one of them rests on one order.
- The plan outside its three changed hunks. The exception is the first paragraph of How the change arrives, which the new paragraph contradicts (R2).
- The first round's findings, and the second round's O1, O2, O5, O6 and O7. They stand as those rounds put them. Of O3, O4 and O8, I checked only the four places in the plan that they are about.

**What the caller reports.** These are the caller's, not evidence of mine:
- the build without warnings and the format check;
- five runs of the class on SQL Server. `TestResults/7b2-check-4.txt` holds their output, but I cannot tell which code produced it;
- the author's trial, with its eight faults.

I ran nothing. Every claim below about SQL Server's locking, EF Core's command order or git history is UNVERIFIED unless a file or a passing test is named for it.

## Findings

### Q1. Every order on SQL Server

In this trace, A is the request that reads the parent first and B is the other.

The test database runs with locking READ COMMITTED:
- `IdentityDbContextOptionsExtensions.cs:21` is a plain `UseSqlServer`, with no execution strategy;
- nothing in `src/`, `tests/` or `db/` turns on READ_COMMITTED_SNAPSHOT.

That the container's database has it off is UNVERIFIED. Settle it with `SELECT is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()` on the fixture's connection. Orders 2 and 3 below would hold under row versioning as well.

**The replay** (`RefreshTokenConcurrencyTests.cs:161-195`). After the setup, the family has the parent R, which is rotated, and the setup's child C, which is live.
1. **B reads R after the family's revocation has committed.**
   - B finds `RevokedAt` set and returns `Auth.InvalidRefreshToken` at `RefreshTokenService.cs:125-128`, before it logs or revokes anything.
   - A read that arrives while A's save holds its lock on R waits for the commit and ends here too.
   - The service means this:
     - a revoked token is checked before a rotated one, in step 5 of the 6a plan (`2026-09-16_auth-infrastructure.md:675`);
     - `RefreshTokenServiceTests.cs:389-405` holds it.
   - This is the order that CI met (`7b2-ci-failed.txt:70`).
2. **B reads R before the commit and loads the live rows after it.**
   - B's first pass (`RefreshTokenService.cs:318-327`) loads nothing, and its save has nothing to write.
   - `HasLiveFamilyRowAsync` (`:276`) finds no live row, so B returns `Auth.RefreshTokenReused` (`:146`).
3. **B reads R, and loads R and C, before A saves.**
   - B's UPDATE waits for A's locks, then matches zero rows.
   - The catch at `:267-274` clears the tracker.
   - The second pass loads nothing and the check passes, so B returns `Auth.RefreshTokenReused`.
   - This is the only order that needs the retry.
4. **B overtakes A and revokes first.** This is order 2 or 3 with A and B swapped. Both are told `Auth.RefreshTokenReused`.

In every order the family ends with R and C revoked for `Reuse`, and no third row. Nothing else can come out:
- R is rotated, so the check at `:130` comes before the expiry check and before the rotation path.
- No new child can appear. So a pass can lose at most once, and the retry cannot run out.
- Both contexts track R before C and save the same two rows, so they take their locks in the same order.
  - A deadlock (1205) would get past the retry, which catches only `DbUpdateConcurrencyException`. It would need the two saves to take their locks in opposite orders.
  - The order in which EF Core puts the commands of a save is UNVERIFIED. It is the same for both requests either way, whether EF Core follows the key or the tracking order. The old tests had the same exposure.

**The expiry** (`:197-225`). The family is R alone: live, and past its idle window. The same four orders apply.
- B reads R after the commit: `Auth.InvalidRefreshToken`, from `:125-128`. CI's iteration 9 (`7b2-ci-failed.txt:39`) is this order.
- Every other order ends in `Auth.RefreshTokenExpired` (`:159`): whether B revoked R itself, found it revoked, or lost one save.
- R ends revoked for `Expired`. Neither request writes a child, because both leave at `:149`, before `:162`.

**The answer to Q1.**
- Both tests hold in every order. `ShouldRefuseBoth` (`RefreshTokenConcurrencyTests.cs:288-298`) accepts {reason, reason} and {reason, `Auth.InvalidRefreshToken`}, and one of the two always comes out.
- In each order, the later request is told what the service means it to be told. It gets `Auth.InvalidRefreshToken` only when it read the parent after the commit.
- But the tests also accept {reason, `Auth.InvalidRefreshToken`} in orders 2 to 4. There the service means both requests to be told the reason:
  - `RefreshTokenService.cs:136-139` and `:151-152`;
  - step 6 of the 6a plan, at `:676`: "whether this caller revoked the family itself or lost to the writer that did".

  Orders 1 and 2 to 4 end with the same results and the same rows, so the tests cannot tell them apart. They now accept one fault: see O1.

**The other five tests of the class rest on no order.**
- **`ShouldLetExactlyOneSucceed` (`:67-81`) and `ShouldEndInOneOfTheTwoAcceptedStates` (`:101-159`).**
  - The second request has two outcomes:
    - It loses the RowVersion predicate. That is the loser exit.
    - It reads a parent that is already rotated. That is reuse, and it revokes both rows.
  - Each of the two outcomes has its accepted state.
  - A reuse request cannot find R revoked, because only it revokes.
  - The split is reported and never asserted on. All five local runs report 20 loser exits and 0 reuses (`7b2-check-4.txt:50`).
- **`ShouldNeverLeaveTwoLiveRowsInTheFamily` (`:83-99`).** The filtered unique index holds it in any order.
- **`RevokeFamilyAsync_RacingARotation_ShouldLeaveNoLiveRowInTheFamily` (`:227-246`).**
  - If the rotation commits first, the revocation's first save loses, and its second pass revokes R and the child.
  - If the revocation commits first, the rotation's UPDATE loses (`RefreshTokenService.cs:174`).
  - Only one rotation is possible, so the retry cannot run out.
- **`RevokeFamilyAsync_RacingARotation_ShouldNotThrow` (`:248-272`).** Both requests return a `Result` in each of those orders.

### Q2. What the two tests protect

Each of the two fails if what its name says breaks:
- **Either request is issued a token.**
  - `:293` fails.
  - So does the rows check: a third row at `:191`, or a second row at `:221`.
  - If a rotated token is accepted, `MarkRotated` throws (`RefreshToken.cs:108-113`), and `Should.NotThrowAsync` fails.
- **The family is not revoked, is revoked in part, or is revoked for the wrong reason.** `:191` or `:221` fails.
- **The reason is lost.** A replay or an expired token that is called `Auth.InvalidRefreshToken` for both requests fails at `:295`.
- **The retry is removed.** This fails only in iterations that take order 3, as it did in the old tests.

Two small gains: the new tests compare the whole `Error` record, code and message, where the old ones compared the code only. And they check the rows, which the old ones did not.

**What the old assertions protected and the new ones do not.** In orders 2 to 4, the old tests required both requests to be told the reason. Nothing replaces that (O1).

### Q3. Comments and sentences

True:
- **The test class.**
  - `RefreshTokenConcurrencyTests.cs:189`;
  - `:282-287`, apart from O2;
  - the two output lines (`:194`, `:224`);
  - both test names.
- **The CI paragraph, plan:262-272**, apart from O4 to O6:
  - Against `7b2-ci-failed.txt`:
    - 72 browser tests passed (:88);
    - 2 of 815 failed (:85);
    - both failures are in this class (:21, :52), with the outcomes at :39 and :70.
  - From Q1:
    - "as `RefreshTokenService` means it to";
    - "Both tests hold in either order now".
  - "The service is unchanged": the patch has no hunk under `src/`.
  - "Settled the rest of the plan review's O10": O10's four points are at `2026-12-26_feat-pr7b2-product-list-plan-review.md:151-156`, and plan:490 leaves O10 to these runs.
  - "Steps 4 to 6" and "The db-review stands": they match plan:460-469, and nothing changed under `Persistence/`.
- **plan:260**, "between 1 min 45 s and 1 min 51 s". This is true of the runs on the owner's machine since the second run:
  - `7b2-check-3.txt:45`, 1 m 51 s;
  - `feat-pr7b2-product-list/tester-verdict.md:32`, 1 m 45 s;
  - `feat-pr7b2-product-list/gates.txt:426`, 1 m 47 s.

  CI's 1 m 17 s (`7b2-ci-failed.txt:88`) belongs to the next paragraph.
- **plan:370**, the Files line.
- **The four places that O3, O4 and O8 are about:**
  - **O8, plan:154-156.**
    - "By its number among its like" is what `app.js:76-83` does: every key ends in that number.
    - An injected button shifts only the numbers of its own like.
    - The sentence now matches `app.js:68-70`.
  - **O3, plan:159.**
    - "Leaves the focus to a reader who has moved it" is what `app.js:133` decides. A heading or a row takes the focus only from body or from `last`.
    - So a reader who typed without moving the focus loses it, as the sentence now allows.
    - A click on empty space puts the focus on body, which `app.js:104` counts as nobody's. Read "moved it" as "put it on something".
  - **O3, plan:288.** It uses the same words.
  - **O4, plan:289.**
    - "When a product's read has failed" is `ProductListTests.cs:320`.
    - "After another try on either page" is `:326` and `:283`.
    - "When a session has ended" is `LiveCircuitTests`, as the second round found.
    - The list's own failure is no longer claimed.

False: R1, and R2, which this change makes false.

### Observations

- **O1 (observation) at `RefreshTokenConcurrencyTests.cs:184`, `:215` and `:288-298`. The fault that the tests now accept.**
  - **What is no longer protected.** No test protects `RefreshTokenService.cs:136-139` any more: "Whether this racer revoked the family itself or lost to the one that did, the answer it owes the caller is the same". `RefreshTokenRevocationRetryTests` forces only `RevokeFamilyAsync`.
  - **A fault that would pass.** In the reuse or the expiry branch, a catch in place of the retry that returns `Auth.InvalidRefreshToken` when the revocation loses.
    - That is the rotation's loser exit (`:174-187`) copied, so it is a likely refactor.
    - Both tests stay green. Only the printed count changes, down from "20 of 20 iterations overlapped" (`7b2-check-4.txt:58`, `:65`).
  - **What it would cost.**
    - All three codes are 401 (`ResultExtensions.cs:25-27`) and differ only in the Turkish text (`TurkishErrorMessages.cs:17-19`).
    - No token is issued either way, and the family is revoked either way.
  - **Two ways back, neither tied to an order:**
    1. **In this class, for the replay only.**
       - Capture event 2001 (`RefreshTokenService.cs:134`) for each family.
       - Assert that the number of `Auth.RefreshTokenReused` answers equals the number of 2001 lines.
       - Order 1 gives one line and one answer, orders 2 to 4 two and two, and the fault two lines and one answer.
       - The expiry branch logs nothing, so this cannot cover it.
    2. **In `RefreshTokenRevocationRetryTests`, deterministic, for both branches.** Arm `LosingSaveInterceptor` with `RevokeOutOfBandAsync` after the setup. Then:
       - replay a rotated token and expect `Auth.RefreshTokenReused`;
       - advance the clock 8 days, present a live token, and expect `Auth.RefreshTokenExpired`.
- **O2 (observation) at `RefreshTokenConcurrencyTests.cs:284-285`.**
  - "Before the first one's revocation was committed" does not fit order 4. There the second request revokes the family, and the first one's revocation commits nothing.
  - "Before the family's revocation was committed, by either of them" would be exact.
  - The first sentence and the `<returns>` line are true.
- **O3 (observation) at `:197-225`. The expiry family is one row.**
  - So the test cannot tell the family's revocation from the token's.
  - Neither can `RefreshTokenServiceTests.RotateAsync_ExpiredToken_ShouldRevokeTheFamily` (`:374-386`), whose family is also one row.
  - It is no regression: the old test checked no rows at all.
  - One rotation before `_time.Advance` would make the family two rows, and the expected list `["Expired", "Expired"]`.
- **O4 (observation, UNVERIFIED) at plan:265.** "The two tests are as old as PR 6a, and this branch had changed neither them nor what they test."
  - **What the documents show.**
    - The 6a plan names five tests in this class, and not these two (`2026-09-16_auth-infrastructure.md:760-771`; :1076, "5 cases").
    - The two tests' comments echo that plan's Phase 4 db-review notes (:676-677). That fits their having come in that round.
    - None of this branch's reviews mentions the class or the service.
  - **How to settle it.** Run:
    - `git log --diff-filter=A --format='%h %ad %s' -S ShouldBothReturnRefreshTokenReused -- tests/Envanex.IntegrationTests/Identity/RefreshTokenConcurrencyTests.cs`;
    - `git diff --stat 493f2c4 51a4dc6 -- src/Envanex.Infrastructure/Identity tests/Envanex.IntegrationTests/Identity`, which should print nothing.
- **O5 (observation) at plan:269-271.**
  - "They also check more than they did" is true. Beside O1, though, it reads as if the new tests were stronger in every respect.
  - One sentence would say what was given up: when both requests read the token before the family is revoked, the one that lost the revocation may now be told `Auth.InvalidRefreshToken` without a test failing.
- **O6 (observation) at plan:268-269.** "The browser tests run beside the integration tests now, and that may be what brought it out."
  - The sentence is hedged, and so not false.
  - On the owner's machine, the two have run side by side in every full run (`7b2-check-3.txt:35-39`). Yet that machine has never met the order: the five class runs report 20 of 20 overlaps in both tests (`7b2-check-4.txt`).
  - The smaller CI runner is at least as likely a cause.

## Required changes

1. **R1, `tests/Envanex.IntegrationTests/Identity/RefreshTokenConcurrencyTests.cs:174-176`. A false statement.**
   - The comment says: "If both read the parent before either has revoked the family, both load the same live rows and try to stamp them; the second save matches zero rows."
   - That does not follow in order 2 of Q1. There B reads the parent before the commit and loads the live rows after it. It finds none and saves nothing, so no save matches zero rows. Only order 3 makes the exception.
   - Change only the comment. For example: "If both read the parent before either has revoked the family, both come here. If both also load the live rows before either has saved, both try to stamp the same rows, and the second save matches zero rows."
2. **R2, plan:222, against plan:262-272. A false statement that this change makes.**
   - plan:221-222 says: "If a check fails after that, the step stops and the patch goes back to its author. Nobody repairs it on the spot. That happened once, see below."
   - CI's first run is a second time. The check failed, the step stopped, and the author's answer came back as `7b2-v5.patch`.
   - The sentence itself is unchanged, but the paragraph that this change adds below it contradicts it.
   - Make it "twice". In the same place, the list of patches (plan:220-221) can add "and then the answer to CI's first run".

Nothing else must change before the merge. The service is right, and the new assertions are right in every order. Both required changes are one sentence each.

O1 weighs most among the observations. It is a fault that the tests now let pass. Whether to close it before the merge is for the human to decide.
