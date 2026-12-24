Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..eb4d4cc4c32b01f5837b45fd47952dd77a0723f7
Head: eb4d4cc4c32b01f5837b45fd47952dd77a0723f7

## Findings

Read: `.git/pr7a-r2/changes.diff` and `files.txt`; plan 1036-1168, 1302-1318, 2154-2162, 2496-2861, 3491-3599, 3631,
3720-3722; at HEAD the provider, SessionVerdictService.cs, SessionCookieValidator.cs, the guard, the two Identity files,
SessionTestHost.cs, the two new cases with their helpers, CircuitStateWriteTests.cs:454-526,
CookieSessionRevalidationTests.cs:601-634; ADR 0009, journal 0012 and roadmap :174-224. I ran nothing and opened
nothing under TestResults/. The red and green runs are the coder's, UNVERIFIED by me.

### 1. F1-F4, O2, O3, O5 and the changed sentences (high)
- F1: IdentityInfrastructureExtensions.cs:11-13 names the options (:29, :33) and the four services (:61-64).
- F2: journal :212-213 matches :207; :144-145 matches DemoAccountSeeder.cs:105-112 (HasOtherRoles, before the marker
  read) and :118-128. O5: :112, :121 (M15 as applied, plan:3631), :156-157 and :183.
- F3, O2, O3: ADR 0009:256-260 and DemoAccountSeeder.cs:51-52; "keeps at most one" holds by reading (:131), the race
  stays UNVERIFIED. ADR 0009:234-236 matches CookieSessionRevalidationTests.cs:602-634.
- F4: roadmap :213 equals item 13 (plan:3562-3567) word for word, closes in 7c as plan :92 does, and holds none of the
  strings that Phase 5's checks count (:3589-3596).
- The journal's lines into this round's five files hold at HEAD: IdentityInfrastructureExtensions.cs:36,
  SessionVerdictService.cs:136, provider :507-512, :509, :511, :212, CircuitSessionRevalidationTests.cs:690-698.
  Roadmap :180 and :182 did not move; the provider has 692 lines.
- True of the code: ADR 0009:92 and :155-157; provider :19-21, :176, :424-426, :514-518, :533-536, :575-578;
  SessionVerdictService.cs:17-19, which three older sentences now contradict (F5). Journal :226-230: O9.

### 2. The fix (high on the code; runtime UNVERIFIED)
- Every way out of RunAsync (:428-501):
  - A write that is not Applied returns (:468-471): SignedOut is anonymous, a discard means that a newer generation
    (:202) or Dispose (:206) has taken over.
  - An OCE while the run's token is cancelled (:476): only a superseding write after its lock (:304-308) or Dispose
    (:141-151) cancels that token (B5).
  - An exception after the run's own sign-out (:480): TakenByItsRun is set on the run's thread in that write's lock,
    beside the anonymous publish (:230-233). The subscriber's, or a 3202 record's, exception goes to LogRunFailed.
  - Anything else, from the wait (:509, :511), the check (:458-459) or a discard record (:330, :334), goes to
    SignOutAfterAFailedCheck (:519-531). ForFailedCheck (:602) has no verdict, so :214 is false and :220-235 publish
    anonymous behind the same generation compare and disposed flag (:202-209), with no 3202. A subscriber's throw
    is caught at :525; LogRunFailed (:537-547) drops a log that throws. The finally (:490-500) disposes the source
    only when the run took it, and completes the handle on every path.
- Inside the set that started it (test 2): RunAsync runs at :311, after that set's lock and supersede handling and
  before its store (:315) and delivery (:322). The run's write takes its own handle and publishes while the set
  holds the delivery role, so it delivers nothing; the set stores the completed run and raises only anonymous.
- No way leaves an authenticated state without a run, except with a clock that throws (O10). The filter at :480
  keeps a run from writing twice.
- B1-B12 hold: one write point; inside the lock the failed check takes the run branch's compare, disposed read and
  one clock read (B11); the after-lock order is unchanged; under B8 its write is the run's own sign-out, and a
  discard leaves the source to its taker; B12's store rule holds (:313-316); H15 holds.

### 3. The tests (high on reading; the runs UNVERIFIED by me)
- Test 2 (:1006-1043) pins its path: any other sign-out logs 3202 (:1041), a read counts (:1042), and the one 3201
  must say CheckThrew with the ArgumentOutOfRangeException (:1036-1040). On the old provider the catch-all logged
  SubscriberThrew and kept the state, so :1031-1032 is the first red, as reported. The guard call (:1024) is a real
  control. That Task.Delay rejects over 4,294,967,294 ms is the runtime's: the green run or Task.cs settles it.
- Test 1 (:968-1004) pins the catch at :525 and LogRunFailed's catch: without either the run faults and :1001 is red.
  On the old provider the catch-all's own log threw, the run faulted signed in, and :999-1000 is the first red, as
  reported. That the factory's logger lets FailingLog's exception out (wrapped, by my reading), so that CheckAsync
  throws at :191, is runtime: the reported red settles it. O6 is about its path.
- SubscriberThrew is pinned: CircuitStateWriteTests.cs:485-488 asserts one 3201, the subscriber's own exception and
  "SubscriberThrew". Routed to the new catch, that exception's sign-out would be discarded as superseded and its
  3201 would say CheckThrew, so :488 would go red (by reading, not run). The third source's label (:527) is not
  pinned, because test 1's log fails.
- 57 + 2 = 59 cases, as reported. The build, the format check and the full suite are the tester's.

### 4. H55 (high)
- The provider's change reads nothing (test 2: 0 reads; test 1: the one failing read). This round's other src/ lines
  are comments. DemoAccountSeeder.cs is one of d04bd50's five (Phase 4 r1, :15-39), so nine is the count. The git
  check is the caller's; `git diff --name-only 10f6885 HEAD -- src/ tests/ db/` settles it.

### 5. The plan's new section (high)
- "What changes" is the plan's diff exactly. H53 agrees with item 13, which cites :206 in the old numbering like
  items 3-12, and with roadmap :213; H54 with B3, B6, B11, the policy, the argued case, the two entries and H9
  (:3720-3722); H53's "every kind of failure" is :1313; H55 with item 3. Looser sentences: O7, O8 and O9.

### Finding that asks for a change
- **F5: src/Envanex.Web/Authentication/SessionVerdictService.cs:15-16 and :86-89, and
  src/Envanex.Web/Authentication/SessionCookieValidator.cs:13-15. Low (comments), high confidence.**
  - This round records that a fault in the check itself leaves as an exception: SessionVerdictService.cs:17-19,
    ADR 0009:92 ("The request fails with an error" for the cookie) and H54 (plan:1061-1062). The code agrees: the
    records at :183, :186, :191, :194 and :207 can throw out of CheckAsync, and the cookie path catches nothing
    (SessionCookieValidator.cs:79, EnvanexAuthenticationEvents.cs:83-84).
  - Three older sentences deny it. :15-16, in the paragraph this round edited: "Every outcome but the caller's own
    cancellation is a verdict, never an exception". :86-89, the method's contract: "Every other outcome is a
    verdict". SessionCookieValidator.cs:13-15: "Every failure rejects the cookie, whatever its kind" and "The only
    outcome that is not a verdict is the request's own cancellation".

### Observations (no change asked)
- O6: Test 1 cannot show that its check threw: with a log that writes, a StoreFailed sign-out passes the same
  asserts, so a CheckAsync that one day guards its logs would leave it green without reaching :485. A FailingLog that
  records the event ids it refuses (3002, two 3201s, no 3202) would pin the path.
- O7: Plan :1066-1067, "each circuit is now signed out at its set", holds when the first wait exceeds the timer
  maximum. A principal validated more than about I minus 49.7 days before its set waits normally, and with L = 60
  days and a sign-in 10 days earlier its cap comes before any long wait. Fail closed either way.
- O8: Plan :2161-2162 (Phase 2), "unexpected failures all reject", reads as covering a fault in the check, which fails
  the request instead (H54). Phase 3's policy carries H54's clause (:2720-2721); Phase 2's does not. No test drives a
  throwing check on the cookie path; a cookie case on a host whose logger provider throws settles ADR 0009:92 there.
- O9: Journal :228-229 says the base class signs out on such an error, with a log that cannot be written as the
  example; plan :1056-1058 says it signs out on every exception but its cancellation. By my reading, its catch logs
  before ForceSignOut, so a throwing log keeps that class signed in too, and the new provider does better. UNVERIFIED;
  RevalidatingServerAuthenticationStateProvider.cs at v10.0.16 settles it. In that example the old run's own 3201
  threw as well, so "loglayıp bitiyor" (:227) was a fault.
- O10: Under a broken log or clock: a 3202, 3204 or 3205 record that throws reaches :480 or :485 and is labelled
  SubscriberThrew or CheckThrew; a GetUtcNow that throws at :212 after the set's read (:241) succeeded is caught at
  :525 and leaves the state authenticated with no run. Only a TimeProvider that throws reaches the last.
- O11: Provider :14-16 still lists the writes as state sets and verdicts; ADR 0009:155-157 names the third kind.
  CircuitSessionRevalidationTests.cs:28-29 and plan :2778-2779 say providers come from host scopes; the new cases use
  CreateProvider (:1882-1904), whose summary says why.

## Required changes

1. **F5, through the coder; comments only.**
   - SessionVerdictService.cs: make :15-16 and the exception element at :86-89 agree with :17-19. For example: an
     OperationCanceledException only when the caller's token is cancelled; every store outcome a verdict; a fault in
     the check itself, such as a log record that cannot be written, leaves as that exception. The file is one of
     item 3's nine (plan:1159-1165), so item 3 holds as written.
   - SessionCookieValidator.cs:13-15: say that a fault in the check propagates and fails the request, as ADR 0009:92
     records. The file is not one of the nine: either the human first adds it to item 3 as a tenth file whose
     changed lines are all comments, or the plan records why it stays.
   - Then `dotnet build -warnaserror` and `dotnet format --verify-no-changes`, in a commit of its own. A re-review then
     needs only that commit.
