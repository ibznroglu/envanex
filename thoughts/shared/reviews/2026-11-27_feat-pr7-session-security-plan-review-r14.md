Verdict: APPROVED
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..b33c09d001444d631733787afb535ad8d7288c84
Head: b33c09d001444d631733787afb535ad8d7288c84

## Findings

### How this re-review was done

- `plan:N` is line N of the plan at b33c09d. Per the caller's `git rev-parse`, the plan blob there is 7bbf552,
  and the caller says the tree is clean.
- **The plan, as read:**
  - the caller's raw diff 28bd400..HEAD;
  - lines :1-700, :860-1059, :1120-1553, :1539-1982, :2141-2165 and :2498-2674;
  - Grep for the two new test names and the two cap tests' names, for every arming of a clock trigger, for
    "armed only", "behaviour 4" and "application-time", and for any text that calls the deadline label untested
    or unreached.
- **Records:**
  - r13 in full;
  - the phase 1 db-review :270-339, which covers DBR-1 to DBR-3;
  - `Directory.Packages.props` in full;
  - `.claude/skills/mutate/SKILL.md`;
  - `docs/roadmap.md:173-175`.
- **Code, read only where a claim depends on it:**
  - `src/Envanex.Web/Authentication/SessionVerdictService.cs:85-269`;
  - `tests/Envanex.IntegrationTests/Fixtures/SessionTimeProvider.cs` in full;
  - `tests/Envanex.IntegrationTests/Fixtures/SessionReaderControl.cs:130-329`.
- **Learn:** SET TRANSACTION ISOLATION LEVEL (Transact-SQL), fetched in full, for its READ COMMITTED text with
  `READ_COMMITTED_SNAPSHOT` OFF and ON.
- **No shell.**
  - I built, ran and queried nothing.
  - The hashes, blobs and diff are the caller's output, taken as given.
  - Every runtime claim below is marked UNVERIFIED and names what settles it.

### 1. r13's required changes

**F1 - met.** r13 asked for three things (r13:355-368):
- H18's exception placed at the moment the read observes the rows that the revocation changed, in the Lemma, the
  Cookie and Circuit bullets and the "What changes" bullet;
- one sentence of reason;
- H18 left as recorded.

The revision does all three:
- **The Lemma (plan:627-630).**
  - The exception now reads "unless that revocation was undone before the read observed the rows it changed
    (H18)".
  - The proof's premise is now "a read that observes those rows at or after R's commit, while R is still in
    the store".
  - The claim and the proof use the same moment.
  - The proof still goes through. Suppose a read did not see R, and R was not undone before the read observed
    R's rows. Then the read observed them before R's commit. So R's commit is later than that moment, which is
    at or after `t_c`, and `t_c >= ⌊t_c⌋ = V`.
- **r13's counterexample (r13:60-67) is now outside every claim.**
  - The seek observes the re-added row, so R was undone before the read observed the rows it changed.
  - The Lemma no longer claims `V ≤ R` for that read.
  - The Cookie bullet's condition (plan:635-636) fails for that request.
  - The Circuit bullet's "Unless R is undone before that read observes the rows R changed" (plan:641-642)
    excludes it.
- **The reason sentence (plan:630-634) matches Learn and DBR-2 clause by clause.**
  - Learn, with `READ_COMMITTED_SNAPSHOT` OFF: "The shared locks also block the statement from reading rows
    modified by other transactions until the other transaction is completed", and "Row locks are released
    before the next row is processed".
  - Learn, with it ON: the engine presents "each statement with a transactionally consistent snapshot of the
    data as it existed at the start of the statement".
  - DBR-2 (db-review:308-309): one statement "can read the stamp before a concurrent change commits and read
    the role rows after it".
  - With RCSI on, the observation moment is the statement's start, so the exception reduces to an undo
    committed before the statement starts. The Lemma holds under both settings.
  - The sentence says "can be", so it claims only a possibility.
- **The F1 row's "holds either way" (plan:452) is right.**
  - The row keeps one point UNVERIFIED: whether this statement's role-row seek waits on an uncommitted INSERT.
    r13's two-session run settles it.
  - If the seek did not wait, the read would observe the rows before the undo committed. R would still be in
    the store at that moment, so the read would see R.
- **The other two parts.**
  - The first "What changes" bullet (plan:408-412) states the same moment.
  - H18's text (plan:375-387) is untouched; the diff changes none of plan:375-404.
- The F1 row's Disposition, Where and Tests cells match the plan. On its Reason cell, see O1.

**F2 - met.** r13 asked for three things (r13:370-376):
- qualify both of row :175's statements, with a pointer to ADR 0009;
- update the preamble;
- leave row :174 unchanged.

The revision does all three:
- **Row :175 (plan:2540) is qualified on both paths.**
  - The cookie sentence now covers a change "that is still in the store when the check reads it" and adds
    "ADR 0009 states the bound exactly".
  - The circuit sentence now reads "within the same bound for such a change", which takes over the cookie
    sentence's qualifier.
- **"when the check reads it" names the moment the read observes the change.** That is F1's moment, not the
  start of the read.
- **The gate sentence is unchanged.**
  - "**Must be closed before the first public deploy.**" stays verbatim (docs/roadmap.md:175; Non-goals,
    plan:495-497).
  - So does the Closes-in cell.
  - Row :174 (plan:2534) is unchanged.
  - No gate is loosened: the qualifier restates H18's rule, and the bound is unchanged.
- **Phase 5's Grep checks (plan:2581-2588) read none of the added words.** The counts stay as they were:
  `Must be closed before the first public deploy\.` 2, and `blocker on the deploy` 3.
- **The pointer to ADR 0009 is a forward reference of the kind the row already makes.**
  - At Phase 5, ADR 0009 holds only its title (plan:2561-2563).
  - The human writes it with "decision 4's bound with its exact wording (section Session bound)"
    (plan:590-592), before the PR-end sequence.
  - The same row already cites ADR 0009 for the lockout decision.
- **The preamble and "What changes" disclose the change.**
  - The preamble (plan:369-371) and "What changes" (plan:414-415) both say so.
  - Phase 5's Files list still names the same two paths, so "No phase's Files list ... change" stays true,
    with the changed row text disclosed beside it.

### 2. r13's observations: the account in the section "Review response, re-review r13"

- **The five taken (plan:430-435).** Each is where the section says:
  - O1: plan:410-412 says that H17's consequence sentence states the bound, that Session bound gives it under
    H18's condition, and that H17's text stays as recorded.
  - O3: H22 (plan:441-443) and the DB review block (plan:575-577).
  - O4: plan:568-570 names `Microsoft.EntityFrameworkCore.SqlServer` and `.Design`, both pinned at 10.0.11
    (Directory.Packages.props:17-18).
  - O6: H23 (plan:444-448), with its tests at plan:1506-1525 and :1956-1969.
  - O7: plan:2612 now gives
    `CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope` in full. The
    diff shows that this is the only change in that row.
- **O2 and O8 need no change.** r13 listed every observation under "no change required". O2 and O8 suggested
  nothing, and the revision changes nothing for them.
- **O5 is not taken (plan:435-437).** This matches r13:325-329: whether H19 extends to a later
  `TimeoutException` red is a later human decision.
- **"H18 to H21 stay as recorded" (plan:429) holds.**

### 3. H22 and H23

- **H22.**
  - It is recorded once, at plan:441-443, as given.
  - It is applied in the DB review block (plan:575-577): Phase 3's db-reviewer reads the three files at their
    hashes, and Phase 3's db-review assesses the frequency change itself.
  - The DB review table's Phase 3 row (plan:528) agrees.
  - It breaks no rule. H20's version rule (plan:397-399) is not triggered, because Phase 3 changes neither the
    reader nor any package (r13 §5).
  - The block's "the DBR-1 records do not measure it" is a fact: they captured one call. It is consistent with
    H22's "H20's measurement scope stays as recorded".
- **H23.**
  - It is recorded once, at plan:444-448, as given.
  - It is applied in Phase 2 (plan:1506-1525) and Phase 3 (plan:1956-1969), one test each, each in its own
    phase's class (plan:1345, :1583).
  - Each test meets H23's terms:
    - the check returns `Valid`;
    - the clock read that would apply it is exactly `ApplyBefore`;
    - the cap has not come;
    - the outcome is a rejection or a sign-out;
    - `DeadlineExceeded` is read from 3101 or 3202.
  - Applying H23 breaks no rule the plan states (section 4). It leaves one earlier record stale (O2).

### 4. The two new tests

**`Cookie_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldRejectTheSessionWithDeadlineExceeded` (plan:1506-1525):
holds.**
- **Schedule.**
  - The sign-in is at a whole second `S` (plan:1231-1233). The request at `t0 = S + I` is due, because `t0`
    is not before `V + I` (behaviour 2, plan:1382).
  - Behaviour 1's local check passes, because `t0` is before the cap.
  - C2 gives `t_c = t0`, and C4 gives `ApplyBefore = min(t0 + δ, S + L) = t0 + δ` (plan:981).
  - C5 reads `t0`, so the deadline source is due at `t0 + δ` (plan:983-985; SessionVerdictService.cs:127,
    :134).
  - `L >= 2I + δ` implies `I + δ < L`, since `I > 0`.
  - The cookie is alive at `t0`, because the guard keeps `I <= IdleTimeout` (plan:886-887).
  - H17's arithmetic is right: `S + 15 min 15 s` against `S + 12 h`.
- **Call 1.**
  - The sign-in makes no session-state read.
  - `ResetAsync` clears the user's records before the case (plan:1132, :1170).
  - So the due request's read is the user's call 1.
- **Order.**
  - The read takes the user's mode when it arrives (SessionReaderControl.cs:222), so `SnapshotAndHold` is set
    before the request is sent. The text lists it in the same place as the at-cap case does (plan:1494-1496).
  - `WaitForCallAsync(1)` completes only after the snapshot has been read (SessionReaderControl.cs:319-321).
  - The reader is invoked only after C2's and C5's clock reads (SessionVerdictService.cs:97, :127, :151).
  - So when the test arms the trigger, behaviour 1's read and the check's reads are behind it (plan:1497; C8,
    plan:1017).
- **The read that takes the advance.**
  - `AdvanceOnNextRead` is taken by the next `GetUtcNow` through the provider, from any thread
    (SessionTimeProvider.cs:61-65, :88-93).
  - The test's own instants come from `host.Clock`, which takes no trigger (plan:1229;
    SessionTimeProvider.cs:11-12).
  - After the release, the check decides `Valid` and logs nothing (SessionVerdictService.cs:201-208). The next
    read the plan accounts for is behaviour 4's.
  - The three premises are the at-cap case's (plan:1500-1503 against :1519-1522).
  - "To exactly `t0 + δ`" means a span of `δ` (plan:1145), the same convention as "to the cap".
- **Outcome.**
  - `t0 + δ` is not before `ApplyBefore` and is before the cap, so behaviour 4 rejects with `DeadlineExceeded`
    (plan:1389-1391).
  - 3101 carries the user id and the verdict (plan:1392-1393).
  - The page request continues anonymous, so the fallback policy answers 302 to `/login` (plan:1393-1394).
- **Timer.**
  - The read's `finally` disposes both sources before the `read` task completes (SessionVerdictService.cs:257-261).
    The check continues only when `read.WaitAsync(readToken)` completes (:157).
  - So the deadline source is already disposed when the application-time read moves the clock. The committed
    code takes the plan's "not at all" branch.
  - The text covers both branches, so nothing depends on which applies.
  - Had the source fired, it would have cancelled only the deadline and linked sources (:134, :139), not the
    request's token. 3001 is written only in C7's deadline branch (:178-187).
- **Evidence.**
  - Call 1 shows the check reached the store, which excludes C4's no-read `DeadlineExceeded` (plan:981-982;
    SessionVerdictService.cs:118-122).
  - No 3001 excludes C7's deadline branch.
  - With a held valid state, a 3101 `DeadlineExceeded` then leaves only behaviour 4's refusal.
  - 3001 would be written before the check returns, so its absence is settled before 3101 exists.
- **Shared-host and request rules.**
  - The page request is rejected, and "A request that is rejected may still go to a page, because an
    anonymous state starts no run" (plan:1247-1248).
  - The clock moves by whole seconds.
  - No fixture member is new.

**`Provider_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldSignTheCircuitOutWithDeadlineExceeded`
(plan:1956-1969): holds.**
- **Schedule.**
  - The principal has `S = V = T - I`. B2's in-lock read is `T`.
  - The principal is neither past its cap `T - I + L` nor past its latest verdict moment, which is
    `LatestVerdictAt(T - I) = T + δ` (plan:1660-1663).
  - So the state is published and a run starts, anchored at `T - I` (plan:1664-1665).
  - B3: `DueAt(a) = T`, so there is no wait. The check runs with `latestVerdictAt = T + δ`, and its
    `ApplyBefore` is `min(T + δ, T - I + L) = T + δ` under `I + δ < L` (plan:1669-1673).
  - H17's arithmetic is right: `T + 15 s` against `T + 11 h 45 min`.
- **Order.**
  - The run starts after the set's lock and runs inline to its first await (plan:1787).
  - Its clock reads before B4 (B3's wait, C2, C5) are made outside the lock, so they cannot take an `...Under`
    trigger (SessionTimeProvider.cs:79-83).
  - Only B2's in-lock read could take a trigger armed before the set. Arming after the set and after call 1
    avoids it.
- **The read that takes the advance.**
  - After a check returns, the run's first clock read is the one inside the lock (plan:1789-1790).
  - Of the four kinds of critical section, only a write's reads the clock (plan:1774-1783).
  - So B4's read takes the advance: the generation is current, the provider is not disposed, and the clock
    reads `T + δ`.
  - The `Valid` therefore becomes `DeadlineExceeded`. The circuit is signed out with 3202 (plan:1680-1689,
    :1673-1675).
- **Timer.**
  - By the same code, the deadline source is disposed before the check returns.
  - Had it been alive, it would have fired inside B4's read, and so inside the provider's lock. The at-cap
    provider case's deadline already could (plan:1951-1955, where `ApplyBefore` is the cap).
  - That cancellation comes from the test clock. It is not one of the provider's own acts that B11 excludes
    (plan:1785).
  - Nothing registered on those tokens calls into the provider.
- **Evidence.**
  - Call 1 excludes C4, and no 3001 excludes C7's deadline branch.
  - A non-`Valid` store verdict would carry its own label (plan:1010-1016).
  - So a 3202 `DeadlineExceeded` leaves only B4's time refusal.
- **Run-await rule.**
  - The class rule binds the case (plan:1299-1301). The case captures `CurrentRun` right after the set
    (plan:1270-1271) and awaits it after disposing the scope.
  - Nothing can store between the set and that capture, because the run is held at its read until the release
    (B11's read rule, plan:1803-1807).

### 5. The rest of phases 1 to 5

- **The preamble (plan:369-371) is accurate.**
  - No Files path, signature or Validation command changes.
  - No mutation step is added.
  - The row text and the two tests are disclosed.
- **Validation.** Phase 2's and Phase 3's `Sessions` filters (plan:1543, :2145) run both new tests.
- **No new fixture member.**
  - `AdvanceOnNextRead`, `AdvanceOnNextReadUnder`, `SnapshotAndHold` and `WaitForCallAsync` exist in Phase 1's
    code (SessionTimeProvider.cs:105, :135; SessionReaderControl.cs:141, :161).
  - `ProviderLockProbe` is in Phase 3's Files list (plan:1578).
- **Unchanged text stays true.**
  - No text calls the deadline label untested or unreached (Grep).
  - "The three cap tests" (plan:1413, :1424) stays true: the new cookie test is not a cap test and sends no
    keep-alive.
  - The Goal (plan:481-485), B9 (plan:1742-1746) and ADR 0009's coverage list (plan:590-599) are unchanged and
    still refer to Session bound.
- **Mutation rows.** M10 (plan:2617) and M17 (plan:2624) stay correct; see O3.

### Observations (no change required)

**O1 - plan:452, F1's Reason cell, "The review's wording": accurate in substance, not to the letter. Neither
difference changes what the bullets claim.**
- **Where the bullets differ from r13.**
  - The Lemma carries r13's suggested wording verbatim (plan:627-630 against r13:359-361).
  - The Cookie bullet (plan:635-636) writes "when each due request's read observes the rows R changed" for
    r13's "when the due request's read observes it" (r13:362).
  - The Circuit bullet (plan:641-642) writes "observes the rows R changed" for "observes it" (r13:363).
- **"the rows R changed" is r13's referent made explicit.** r13's own Lemma wording speaks of "the rows it
  changed", and that is the moment the proof needs. The claim is the same.
- **"each" for "the" states the condition the proof needs.**
  - "still" and "the rows R changed" restrict "each" to due requests whose reads follow R's commit.
  - Every `Valid` that renews the cookie must leave `V ≤ R`.
  - Under H8, N requests in flight with one due cookie each read the store and each renew (plan:1402-1404). So
    one request can observe an undone R and renew while another is rejected, and "the" leaves that case
    ambiguous.
  - The conclusion is unchanged, and the condition stays within H18's per-request cookie rule (plan:379-381).
- **Optional.** The cell would be exact with a clause such as "with 'it' written as 'the rows R changed', and
  'each due request's' in the Cookie bullet". No phase text depends on the cell.

**O2 - plan:229, the Y1 row's point (b): its claim that `AdvanceOnNextRead` is "armed only by
`Cookie_WhenAValidVerdictIsAppliedAtTheCap_ShouldRejectTheSession`" is no longer true. The current rules cover
the new test.**
- **The new cookie test arms the any-thread trigger on the shared host too (plan:1510-1511).**
- **The rules that (b) relies on are stated generally:**
  - the session-host request rule's closing sentence covers any later test that "advances its clock or arms
    `AdvanceOnNextRead`" (plan:1265-1267);
  - the run-await rule closes the trigger channel for runs that a test starts (plan:1297-1299);
  - `ResetAsync` disarms first (plan:1132; SessionTimeProvider.cs:168-192), so a trigger that a case did not
    consume reaches no later case.
- **The new test meets those rules.**
  - Its own request is rejected, so it starts no run (plan:1247-1248).
  - Its text restates (b)'s premises (plan:1519-1522).
- **What is stale.**
  - (b)'s conclusion, that nothing an earlier test left behind is alive when a test arms the trigger, holds for
    both arming tests.
  - What is stale is the exclusivity claim, and the same row's "a host of its own for the arming test", in the
    singular.
- **The plan treats such records both ways.**
  - Rows 2, 10, 12, 21 and G7 carry "since rN" notes for later changes.
  - plan:289-290 keeps earlier rows "as they were written" for H17's recomputed values.
- **Optional.** A note in the next plan revision would keep the row true, for example "since r13 (H23), also
  armed by `Cookie_WhenAValidVerdictIsAppliedAtTheDeadline_ShouldRejectTheSessionWithDeadlineExceeded`, on the
  same host under the same rules".

**O3 - mutations.**
- **M10 and M17 also break the new tests.**
  - Under M10 ("Remove the clock re-check after the verdict"), the new cookie test is red as well.
  - Under M17 ("Remove B4's in-lock time check"), the new provider test is red as well.
- **The rows stay correct.**
  - Their Expected red cells name the bound test, not an exhaustive list. SKILL.md defines no such list, and
    M2, M4 and M6 record extra reds under Observed (plan:2606-2610).
  - H21's Observed cells will list the extra reds.
- **The label mutation is unbound.**
  - The mutation r13 O6 named, "always label the refusal `LifetimeExceeded`", would now make both new tests
    red, because 3101 and 3202 would carry `LifetimeExceeded`.
  - No row binds it, H23 does not ask for one, and the plan has no rule that every test is bound to a
    mutation.
- **Optional.** One row in S2 and one in S3 would make "the label is tested" a mutation-backed claim. That is
  the planner's call.

**O4 - plan:1522-1525, "after the release, the validator's read would still see `t0 + δ`": the clause skips
part of the window, but the conclusion holds.**
- Between the release and the read's `finally`, the deadline timer is still registered
  (SessionVerdictService.cs:257-261).
- An unexpected reader that took the advance in that window would fire it. `read.WaitAsync(readToken)` would
  end cancelled (:157), and C7 would log 3001 (:178-187).
- The case would then fail rather than pass, so "could not make the case pass without the branch under test"
  still holds.
- The at-cap case uses the same wording (plan:1503-1505), which r6 O2 accepted.

**O5 - plan:1961, "call 1 for the case's own user".**
- It works on either reading: the class's user, or one of the case's own.
- The shared-host rules give users per class (plan:1225-1226), and `ResetAsync` clears every user's records
  before each case (plan:1132, :1170).
- So call 1 is the case's first read either way.

### UNVERIFIED claims and what settles each

- **That this statement's role-row seek waits on an uncommitted INSERT and then returns the row (the F1 row).**
  r13's two-session run settles it, on the Testcontainers SQL Server 2022 with `READ_COMMITTED_SNAPSHOT` OFF.
  Neither the Lemma nor the bullets depend on the outcome.
- **The resolved `Microsoft.EntityFrameworkCore` version.** It resolves transitively; plan:568-570 claims only
  the pin. `dotnet list tests/Envanex.IntegrationTests package --include-transitive` settles it.
- **That both new tests pass on their phase's code:** Phase 2's and Phase 3's Validation runs.
- **That M10 and M17 also make them red:** the S2 and S3 mutation logs.
- **That no framework service reads the host's `TimeProvider` through `GetUtcNow` in the cookie test's
  window.** This stays argued, not tested. The case's "Any other reader" sentence shows such a reader cannot
  make the case pass (O4).
- **The hashes, blobs and diff:** the caller's command output, taken as given.

This verdict is on the plan's text. It approves no deploy, and no finding loosens #16 or any other deploy
gate.

## Required changes

None.
