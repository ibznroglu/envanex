Verdict: APPROVED
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1
Range: 503cd552d49056449f075a4ccda35f5adf807cce..f20b8c126f1d29cbcdf8cae43f804d5bd20f6c4c
Head: f20b8c126f1d29cbcdf8cae43f804d5bd20f6c4c

## Findings

### How this re-review was done

- This is re-review r2 of Phase 1.
  - "The earlier review" is `2026-11-17_feat-pr7-session-security-code-review-phase1.md` (NEEDS_REVISION on
    9498132, R1).
  - "r1" is `2026-11-18_feat-pr7-session-security-code-review-phase1-r1.md` (APPROVED on 260cb61).
  - "The db review" is `2026-11-18_feat-pr7-session-security-db-review-phase1.md` (DB_APPROVED on 6f43931).
- The change under review is f20b8c1. Per the caller, the advisor checked two things; I did not:
  - `git diff --name-only 260cb61 f20b8c1 -- src tests` lists only the two test files;
  - the plan blob is still da84b6a.
- Read with the Read tool:
  - in full:
    - both changed files;
    - SessionVerdictService.cs and SessionStateReader.cs;
    - the fixtures SessionReaderControl.cs, ControllableSessionStateReader.cs, SessionTestHost.cs,
      CapturingLoggerProvider.cs and SessionPrincipalFactory.cs;
    - the other Phase 1 test classes: EnvanexSessionOptionsGuardTests.cs, SessionTimesTests.cs,
      CookieSignInSessionTimesTests.cs and SessionAppSettingsTests.cs;
    - the three earlier review files;
  - in part: DependencyInjectionTests.cs:55-87, AggregateRootTests.cs:40-59, plan:830-1077 and plan:2405-2434.
- Records read (not git):
  - the coder's recorded patch of this fix, `TestResults/feat-pr7-session-security/phase1-coder-acead7b-20261118T181325.patch`;
  - S1's `mutations/M3.txt` and `mutations/M4.txt`;
  - `tester-verdict.md` and `phase1-filters-acead7b-20261118T170758.txt`.
- Grep:
  - every Shouldly assertion and `Record.Exception` in the Phase 1 test classes and the fixtures;
  - `ShouldBeAssignableTo` across tests/;
  - the pinned versions: Shouldly 4.3.0 (Directory.Packages.props:44) and xunit 2.9.3 (:46);
  - the analysis settings (Directory.Build.props:7-9).
- Learn:
  - `TaskCanceledException` derives from `OperationCanceledException`.
  - `HashSet<T>.SetEquals` throws `ArgumentNullException` when `other` is null.
  - `DbConnection.OpenAsync(CancellationToken)`:
    - "The default implementation will return a cancelled task if passed an already cancelled
      cancellationToken";
    - providers override it, and "The cancellation token can optionally be honored."
  - Microsoft.Data.SqlClient `SqlConnection.OpenAsync(CancellationToken)` (the 7.1 page): the token "can be
    used to request that the operation be abandoned". The page does not state the already-cancelled case.
  - SqlClient "Asynchronous programming": "Cancellation is best effort ... the observed exception depends on
    where cancellation occurs."
  - CA2016: passing `CancellationToken.None` explicitly does not violate the rule.
- Shouldly's source is not open to me.
  - That `ShouldBeAssignableTo<T>()` passes on null for a reference `T` is the advisor's reading. I take it as
    given.
  - Every other claim below about how a Shouldly or xUnit call treats null is UNVERIFIED and names what settles
    it.
- I have no shell.
  - I did not see the diff of f20b8c1. I reconstruct it from the patch record and from line evidence (F1).
  - I built, ran and mutated nothing.
  - I read the working tree. The session's opening git status, a snapshot, showed it clean, with f20b8c1 as the
    newest commit.
- Outside the four hunks I rely on the earlier review, r1 and the db review, since nothing else changed. Their
  findings and O1-O9 stand and are not repeated.
- H1 to H17 bind as the plan records them. This commit touches tests only and cannot loosen `I + δ`, the
  absolute lifetime or G = 0.

### Summary

- Each of the four assertions now fails on a null value and keeps its test's intent and message. By reading,
  each still passes for the outcome its test expects (F2-F5).
- The patch record and the line evidence show nothing else changed in the two files (F1).
- Two of the four now require the real store to throw for a token cancelled before the call:
  SessionStateReaderTests.cs:92 and SessionVerdictServiceTests.cs:656.
  - The tester's green at acead7b did not show that, because both assertions passed on null then.
  - The run at f20b8c1 is the first that can (O1).
- Item 3: no other assertion in Phase 1's tests passes on null where its test exists to rule null out. One relies
  on a Shouldly behaviour I cannot read, and a second test backs it up (F6).
- F7 says what the M3 re-run and the two new mutations must show.
- No required change.

### F1 - The diff of f20b8c1 (caller's item 2) - no defect; UNVERIFIED against git

- The patch record has four hunks, with 8 insertions and 1 deletion:
  - SessionStateReaderTests.cs `@@ -89,6 +89,7 @@` adds `exception.ShouldNotBeNull();` (:92).
  - SessionVerdictServiceTests.cs `@@ -405,7 +405,10 @@` splits the single expression
    `(await read.Completion.WaitAsync(RealTimeBound)).ShouldBeAssignableTo<OperationCanceledException>(message)`
    into three statements, each `message` the same:
    - a local, `outcome` (:408);
    - `outcome.ShouldNotBeNull(message)` (:409-410);
    - `outcome.ShouldBeAssignableTo<OperationCanceledException>(message)` (:411-412).
  - `@@ -589,6 +592,7 @@` adds `exception.ShouldNotBeNull();` (:595).
  - `@@ -649,6 +653,8 @@` adds `outcome.ShouldNotBeNull(message)` (:656-657), with :659's message.
- The working tree matches the patch's after-side in all four hunks.
- Line evidence that nothing else moved:
  - S1's logs record acead7b's line numbers, and each lands on the same statement at f20b8c1. The shift is:
    - 0 up to :405;
    - +3 up to the caller-cancel hunk;
    - +4 up to the abandoned-read hunk;
    - +6 after it.
  - From M3.txt: the cooperative case :408 -> :408, and the token case :458 -> :461.
  - From M4.txt:
    - hang :372 -> :372;
    - cooperative :406 -> :406;
    - clock-in-call :435 -> :438;
    - token :467 -> :470;
    - anchored :502 -> :505;
    - spans-cap :556 -> :559;
    - abandoned :641 -> :645;
    - logs :678 -> :684.
  - The earlier review's references into SessionVerdictServiceTests.cs fit the same offsets:
    - up to :389, and :406-407: unchanged;
    - :419, :432-433, :444, :458, :476, :500, :503 and :532: 3 higher now;
    - :603: now :607.
  - The db review's SessionStateReaderTests.cs:79-93 is now :79-94.
  - The 28 test names still match the plan: 5 at plan:915-919 and 23 at plan:921-952.
  - No fixture is in the patch, and none is in the advisor's path list.
- Reading cannot exclude a same-length edit elsewhere in the two files.
  - `git diff 260cb61 f20b8c1 -- src tests` settles it.
  - By the patch record, `--stat` reads "2 files changed, 8 insertions(+), 1 deletion(-)".
  - By the same record, the blobs move from 76fc757 to 0943562 (reader tests) and from 1ac25e6 to abb5ceb
    (verdict tests). UNVERIFIED.

### F2 - SessionStateReaderTests.cs:92-93, `ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException` - correct

- The value is `Record.ExceptionAsync` (:90). It is null when nothing is thrown: that is xUnit's contract,
  UNVERIFIED, and mutation A settles it.
- The null check is :92. That `ShouldNotBeNull` fails on null is UNVERIFIED by me; mutation A settles it at this
  line.
- By reading, it passes for the expected outcome:
  - The token is cancelled before the call (:84-85), and the reader hands it to the terminal operator
    (SessionStateReader.cs:40).
  - So the first await in the query that takes the token gets one already cancelled. The usual result,
    `TaskCanceledException`, is an `OperationCanceledException` (Learn).
  - Learn settles this only for the base `DbConnection.OpenAsync`. That EF Core 10 and SqlClient 6.1.6 throw
    here, rather than complete, is UNVERIFIED (O1).
- Intent and message:
  - The name requires an OCE to be thrown. "Nothing thrown" now fails, and the name already excluded it.
  - There is no message, as at :93.
- New coverage:
  - Before f20b8c1, a reader that dropped its token passed this test on null, under the advisor's reading.
  - Nothing else in Phase 1's tests guarded SessionStateReader.cs:40 against that. Now :92 and :656 do (F7,
    mutation A).

### F3 - SessionVerdictServiceTests.cs:408-412, the cooperative case's control - correct

- The value is the fixture's record of how the reader call ended (SessionReaderControl.cs:251, :255-257,
  :372-374):
  - null on success;
  - otherwise the exception it ended with.
- The null check is :409.
- By reading, it passes for the expected outcome:
  - `Hang(observeToken: true)` (:396) makes the call wait on `pending.Release.Task.WaitAsync(ct)`
    (SessionReaderControl.cs:289-291), with the linked token (SessionVerdictService.cs:151, :255).
  - The advance at :403 cancels that token. The wait throws a `TaskCanceledException`, and the fixture records
    it.
  - The test releases only in `finally` (:417), after the assertions, and the collection is serial. So the call
    cannot reach the store first.
- Intent and message are unchanged.
  - Both assertions carry the same "Control:" message. A reader that returned instead of throwing is exactly
    what that message calls "the non-cooperative case".
  - The await still happens once, at the same point.
  - The order of :406-:413 is unchanged.
- Reachability: by reading, no change in src can make this value null.
  - src decides only which token the call gets, and a cancelled one gives an OCE.
  - A token nothing cancels (M3) leaves the call hung, so :408 times out first (M3.txt:34-36).
  - So :409 guards the fixture's observing hang, not src, and no src mutation can prove it (F7). It is a
    control; it needs no proof.

### F4 - SessionVerdictServiceTests.cs:595-596, `CheckAsync_WhenTheCallersTokenIsCancelled_ShouldThrowOperationCanceledException` - correct

- The value is `Record.ExceptionAsync` over `checking.WaitAsync(RealTimeBound)` (:593).
- The null check is :595.
- By reading, it passes for the expected outcome:
  - The caller's token is linked into the read token (SessionVerdictService.cs:139).
  - Cancelling it (:591) ends the wait (:157) with a `TaskCanceledException`, and clause (1) rethrows it
    (:165-170).
  - So `checking` ends cancelled, and awaiting it throws an OCE.
  - The clock does not move in this case, so the deadline cannot intervene.
- Intent and message: the name requires an OCE. There is no message, as at :596.
- New coverage. A check that swallowed the caller's cancellation, and returned a verdict without logging, passed
  this test before:
  - :596 passed on null (the advisor's reading);
  - :597 held, because the linked token was cancelled;
  - :598 held, because nothing was logged.
  Now the test fails at :595 (F7, mutation B).

### F5 - SessionVerdictServiceTests.cs:652-659, `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope` - correct

- The value is the released read's outcome (:651-652).
- The null check is :656.
- The order is :654 (`ShouldNotBeOfType<ObjectDisposedException>`), then :656, then :658.
  - Under the defect the test is named for, :654's message still fires first.
  - A null outcome passes :654. Under M3, S1's run kept this test green (M3.txt:65), and by reading the outcome
    was null. So :656 is the line that rejects it.
- By reading, it passes for the expected outcome:
  - Once released, the hung call goes on to the real reader with the linked token
    (SessionReaderControl.cs:295-298). The deadline cancelled that token at :644.
  - Its scope and both sources are still alive. The read owns them and disposes them only when it ends
    (SessionVerdictService.cs:244-262).
  - The reader hands the cancelled token to `FirstOrDefaultAsync` (SessionStateReader.cs:40). This is the same
    runtime fact as F2, and it is UNVERIFIED (O1).
- Intent and message:
  - :657 reuses :659's message, which already said the read "should have ended on its token". The null check
    enforces what :658-659 already claimed.
  - Whether the test can tell a disposed scope apart is unchanged. For that I rely on the earlier review's
    UNVERIFIED entry.
- New coverage: M3, which stayed green at acead7b per S1, and a reader that drops its token (F7).

### F6 - Other assertions that pass on null (caller's item 3) - none where the test exists to rule null out

The scan covered the six Phase 1 test classes and DependencyInjectionTests.cs:74. The fixtures contain no
Shouldly assertion (Grep).

- **`Record.Exception` and `Record.ExceptionAsync`:** three uses.
  - Two are this fix (:92, :595).
  - The third, SessionAppSettingsTests.cs:96, is already guarded by `ShouldNotBeNull` (:98). The chain search
    after it ends in `FirstOrDefault(...).ShouldNotBeNull(...)` (:101-106).
- **`RecordedRead.Completion`:** two uses (:408, :652), both this fix.
- **`ShouldBeAssignableTo`:** in Phase 1, only the four sites of this fix (Grep).
- **`ShouldNotBeOfType`:** only :654, which :656 now follows.
- **`ShouldBeOfType<ClaimsIdentity>`** (SessionVerdictServiceTests.cs:92; SessionTimesTests.cs:56): whatever
  it does on null, the next statement dereferences the result. That is `RemoveAll`, which calls
  `identity.FindAll`, in one and `identity.IsAuthenticated` in the other. So a null fails the test.
- **`ShouldBe` between two `string?` values that can both be null:**
  - SessionStateReaderTests.cs:53 checks that the reader returns the row's stamp, whatever it is. The in-role
    case rules out a null stamp at :39 (`ShouldNotBeNullOrEmpty`).
  - SessionVerdictServiceTests.cs:186-188 checks that the stamp did not move, and null to null did not move.
  - Neither test exists to rule null out.
- **`ShouldBeEmpty` on `state.Roles`** (SessionStateReaderTests.cs:54): this test does exist to rule out a null
  list.
  - Whether Shouldly's `ShouldBeEmpty` fails on null is UNVERIFIED. Its 4.3.0 source, or a one-line scratch
    test, settles it.
  - Even if it passes on null, a null role list for a user in no role fails
    `CheckAsync_AfterARoleIsRemovedWithoutAStampChange_ShouldBeRolesChanged`:
    - `Classify` calls `HashSet<T>.SetEquals(state.Roles)` (SessionVerdictService.cs:230), which throws
      `ArgumentNullException` on null (Learn);
    - that call is outside the `try`, so `CheckAsync` throws at :190.
  - `SessionUserState.Roles` is non-nullable (SessionUserState.cs:7). A null there needs `null!` to build under
    `-warnaserror`.
  - No change needed.
- **`ShouldBeEmpty` on other collections** (`LogsFor`, `ServiceLogs`, `WithEventId(...).Where(...)`,
  `ChangeTracker.Entries()`): each is non-null by construction.
- **`ShouldBeSameAs`** (:73-75, :622): the expected value is non-null, so a null actual fails. That Shouldly
  compares references here is UNVERIFIED.
- **`ShouldNotContain`** (:720-721): the test rules out the email.
  - A null message or a null exception carries no email.
  - :721 maps a null exception to an empty string on purpose.
- Everything else asserts on value types: `bool`, enums, `int`, `TimeSpan` and `DateTimeOffset`.
- For a place outside Phase 1, see O3.

### F7 - The mutation proofs of this fix: what each must show

Each runs on committed f20b8c1, and its log goes under `TestResults/feat-pr7-session-security/mutations/`.

- **The M3 re-run.**
  - Mutation: SessionVerdictService.cs:151 hands the reader `cancellationToken`, as in M3.txt:14-15.
  - Filter: SessionVerdictServiceTests. Exactly three of the 26 must be red:
    - `CheckAsync_ShouldHandTheStoreATokenThatIsCancelledAtTheDeadline`, red at :461 (`read.Token.CanBeCanceled`).
      This is the plan's named red (plan:2430), as in S1.
    - `CheckAsync_WhenTheStoreHonoursTheDeadlineToken_ShouldReturnDeadlineExceeded`, red with a
      `TimeoutException` at :408 after the 10 s bound, as in S1.
    - `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope`, red at :656:
      `outcome` should not be null, with "The abandoned read should have ended on its token ...". This is the
      new red.
  - The abandoned-read case must fail at :656, not at :645, :647, :654 or :658.
    - That :645 and :647 pass shows the check returned and the read was abandoned.
    - That :654 passes on null confirms F5's reading.
  - The other 23 must be green.
- **New mutation A: the reader ignores its token.**
  - Mutation: SessionStateReader.cs:40 `.FirstOrDefaultAsync(ct)` -> `.FirstOrDefaultAsync(CancellationToken.None)`.
    - Use the explicit `None`, which Learn says does not violate CA2016.
    - Whether `latest-recommended` raises CA2016 for an omitted token is UNVERIFIED.
  - Filters: SessionStateReaderTests and SessionVerdictServiceTests. Exactly two must be red:
    - `ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException` at SessionStateReaderTests.cs:92;
    - the abandoned-read case at SessionVerdictServiceTests.cs:656.
  - The other 4 reader tests and 25 verdict tests must stay green. The other real reads that get a cancelled
    token are `finally` releases, and no assertion reads their outcome.
- **New mutation B: the check swallows the caller's cancellation.**
  - Mutation: replace SessionVerdictService.cs:165-174 with
    `if (cancellationToken.IsCancellationRequested) { return new SessionCheck(SessionVerdict.StoreFailed, validatedAt, applyBefore); }`.
    It must neither throw nor log.
  - Exactly one of the 26 must be red: `CheckAsync_WhenTheCallersTokenIsCancelled_ShouldThrowOperationCanceledException`
    at :595.
  - A variant that logs proves nothing about :595, because it fails at :598 with or without this fix. Deleting
    clause (1) is such a variant: the case falls through to 3002 and 3003.
- **The same mutation on acead7b.** By reading, either new mutation would leave its test green there; that is
  the gap this fix closes. Running it there is optional. S1's M3 log already shows the gap for M3.
- **No mutation reaches :409** (F3).
  - That call has the same `ShouldNotBeNull` overload and argument type as :656. So the M3 re-run's red at :656
    also shows that this call fails on null.
  - No src or fixture mutation is needed for it. A fixture mutation would race the check's own cancellation.

### Observations (no change required)

- **O1 - The tester's run at f20b8c1 settles the runtime fact under :92 and :656.**
  - At acead7b both tests passed. So each outcome was null or an OCE, since a non-null non-OCE would have failed
    `ShouldBeAssignableTo`. f20b8c1 now rules out null.
  - If either test is red on unmutated code, EF Core and SqlClient completed a query whose token was cancelled
    before the call.
  - The plan leaves the store's handling of the token UNVERIFIED, and says nothing in the design depends on it
    (C6, plan:855-867). These two tests do depend on it, for the simpler case of a token cancelled before the
    call.
  - A red there goes to the planner. The fix is not a weaker assertion.
- **O2 - The plan's mutation table does not record this fix.**
  - plan:2430 names only the token test for M3, and the two new mutations have no row.
  - The plan is unchanged, so none of them binds as a plan row. Whether they get one is the planner's and the
    human's call.
  - "Observed" for M1-M6 still reads `pending` at plan:2428-2433, although S1's logs exist.
- **O3 - Outside Phase 1: tests/Envanex.Domain.Tests/Common/AggregateRootTests.cs:50-51.**
  - `DomainEvents.ShouldBeAssignableTo<IReadOnlyCollection<IDomainEvent>>()` and
    `(DomainEvents as List<IDomainEvent>).ShouldBeNull()` both pass if `DomainEvents` is null, under the
    advisor's reading.
  - The neighbouring cases call `ShouldBeEmpty()` on the same property (:42, :59). That covers a null if
    `ShouldBeEmpty` fails on null, which is UNVERIFIED (F6).
  - This predates the branch, and it is not in this review's scope.
- **O4 - Until f20b8c1, the db review's "SessionStateReaderTests.cs:79-93 covers a token that is already
  cancelled" could not catch a dropped token** (F2). The db verdict did not rest on that line.

### UNVERIFIED claims and what settles each

- f20b8c1's diff is exactly F1's four hunks: `git diff 260cb61 f20b8c1 -- src tests`. The expected `--stat` is
  2 files, 8 insertions, 1 deletion.
- The working tree I read is f20b8c1: `git rev-parse HEAD` and `git status --short`.
- The plan blob is da84b6a: `git rev-parse f20b8c1:thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md`.
- `ShouldNotBeNull` fails on null: the M3 re-run (:656), mutation A (:92) and mutation B (:595).
- `Record.ExceptionAsync` returns null when nothing is thrown: mutation A or B.
- `ShouldNotBeOfType<T>` passes on null: the M3 re-run failing at :656 rather than at :654.
- EF Core 10 and SqlClient 6.1.6 throw an OCE for a token cancelled before the call, so :92 and :656 are green on
  unmutated code: the tester's run at f20b8c1.
- `ShouldBeEmpty` fails on null, and `ShouldBeSameAs` compares references: Shouldly 4.3.0's source, or a scratch
  test.
- The build and format checks pass at f20b8c1: `dotnet build -warnaserror` and
  `dotnet format --verify-no-changes`, in the tester's gate.
  - The new call shapes already occur in code that built at acead7b: SessionStateReaderTests.cs:38, :52 and :75,
    and SessionAppSettingsTests.cs:98.
- CA2016's level under `latest-recommended`: a scratch build with the token omitted.

## Required changes

None. The four assertions are correct as written. O1-O4 need no change in this phase.
