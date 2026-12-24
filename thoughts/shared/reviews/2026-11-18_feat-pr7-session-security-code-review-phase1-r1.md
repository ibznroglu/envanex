Verdict: APPROVED
Reviewer: code-reviewer
Scope: thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md phase 1
Range: 503cd552d49056449f075a4ccda35f5adf807cce..260cb61023a37ac7cd9c43497e8ac3f3521fb3ad
Head: 260cb61023a37ac7cd9c43497e8ac3f3521fb3ad

## Findings

### How this re-review was done

- This is re-review r1 of `2026-11-17_feat-pr7-session-security-code-review-phase1.md`, called "the earlier
  review" below. It returned NEEDS_REVISION on 9498132 with one required change, R1.
  - "earlier F1", "earlier O1" and so on are that file's numbers.
  - The new observation continues them as O9.
- `plan:N` is line N of the plan as read from the working tree. The caller gives its blob as da84b6a,
  unchanged since the earlier review.
- Read with the Read tool:
  - in full: the earlier review, CookieSignInService.cs and SessionVerdictService.cs;
  - in full, for the ways `PrincipalUnreadable` arises: SessionTimes.cs, SessionPrincipal.cs and
    SessionVerdict.cs;
  - in part: SessionVerdictServiceTests.cs:104-141 and :272-309 (Grep context), and plan:467-532,
    :640-709, :800-844, :1230-1245 and :1500-1513.
- Grep:
  - `PrincipalUnreadable` in src;
  - the service's callers (`CheckAsync(`, `CheckLocally(`, `DueAt(`, `LatestVerdictAt(`) in src;
  - `RevalidationInterval|IdleTimeout|DueAt|LatestVerdictAt|interval` in src/Envanex.Web/Authentication;
  - the old and the new wordings across the repository, with bin and obj excluded.
- No Learn page: nothing in this turn depends on a library's behaviour.
- I have no shell and did not see the diff of 260cb61.
  - I reconstruct it from the earlier review's quotes and line numbers and from the current text.
  - Every claim about what git holds, or about build and format outcomes, is UNVERIFIED and names what
    settles it.
  - I read the working tree. The session's opening git status, a snapshot, showed it clean at 260cb61.
- H1 to H17 bind as the plan records them. A comment cannot loosen `I + δ`, the absolute lifetime or G = 0.
- Outside the two changed comments I rely on the earlier review, since nothing else changed (the advisor's
  check; see "Scope"). Earlier O2 to O8 stand as recorded and are not repeated.

### Summary

- R1 is resolved. The comment no longer credits SessionVerdictService with the interval, and each of its
  clauses is true of the code.
- O1 was taken. The new comment is true of every way `PrincipalUnreadable` arises.
- Within the two files, every line the earlier review cites still lands where it should, offset only by the
  one line the R1 comment gained.
- No required change. One new observation, O9, needs no change.

### R1 - CookieSignInService.cs:88-92 - resolved

- Before, per earlier F1 (:88-91): "... and the session times against the interval and the absolute
  lifetime."
- Now (:89-92): "SessionVerdictService is the comparer: it checks the stamp and the role set against the
  store, and the session times against the clock and the absolute lifetime; when a session is due for that
  check is its caller's decision."
  - This is R1's suggested wording, word for word.
- The interval is gone:
  - In src/Envanex.Web/Authentication, Grep for `RevalidationInterval|IdleTimeout|DueAt|LatestVerdictAt|interval`
    matches no line of either file.
  - Across the repository, "against the interval" survives only in the earlier review.
- Each clause checked against the code:
  - "the stamp and the role set against the store": true.
    - `Classify` compares the stamp ordinally (SessionVerdictService.cs:222) and the role set in both
      directions (:228-230) with what `ISessionStateReader` returned (:253-255).
    - The existence check (:216-219) is not listed, but the class summary (:9-13) states it, so nothing is
      implied away.
  - "the session times against the clock": true.
    - `CheckLocally` compares `StartedAt` and `ValidatedAt` with `now` (:65-66).
    - `CheckAsync` passes its own clock read, the check's start (:97, :100). Phase 2's validator passes a
      read of its own (plan:1239).
  - "and the absolute lifetime": true. `EndsAt` is `StartedAt + AbsoluteLifetime` (SessionTimes.cs:78-83).
    It decides `LifetimeExceeded` (:71) and caps `ApplyBefore` (:108-111).
  - "when a session is due for that check is its caller's decision": true.
    - The service reads `ValidationDeadline` (:109) and, through `EndsAt`, `AbsoluteLifetime`. It reads
      neither `RevalidationInterval` nor `IdleTimeout`, and it checks whenever it is called.
    - The plan puts due-ness in the callers: Phase 2's validator (plan:1240-1241) and Phase 3's run
      (plan:1507-1510).
    - Nothing in src calls the service yet. Grep finds `CheckAsync(` and `CheckLocally(` only inside the
      service, and `DueAt(` and `LatestVerdictAt(` only at their definitions (SessionTimes.cs:89, :100).
    - So the clause points at the Phase 2 and Phase 3 callers, as earlier O2's sentence (:78-79) points at
      Phase 2's check. Unlike that sentence, it is already true, because it states what the service does not
      do.
- It still meets the plan: the comment names the session claims and SessionVerdictService as the comparer
  (plan:669-670; :89-90).
- It agrees with the H13 comment above it (:73-79, unchanged). That comment has the session check reject such
  a cookie "at its first due request"; the new clause says who decides when that is.
- Line references: the earlier review's references into CookieSignInService.cs after :91 are one higher now.
  - The claims factory is at :93 (was :92).
  - The session times are applied at :96-97 (was :95-96).
  - `SignInAsync` is at :99 (was :98).
  - Nothing up to :87 moved.

### O1 - SessionVerdictService.cs:104 - taken; true of every way the verdict arises

- Before, per earlier O1: "No session times, so no cap and no deadline".
  - The earlier review quotes only that head, so whether the line's tail changed is UNVERIFIED.
  - That does not matter: I judge the current line whole.
- Now: "No readable session, so no cap and no deadline: there is no window to apply anything in." This is O1's
  wording.
- `CheckLocally` is the only source of the verdict. Grep finds one `return SessionVerdict.PrincipalUnreadable`
  in src (:68), and :102 is its only test in `CheckAsync`. It arises in six ways:
  - (a) not authenticated, or no identity (SessionPrincipal.cs:31);
  - (b) no user id claim that parses as a `Guid` (:32);
  - (c) no security-stamp claim (:33);
  - (d) `SessionTimes.TryRead` is false (:34): a session-time claim is missing, repeated, not `Integer64`,
    unparsable or out of range, or `ValidatedAt` precedes `StartedAt` (SessionTimes.cs:33-35, :113-140);
  - (e) `ValidatedAt` is later than the check's start (SessionVerdictService.cs:66);
  - (f) `StartedAt` is later than the check's start (:65). This one never arises alone; see O9.
- "No readable session" holds on every route:
  - (a)-(d): `TryRead` is false and `session` stays default (SessionPrincipal.cs:29). Nothing was read.
  - (e)-(f): `TryRead` succeeded, but the file defines such a session as unreadable. :62-63 reads: "A session
    time later than now is no session this host issued: unreadable, not merely early." So do the plan
    (plan:479; C3 at plan:837-838) and the verdict's own name.
  - The enum's summary lists the future time as a second disjunct: "no readable session, or a session time
    later than the check" (SessionVerdict.cs:11). The two do not conflict. The enum lists the triggers;
    :62-63 and :104 speak in the verdict's terms. No change needed.
- "so no cap and no deadline" holds on every route:
  - The branch returns (:105) before the cap (:108) and the deadline (:109) are computed, and before any read,
    so there is no wait for a deadline to bound.
  - On (a)-(d) there is no `StartedAt` to derive a cap from.
  - On (e)-(f) there is one, and :62-63 gives the reason none is derived from it.
- "there is no window to apply anything in" is the same on every route, because `ApplyBefore` is the check's
  start on all of them (:105).
  - For this clause I rely on earlier F7: an applier's `now < ApplyBefore` is false from the start on.
  - `ApplyBefore` governs only a Valid (SessionVerdict.cs:35-36; plan:483-484), and this verdict is not one.

### Scope - nothing else changed (caller's item 3)

- Within the two files, by reading:
  - Every SessionVerdictService.cs line the earlier review cites (F3, F7, O3, O6) still holds the code it
    describes, at the same number.
  - In CookieSignInService.cs, the references up to :87 are unchanged and those after :91 are one higher. That
    fits one line added inside the comment.
  - The quoted texts still read as quoted: earlier O2's sentence (:78-79) and the five elements of the H13
    comment (:73-79).
  - Each changed line is a `//` comment. No statement, declaration, test or fixture changed in these files.
  - Reading cannot exclude a same-length edit elsewhere in the two files, such as one word in another
    comment.
    - `git diff 94981320 260cb61 -- src tests` settles it.
    - My reconstruction is that old :88-90 read as they do today and old :91 was the one replaced line. If so,
      `--stat` reads "2 files changed, 3 insertions(+), 2 deletions(-)". UNVERIFIED: it rests on that
      reconstruction.
- Other paths: I rely on the advisor's `git diff --name-only 94981320 260cb61 -- src tests` and on the earlier
  review. Not my check.
  - Glob's modification-time ordering is consistent with it. CookieSignInService.cs and SessionVerdictService.cs
    are newer than:
    - the other Phase 1 paths;
    - every `.cs` file under src/Envanex.Web and tests/Envanex.IntegrationTests;
    - every `.csproj`, `.razor` and appsettings file under src and tests.
  - Modification times are not git.
  - That pathspec leaves out root-level build inputs, such as Directory.Build.props, .editorconfig and the
    solution file. `git diff --name-only 94981320 260cb61`, with no pathspec, should list only the earlier
    review file and the two `.cs` files.
- The plan: the lines I read are where the earlier review cites them (plan:669-670, :672-673, :680, :805-813,
  :1239, :1507-1510). That fits an unchanged blob, but that the blob is da84b6a is UNVERIFIED by me.

### Observations (no change required)

- **O9 - SessionVerdictService.cs:65 - `session.Times.StartedAt > now` never decides the verdict.** New,
  outside this turn's hunks; found while listing the routes above.
  - `TryRead` admits only `ValidatedAt >= StartedAt` (SessionTimes.cs:35), and it is the only way `session`
    gets its times (SessionPrincipal.cs:34). So whenever :65 is true, :66 is true too.
  - Deleting :65 is therefore an equivalent mutant, and no test can tell the two apart.
    - The StartedAt row of `CheckLocally_WhenASessionTimeIsLaterThanNow_ShouldBePrincipalUnreadable` builds
      both times at now + 1 s (SessionVerdictServiceTests.cs:126-129). By reading, it stays green without
      :65.
  - Keep it:
    - it follows C3 (plan:837-838);
    - it costs nothing;
    - it keeps `CheckLocally` right if `TryRead`'s ordering rule is ever dropped.
  - It is not among M1 to M6. Earlier F3's C3 row stands.

### UNVERIFIED claims and what settles each

- The diff of 260cb61 is exactly the two comment hunks described above: `git show 260cb61 -- src tests`.
- 1bcd140 and 260cb61 change no path besides the earlier review file and the two `.cs` files:
  `git diff --name-only 94981320 260cb61`.
- The working tree I read is 260cb61: `git rev-parse HEAD` and `git status --short`.
- The plan blob at 260cb61 is da84b6a:
  `git rev-parse 260cb61:thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md`.
- The build and the format check still pass at 260cb61: `dotnet build -warnaserror` and
  `dotnet format --verify-no-changes`, in the tester's gate.

## Required changes

None. R1 is resolved and O1 was taken correctly. O9 is an observation.
