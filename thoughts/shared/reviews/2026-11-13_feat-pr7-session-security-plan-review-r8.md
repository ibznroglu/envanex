Verdict: APPROVED
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1-5
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..d46ef0ea219564bd74ae0d312326c2245d871cdc
Head: d46ef0ea219564bd74ae0d312326c2245d871cdc

## Findings

`plan:N` is line N of the plan at `d46ef0e`.

### What I read and what I could not do

I read:
- the whole plan and the seventh re-review;
- these source files, at the lines the plan cites:
  - RevalidatingIdentityAuthenticationStateProvider.cs (:16-18, :55-80);
  - Envanex.Web.csproj (:4);
  - SecurityStampRevalidationTests.cs (:57);
  - Program.cs (:53-56, :152, :171, :186, :193);
  - EnvanexWebApplicationFactory.cs (:43, :63, :73-82);
- these test and build files:
  - Envanex.IntegrationTests.csproj and Directory.Packages.props (:31, :45-47);
  - DatabaseCollection.cs. There is one collection definition, no `CollectionBehavior` attribute and no runner configuration in the test project;
  - `.claude/skills/mutate/SKILL.md`;
- the files that Phases 1 to 4 modify. All exist where the plan says;
- three Learn pages:
  - `Lock.Enter`;
  - `TaskCreationOptions`;
  - SqlClient's "Asynchronous programming" (https://learn.microsoft.com/sql/connect/ado-net/asynchronous-programming).

I have no shell, so I built, ran and diffed nothing. I took the advisor's hunk map as given and read every section it names. The 11 hunks are:
1. row 10 (plan:91);
2. the r6 R1 row together with the new r7 section (plan:242-256);
3. the run-await rule (plan:1011-1019);
4. B11's check list (plan:1528-1537);
5. "Unreached or argued" (plan:1595-1597);
6. the anonymous-state case (plan:1617-1620);
7. the new holder case (plan:1684-1705);
8. the evidence standard's list (plan:1745-1746);
9. the sign-out setup (plan:1771-1774);
10. change 10 (plan:1784-1785);
11. M31 (plan:2318).

H1 to H16 bind. Any claim of mine that no Learn page or advisor record settles is marked UNVERIFIED, with what would settle it.

### Required

None.

### Observations (no change required)

**O1. The O3 rewording marks the thread UNVERIFIED, but three sentences still state thread or completion facts.**
plan:1011-1014, :950-951.

- **What is now marked.** As r7 asked, the plan marks which thread runs a run's continuation as UNVERIFIED, with what settles it (plan:1014-1016, :1773). It also marks the single-worker consequence (plan:1017-1019).
- **What is still stated as fact.**
  - "which never runs inside the test's own call, since the reader control releases reads through `RunContinuationsAsynchronously` and the real store's I/O is asynchronous" (plan:1011-1013).
    - Learn settles the first premise. `TaskCreationOptions.RunContinuationsAsynchronously`: "Forces continuations added to the current task to be executed asynchronously."
    - Nothing the plan cites settles the second premise, for a read in Pass mode such as `Provider_ForAValidUser_...`'s.
    - Learn's SqlClient page even says that some SqlClient async calls "usually complete without waiting" when the row is already buffered.
    - Whether `ExecuteReaderAsync` ever completes inside the call that started it is UNVERIFIED. Reading Microsoft.Data.SqlClient's `ExecuteReaderAsync` at the pinned version would settle it.
  - "so this step can run on another thread after the disposal" (plan:1013-1014). It is stated as a consequence, and the very next sentence marks "on another thread" as UNVERIFIED.
  - "so a release never runs the code under test on the test thread" (plan:950-951). This is the older form of the same thread claim. In an async test, "the test thread" is not one thread.
- **Why no change is required.**
  - The conclusions need only two things:
    - that the step can run after the disposal;
    - that a release call does not run the code under test inline, which Learn settles.
  - r7 treated "on a pool thread" the same way.
- **Exact wording, if the planner wants it.**
  - At plan:1011-1014: "need not run inside the test's own call ... so this step can run after the disposal".
  - At plan:951: "never runs the code under test inside the release call".

**O2. "The case fails every time such a discard stores" (plan:1698-1699) is exact for any stored value except run B's task.**

- The final read compares `CurrentRun` by reference with the task the holder recorded, and asserts that it has not completed. So it fails if a superseded discard stores any of these:
  - a completed task (M31);
  - run A's own task;
  - null.
- A discard that stored run B's task itself would be invisible to the case. Such a store would also leave `CurrentRun` where the store rule puts it, so nothing that the comment's invariant (plan:1313-1316) protects would be lost.

**O3. B11 says the no-run store is checked "for B2's no-run branches" (plan:1530-1531). The case observes one of the four.**

- `Provider_ForAnAnonymousState_ShouldPublishItAndStartNoRun` (plan:1617-1620) observes the unauthenticated branch. Its own text says "one of B2's no-run branches", and so does the r7 section (plan:249-250).
- The stores of three branches are not observed:
  - the pending branch. Its case reads `CurrentRun` on a fresh provider (plan:1731-1732), where the initial value cannot tell a store from no store;
  - the faulted-or-cancelled branch;
  - the local-check branch.
- B11's order describes one after-lock store shared by every branch (plan:1493-1495), and with that design one branch is enough.
- The R1 row's "B2's no-run branches are observed" (plan:242) has the same width.
- "For one of B2's no-run branches" would match the case.

**O4. M12's row does not list the new case, though the plan says M12 fails it.**

- M12's row (plan:2306) names only the late-invalid case.
- The S1 row (plan:256) and the new case (plan:1704) say that M12 fails the new case too. That is right: without the compare, run A signs out and 3204 is never written.
- An "Expected red" cell that lists a subset is not wrong, and the advisor's map adds only M31. Adding the new case to M12's row would make the table match the text.

### Item 1. "Review response, re-review r7" (plan:244-256)

| # | Pointed text exists | Taken or resolved as the section says | What remains |
|---|---|---|---|
| S1 | Yes:<br>• the new case, plan:1684-1705;<br>• the evidence standard's list, :1745-1746;<br>• B11's check list, :1528-1537;<br>• the code-review list, :1595-1597;<br>• M31, :2318;<br>• row 10, :91;<br>• the r6 R1 row's tests and reason, :242 | Yes. It is r7's first option, item by item:<br>• the holder enters before read A is released (:1688);<br>• the set follows 3003, on the test's signal (:1689-1692);<br>• the holder records `CurrentRun` and then releases (:1694-1695);<br>• the final read follows 3204, run A's task and the holder's `Completion` (:1695-1698);<br>• no `...Under` trigger is armed (:1685-1686).<br>The case is listed in B11 and removed from the code-review list, and the R1 row's reason is corrected. The late-invalid case keeps its J1 role (:1702-1703). The optional mutation row is added as M31 | O2 and O4 above, wording only |
| O1 | Yes, plan:1784 | Taken: "the same task, which has not completed" | — |
| O2 | Yes, plan:1617-1620 | Taken, as r7 suggested: an authenticated set and its captured run, then an anonymous set; `CurrentRun` is "a completed task and not the captured one" | O3 above, wording only |
| O3 | Yes, plan:1011-1019 and :1771-1774 | Taken. "Pool thread" is gone: a search finds it nowhere as a claim; plan:1434's "on the thread pool" is a design instruction. The thread is marked UNVERIFIED, with what settles it | O1 above: the sentences around the mark |

The section states no new human decision and adds one mutation row. The table bears both out.

### Item 2. H1 to H16

No sentence goes against a decision, and none goes beyond one.

- **H2.** The new case adds no seam. It uses only what the plan already has: `FindLock`, `StartThread`, `CurrentRun`, the reader control and the log sink. `CurrentRun` stays the one test-facing member (plan:831-832, :1538-1544).
- **H15.**
  - B4's superseded branch now has a second observed test, and the list of argued items shrinks.
  - A superseded `Valid` reaching B4 stays unreached, with its reason unchanged (plan:1579-1583). The holder technique does not change that reason: C9 still gives no observable that a `Valid` check has returned.
- **H11.** The anonymous case uses B2's unauthenticated branch as B2 states it (plan:1366).
- **H1, H9.** See Item 3.
- **H3 to H8, H10, H12 to H14, H16.** Not touched.

### Item 3. Bounds

No sentence loosens `RevalidationInterval + ValidationDeadline` or the absolute lifetime, and none adds a tolerance.

- A search for tolerance, slack, grace, leeway, approximate, margin and skew finds r7's matches, shifted:
  - prohibitions, at plan:83, :286, :305, :386, :414 and :2370-2371;
  - the existing `ClockSkew` fact, at :404.
- r8 adds no match.
- The new case never advances the clock, and no r8 edit moves an instant.

### Item 4. The store rule's checks

**Does the new case fail every time a superseded discard stores into `CurrentRun`?** Yes, for every store of a task other than run B's (O2).

The order:
1. The holder holds the provider's lock from before read A's release until after its own read (plan:1688-1695).
2. Run A's discard needs B4's lock, so it begins only after the holder releases it.
3. The holder's set runs its after-lock steps on the holder thread, under the holder's outer hold. Its store, and the holder's read, therefore come before any step of run A's discard.
4. A store by that discard lands after the holder's store and before run A's task completes.
5. The test awaits run A's task before its final read (plan:1696-1697), and no other write happens after the holder releases. So the final read sees that store, and the reference check fails.

The order rests on the lock alone, never on elapsed time. The 10 s bounds only turn a hang into a failure.

M31 (plan:2318) is one store added to the discard path. Its red is the case's own reference assertion, not a timeout, so it counts under mutate SKILL.md:33.

**Does the case meet the evidence standard, B11's read rule and the run-await rule, without a seam?** Yes.

- **Evidence standard.**
  - The lock comes from `FindLock`, and the holder runs on `StartThread`.
  - The holder's `Completion` is awaited (J5). The absence and state assertions come only after run A's task (J2). The holder is released in `finally` (plan:1767-1768).
  - No subscriber is attached, so the subscriber bullet does not apply.
  - No `...Under` action is armed, which is correct. Both the set's in-lock read and run B's first read are made on the holder thread under its hold. Run B starts inline to its first await (plan:1494; Learn, "async (C# reference)", as r7 found), and the holder still holds the outer lock then.
  - Run A is neither on a dedicated thread nor shown blocked at the lock. That matches the disposal-discard case, and nothing rests on it: after 3003, run A consults no token (C11, B4), and wherever it is when the holder sets, it reaches B4's compare only after the release.
- **B11's read rule.**
  - The holder's read takes the first way: on the setting thread, right after the set, while no other write can run its after-lock steps.
  - The plan's examples of first-way reads (plan:1513-1518) are test-thread reads and the two reads made while another write is in progress. The holder's read is a `TestThread` read with no other write possible, so it falls under the first way's general condition (plan:1512-1513) rather than one of those examples.
  - The final read takes the second way.
  - "The one such set" (plan:1522-1526) stays true: after the holder's store, only run A's discard can follow, and it stores nothing.
- **Run-await rule.** The test thread captures run A right after the overdue set. The holder captures run B right after its own set (plan:1694-1695). Both runs are awaited after the scope's disposal: the disposal cancels run B's source, and run A has already ended by its discard.

**Is every part of the store rule checked by a test that would fail if that part broke?** Yes, with O3's wording note.

| Part | Where the plan checks it | Fails if broken |
|---|---|---|
| A set stores its run's task | Change 10's later set (plan:1781-1785) | Yes. A store of nothing, or of a completed task, fails "has not completed" (r7 O1, taken) |
| ... before it delivers | Change 10: the subscriber's read equals the test's | Yes. A store after the delivery shows the subscriber the earlier completed task |
| A set that starts no run stores a completed task: B2's no-run branches | `Provider_ForAnAnonymousState_...` (plan:1617-1620) | Yes, for the unauthenticated branch: "not the captured one" catches no store, and "a completed task" catches a pending one. The other three branches: O3 |
| ... a set after `Dispose` | `Provider_AfterDispose_...` (plan:1725-1728) | Yes |
| A run's sign-out write stores a completed task | Change 10's first read (plan:1779-1781) | Yes: "not run A's task" |
| ... before it delivers | The nested-set case (plan:1786-1793) | Yes |
| `Dispose`, and a discard for a disposed provider, store nothing | The disposal-discard case (plan:1715-1717) | Yes |
| A superseded discard stores nothing | The new case | Yes (above) |
| An applied `Valid` stores nothing | `Provider_ForAValidUser_...` (plan:1626-1628) | Yes |

"No part of B11's store rule ... is left to code review" (plan:1595-1597) holds. The after-lock order as a whole stays a code-review item (plan:1588-1589), and the store's place before the delivery is tested.

### Item 5. Claims stated as fact without a record, a Learn page or UNVERIFIED

- **Settled by Learn.**
  - Lock re-entry (plan:1692, :256). `Lock.Enter`: "If the lock is already held by the current thread, the lock is entered again."
  - Asynchronous continuations on release (plan:950, :1013, :1772). `TaskCreationOptions`, quoted in O1.
  - "It runs inline to its first await" (plan:1494), as r7 found.
- **Marked UNVERIFIED in r8.** The continuation's thread (plan:1014-1016, :1773) and the single-worker consequence (plan:1017-1019).
- **Stated as fact and not settled.** The three statements in O1. The plan's conclusions do not rest on them.
- **My own claims, UNVERIFIED.**
  - That the new case behaves as Item 4 traces it. Its first run settles that.
  - That xUnit 2.9.3's parallel algorithm decides whether a synchronization context with dedicated workers is installed. Reading `XunitTestAssemblyRunner` at 2.9.3 settles that.
  - Whether SqlClient's `ExecuteReaderAsync` can complete synchronously. Reading its source at the pinned version settles that.

## Required changes

None. O1 to O4 each give a one-line fix, in case the planner revises the plan for another reason.
