Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: 1286ea1116a7f0b9d6a29229308989300f8e49dd..d6159090e4852a3ac903059c82961063241245bd
Head: d6159090e4852a3ac903059c82961063241245bd

## Findings

Read: `.git/pr7a-r3/changes.diff` in full and `files.txt`; r2; at HEAD SessionVerdictService.cs, SessionCookieValidator.cs,
the provider, EnvanexAuthenticationEvents.cs:1-90, CircuitSessionRevalidationTests.cs:1-151, :652-701, :955-1054,
:1870-2099, :2110-2249, CircuitStateWriteTests.cs:254-269; plan :1030-1119, :1172-1207, :1413-1415, :2195-2201,
:2300-2344, :2484-2497, :2760-2763, :2816-2831, :2890-2905; ADR 0009:70-169, :196-239; journal 0012 :40-54, :205-262;
db-review-phase4 :1-5. I ran nothing and opened nothing under TestResults/.

### 1. F5 is closed (high)
- SessionVerdictService.cs:15-20 and :86-89 say one thing, and the code does it: every store outcome becomes a verdict
  (:180-196, :203-210); the caller's cancellation leaves as an OCE (:167-176); a record that throws (:183, :186, :191,
  :194, :207) leaves as its own exception. The cookie path catches nothing (SessionCookieValidator.cs:81,
  EnvanexAuthenticationEvents.cs:83-84), so its request fails; the circuit is signed out (provider :485-488, :519-531).
- SessionCookieValidator.cs:13-19: a non-Valid verdict rejects, local (:67-70) or from the store (:96-103), and so does
  a late Valid (:87, :98-99). Both exceptions leave :81 before RejectAsync (:109-118), so neither rejects the cookie.
- The two comments agree with each other, with ADR 0009:88-93 row by row, and with H54 (plan:1062-1063).
- No comment under src/ still denies that a check can throw. The two "never faults" (provider :424, :535) are about
  the run, and SessionCookieValidator.cs:50 and SessionVerdict.cs:4 deny nothing.

### 2. The other changed sentences (high)
- Provider :14-21: the third write is :523, under the one lock (:198). Test remarks :28-34: CreateProvider
  (:1887-1909) serves :982 (another log) and :1031 (other options); the runs a case sets end inside it (Circuit.Set and
  EndAsync, :2156-2164 and :2215-2227; :994-1002; :1038). The static-render theory's runs (:112-149) are the app's,
  ended by its request scope on a host that the case disposes (:115), as before this round.
- Plan: H54's guard sentence (:1066-1067) matches :485 and :507-512: a wait over the timer maximum throws at :511
  whenever the run starts it, so O7 is answered. H56-H58 hold against the diff and the code, and "What changes"
  (:1106-1112) names exactly the plan's ten other hunks. Phase 1 :1723-1726, Phase 2 :2195-2201, Phase 3 :2491-2493,
  B1 :2538-2544, :2760-2763, :2820-2822 and :2899-2901 are each true of the code. Item 6's "and its error page alike"
  rests on H57's run, which is decided.
- Journal :226-230 matches provider :519-531 and :537-547: write first, then log, and a log that throws is dropped.
  The journal's citations into this round's files hold: SessionVerdictService.cs:136 and provider :212, :507-512, :509
  and :511 (both diffs are line-neutral), and CircuitSessionRevalidationTests.cs:690-698 (above the first changed
  line, :980). The lesson is four lines for four.
- That the base class logs and then signs out is my reading of its catch and H56's recorded run; UNVERIFIED by me.
  RevalidatingServerAuthenticationStateProvider.cs at v10.0.16 settles it.

### 3. The sharper assertion (high on reading; the runs UNVERIFIED by me)
- The path: the reader throws (:976) with no token cancelled, so :191 runs; FailingLog enqueues 3002 and throws, so
  :194's 3003 never comes; :485 catches (TakenByItsRun is false); ForFailedCheck has no verdict, so signedOutWith is
  null (:221-226) and the finally tries no 3202 (:338-341); Deliver rethrows the subscriber's exception (:417); :527
  logs 3201 SubscriberThrew and :530 logs 3201 CheckThrew, each refused and dropped (:543). All three come on the run's
  thread before its task ends, which :1002 asserts before :1008 reads. IsEnabled is true (:2072), and the factory at
  :981 has no other provider.
- The second 3201 (:530) exists only on this path. A verdict that signs out reaches :480-483 once, after the finally
  has tried 3202 (:340): by reading, a check with guarded logs gives [3002, 3003, 3202, 3201], and only :1008 catches
  it; that mutation, run, settles it. A Valid keeps the state and fails :1000-1002. So :1008 tells a throw from a
  verdict, as O6 asked, and :1006-1007 say so exactly.
- 59 = 50 cases declared here (36 facts, 14 theory rows) + 9 in CircuitStateWriteTests.cs, none skipped. The green is
  the coder's; TreatWarningsAsErrors (Directory.Build.props:7) applied to that build too. The tester's run settles both.

### 4. H58 (high on reading; the git check UNVERIFIED by me)
- This round touches four files under src/ and tests/, all among item 3's ten (plan:1195-1199), and the three under
  src/ change only `///` lines, so it cannot add an eleventh file or a code line outside the provider and the test
  file; 5 + 1 + 3 + 1 = 10. The newest db-review's Head is 10f6885 (db-review-phase4:5).
  `git diff --name-only 10f6885 HEAD -- src/ tests/ db/`, then `git diff 10f6885 HEAD` on the eight, settle it.

### Observations (no change asked)
- O12: plan:2323-2331, "read at HEAD", cites SessionCookieValidator.cs:53, :79, :83-101 and :107-116. Exact at eb4d4cc,
  they are :55, :81, :85-103 and :109-118 since 1dbda40. SessionVerdictService.cs:165-170 and :252-253 in the same
  sentence were already two lines above :167-172 and :254-255. Plan citations stay in the numbering they were written
  in, as r2 accepted for item 13, and the journal cites none of these lines.
- O13: under a broken log, a rejection's own 3101 (SessionCookieValidator.cs:117) throws after RejectPrincipal and
  SignOutAsync (:111-115), so that request fails too. Whether its 500 still clears the cookie is UNVERIFIED; a cookie
  case on a host whose logger provider throws settles it. It belongs with O10, which H56 left as it is.

## Required changes

None. F1-F4 of the first branch review and F5 of r2 are closed, and r2's O6-O9 and O11 are made as H56 records.
