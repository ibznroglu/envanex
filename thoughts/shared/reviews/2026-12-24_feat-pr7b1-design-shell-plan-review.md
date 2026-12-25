Verdict: NEEDS_REVISION
Reviewer: plan-reviewer
Scope: thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md phase 1
Range: ff77d2a395017e3e5e2237e2ed6bcd22b317d263..85545c82d13d6201eb7e6cb7a3601efe4812294b
Head: 85545c82d13d6201eb7e6cb7a3601efe4812294b

References: "plan :N" is the plan file at Head; "patch :N" is TestResults/7b1.patch (untracked, read as given);
other paths are at Head. I have no shell, so nothing here was built, run or diffed by git. A claim about what
a command would print is a reading, marked UNVERIFIED where it matters, with the command that settles it.

## Findings

### The plan against the patch

F1. The patch does not delete `wwwroot/lib/`.
- What the plan says:
  - Phase 1's Files list says "`wwwroot/lib/` — deleted: Bootstrap, 44 files" (plan :123).
  - "How the change arrives" says the change "arrives as one patch, which the main session applies"
    (plan :101-104).
- What the patch holds: exactly two `deleted file mode` entries, NavMenu.razor (patch :538) and
  NavMenu.razor.css (patch :1303).
- The 44 files are tracked. They sit under `src/Envanex.Web/wwwroot/lib/bootstrap/dist/`, `.gitignore`
  does not cover them, and START found `git status` clean on main.
- Result: applying the patch as described leaves Bootstrap in place.
  - The grep at plan :209-210 then prints Bootstrap's own files and exits 0, not 1.
  - `git ls-files src/Envanex.Web/wwwroot` (plan :211) prints 50 lines, not six.
- Once the deletion is made, both checks hold. Outside `lib/`, only `App.razor` and `MainLayout.razor`
  match that grep at Head, and the patch changes both.
- Required change: R1.

F2. Two session tests still pin the English sentences that the patch removes.
- The constants: `tests/Envanex.IntegrationTests/Sessions/CookieSessionRevalidationTests.cs:47`
  (`NotFoundPageMarker = "Sorry, the content you are looking for does not exist."`) and `:48`
  (`ErrorPageMarker = "An error occurred while processing your request."`).
- The assertions:
  - :615, in `Cookie_ARequestReExecutedByTheStatusCodePages_ShouldReadTheStoreOncePerAuthenticationPass`;
  - :632, in `Cookie_ARequestReExecutedByTheExceptionHandler_ShouldReadTheStoreOncePerAuthenticationPass`.
- The patch removes both sentences (NotFound.razor, patch :843-848; Error.razor, patch :662-664) and does
  not touch this file.
- The plan names only `CookieAuthPipelineTests` and `AnonymousExemptionTests` for the marker change
  (plan :152-153).
- Why the app's own pages render there: the test hosts run in `Testing` (EnvanexWebApplicationFactory.cs:43,
  :94), so `UseExceptionHandler("/Error")` (Program.cs:152) renders the app's own Error page.
- Result, by reading: both cases fail, so the Validation's "Failed: 0" (plan :207-208) cannot hold. The
  author's trial ran only the `Blazor` folder, `AnonymousExemptionTests` and `LoginRateLimiterTests`
  (plan :109-111), which fits with this going unseen.
- UNVERIFIED. Settle with
  `dotnet test tests/Envanex.IntegrationTests --filter "FullyQualifiedName~CookieSessionRevalidationTests"`
  after applying the patch.
- I found no other test that pins removed text:
  - the `ShouldNotContain("<html")` checks (AuthPipelineTests.cs:60, :170; LoginRateLimiterTests.cs:70;
    RateLimiterTests.cs:70) are unaffected;
  - every other read of `/login`'s antiforgery token uses a client that has not signed in (CookieAuthHelper.cs:148, :183;
    CookieSignInSessionTimesTests.cs:53; DeletionWhileServingTests.cs:122, :194;
    DemoDisableRevocationTests.cs:251; DemoAccountSeederTests.cs:678), so the new redirect does not reach
    them.
- Required change: R2.

F3. What matches.
- Signatures match the patch:
  - `PageHeading` (patch :586-598);
  - `AccountActions.EmailId` (patch :377-378), rendered as `menu-user-email` and `nav-user-email`
    (patch :490, :504);
  - Login's `NoticeParameter`, `SignedOutNotice` and the query-bound `Notice` (patch :793-807);
  - `SignOut.FormName` (patch :890).
- Unchanged, as the plan says:
  - no hunk touches a route or an authorization attribute;
  - `Program.cs` and `CookieSignInService` are not in the patch;
  - `nav-user-email` and `login-error` keep their markup (patch :504, :757), and the existing `login-error`
    regexes (DeletionWhileServingTests.cs:285, DemoDisableRevocationTests.cs:373) still match.
- Tests and counts:
  - every test the plan names exists in the patch under that name;
  - the new cases count 5 + 4 + 6 + 22 = 37, and the 22 are `StyleSheetTests`;
  - there are 19 contrast pairs (patch :2298-2316);
  - 155, 169 and 622 are the 7a baselines (TestResults/feat-pr7-session-security/gates.txt:480, :482,
    :487).
- Tokens: they carry direction B's values (visual note :32-48; patch :1578-1605), with the demo's own
  tokens (visual note :57-59). By arithmetic on the shipped values, all 19 pairs pass. The weakest are
  warning-border on warning-tint (about 3.46:1) and primary on page (about 5.79:1).
- Supporting code:
  - `DemoAccountMarker.ClaimType`, `ClaimValue` and `CreateClaim` exist as the patch uses them
    (src/Envanex.Infrastructure/Identity/DemoAccountMarker.cs:17-22);
  - 7a's `DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie`
    (DemoAccountSeederTests.cs:675) supports the badge reading the marker from the cookie;
  - `_Imports.razor:13` already imports the Layout namespace.

F4. `DemoBadge.razor` (patch :417) would be the first component under `Components/` to import an
Infrastructure namespace. None does at Head. This is allowed: Web references Infrastructure
(ArchitectureTests.cs:10), and the badge touches no EF and no DbContext. The plan does not name the
dependency. Observation.

F5. The patch's MainLayout comment pre-decides part of 7b2's render-mode choice.
- The comment (patch :443-444) reads: "It is static: a page's data lives in an interactive component inside
  @Body, never in this layout."
- The plan leaves that choice to 7b2's ADR (plan :41-42).
- Under R3's option A (R3 :224, :241), the layout renders interactively.
- Observation: mark the comment as provisional, or keep it to what 7b1 decides.

F6. The fonts' source is recorded only in the plan (plan :67-71).
- `app.css` says "Source and licence: fonts/LICENSE.txt" (patch :1556-1557), but that file holds only the
  OFL text and the copyright line (patch :2374-2466).
- The tarball SHA-1 and "unchanged" are UNVERIFIED. Settle with
  `npm view @fontsource-variable/roboto@5.3.1 dist.shasum`, then compare the `sha256sum` of both woff2
  files with the package's latin and latin-ext wght-normal files.
- A point for the code review.

### How 7b is split

F7. What the table covers and what it misses.

Covered:
- 7b2: the session blocker's live half with the five named tests, the invoker first, the first interactive
  component, the `NotAuthorized` gap, and the Radzen theme.
- 7b3: seed, collation, indexes, and roadmap :204-:210.
- 7b4: the 429, the failed antiforgery check, `/status`, ProblemDetails, and the access-denied gap.
- 7b5: the one-click form after OQ-1, CSP, the README, and the shell projects.
- Out of scope: the dark theme.

Missing, or owned by no part:
- The login card's "session ended" state.
  - The 7a plan gives it to 7b (Slicing rationale, 7a plan :9-10).
  - The visual note lists it as not decided (:87-89), together with "a request in flight".
  - Decision 8 (plan :82-85) covers the error, "already signed in" and "signed out". Non-goals give the
    antiforgery and 429 states to 7b4 and the demo to 7b5.
  - "Session ended" and "in flight" therefore belong to no part.
  - The roadmap moves from "a login card with every state" (at ff77d2a) to "with its states"
    (roadmap :88) without saying which two states dropped out.
  - Required change: R3.
- Radzen's request count, as an input to 7c's limiter. The 7a plan asks for "Radzen's asset count, from 7b"
  (7a plan :84). 7b1 records its own count (Decision 13), but 7b2's row does not carry Radzen's.
  Required change: R4(a).
- The visual note's acceptance check: "Contrast and focus visibility are measured on the implemented pages,
  including states the drawings do not show" (:79-80). 7b1's test computes token pairs, and the axe run is
  declared not evidence (plan :106-114). No part is named to measure on pages. Required change: R4(b).
- The demo notice on first arrival (visual note :24-26). Non-goals give it to 7b5 (plan :30), but 7b5's row
  (plan :56) and the roadmap (:67, :92-93) omit it. Required change: R4(c).
- Roadmap :207 closes "PR 7, before the grid is wired". The split wires the grid in 7b2 and closes the
  datasource gaps in 7b3. Whether the Radzen grid uses the datasource path is still open (R3 question 15,
  R3 :1090; only the framework leans one way, R3 :52). Required change: R4(d).
- The visual note's hosting measurement (:97-111), "carried to planning", has no owner. That includes "the
  plan defines the observable signal for 'usable'" for the shell (:103-104). Required change: R4(e).

Covered only implicitly:
- The grid's two acceptance checks (visual note :75-78) and the three Material adaptations (:60-68), under
  7b2's "product grid" and "Radzen theme".
- Rotating an existing demo account's password (7a plan :91), under 7b5's "rest of the demo blocker".
- The reconnect UI and the visible flip (7a plan :59-60), under 7b2.
- 7b2 comes before 7b3's seed, so the 360 px table check either runs on test data or waits.
- Observation.

Outside the two sections I was asked about, but inside the plan's claim "Nothing that the roadmap or the 7a
plan gives to 7b is dropped" (plan :47-48):
- The 7a plan's "Conditions carried from review" (7a plan :1480-1483) give 7b:
  - the invoker's CanRead tests (anonymous, no role, after revalidation);
  - handling of out-of-order `LoadData` results;
  - the per-operation token and deadline.
- 7b2's row names only the invoker and CanRead, and the Inputs (plan :10-11) cite only "Slicing rationale".
- Observation: name them, or narrow the claim.

The error pipeline is split without a reason. The 7a plan kept the Turkish `/Error` together with
ProblemDetails, the bodiless 4xx and `/status/{0}`, in one error-handling phase "beside the pages it renders"
(7a plan :87). The split puts the page in 7b1 and the rest in 7b4, and says nothing about why. Observation.

### Sign-in, sign-out, the session check, and what a page shows to whom

F8. Who may sign in or out, and how a session is checked, do not change. What some pages show does.

Unchanged, by reading:
- `Program.cs`, `CookieSignInService`, `EnvanexAuthenticationEvents`, and every `[Authorize]`,
  `[AllowAnonymous]` and `[EnableRateLimiting]` attribute stay as they are.
- The login redirect reads `HttpContext.User` after the cookie validator has run (patch :821).
- The shell's form posts the antiforgery token and `_handler` to SignOut's existing handler
  (patch :361-372).
- A POST to `/login` still signs in whoever sends it (patch :819-824), as
  `PostLoginForm_WhileSignedIn_ShouldSignInAgain` checks.

Changed:
- GET `/login` sends a signed-in user to `/`.
  - A user with no role therefore lands on the 403 body.
  - R3 asks for this state to be named (:761; question 38, R3 :1122), and the plan does not name it.
  - The new redirect test's user has no role (LoginPageTests.cs:40), so the redirect itself is tested.
- `/login`, `/sign-out`, `/not-found` and `/Error` drop the shell (patch :724, :858, :837, :655).
  - At Head, MainLayout showed the signed-in email on all four.
  - The old NavMenu also showed anonymous visitors a sign-in link there.
- The badge shows the demo state to the marked account only, and that is tested.
- The Goal (plan :22) says all of this stays "exactly as it is". Required change: R6.

New on `/` (observation, for /security-review):
- The shell renders two `<AntiforgeryToken />`s, so `/` now issues antiforgery tokens and the antiforgery
  cookie, as `/login` does.
- A one-click sign-out from a tab rendered before an account switch fails the antiforgery check. Until 7b4,
  that user meets the bare 400 (R3 :759).

### Branches, tests, and what is left to the human or to 7b2

F9. Which branches have a named test.

Reached by a named test:
- `HasError`, both ways;
- GET while signed in, and POST while signed in;
- a known, an absent and an unknown notice;
- the notice in SignOut's redirect;
- both rendered sign-out forms;
- the badge for a marked and an unmarked account;
- the skip link's opt-out and its target;
- the not-found id.

Not reached by any test:
- an error and a known notice together: the error wins (patch :748-769), and a wrong password posted to
  `/login?notice=signed-out` would reach that branch;
- no `aria-describedby` when there is no error;
- Decision 6's markup order (the h1 after `</header>`), although it is static markup;
- `menu-user-email`;
- the badge's "no alert role" (visual note :57-59);
- the skip link's `tabindex="-1"`, which is looked for anywhere in the body (patch :2015), not on `<main>`;
- the Turkish texts: "Turkish" in `Page_ShouldBeTurkish...` checks only the `lang` attribute, and there is
  no scan for the template's English strings (R3 :724-725), so the reconnect dialog's and the error bar's
  texts are untested;
- the removal of the Error page's Development block (R3 :720);
- App.razor's preload href (patch :325), which no test checks against a file.

Observation.

F10. What the plan leaves to the human, and to 7b2, is not fully stated.
- The plan says the menu's opening and closing, the real focus and the look are untested, "until then the
  human looks at the pages (below)" (plan :199-201).
- The human step (plan :212-213) covers the login card, a wrong password, the shell, sign-out by the
  button and a missing page, at two widths. It does not name:
  - any menu operation (tap, Escape, tap outside, closing after a navigation);
  - a keyboard pass (skip link, Tab order, focus on the h1);
  - a screen-reader pass;
  - a run with JavaScript off;
  - 320 px, or text at 200 %;
  - the Error page;
  - the demo badge, which needs `Demo:Enabled`;
  - the account he signs in with.
- The Goal (plan :20-21) claims all of these.
- The reconnect dialog and the error bar (Goal, plan :19) cannot appear in 7b1 at all, because no circuit
  opens, and the plan does not say so. The 7a plan lists the reconnect UI among the things that cannot be
  verified before the first interactive component (7a plan :59-60).
- 7b2's row (plan :53) brings "a browser test project with the sign-in flow", but it takes over no named
  check for 7b1's pages.
- Required change: R5.

F11. Test isolation and configuration hold.
- No other test uses the five new addresses (I searched with grep).
- The one marked account is deleted in `finally` (patch :1990-1995). The collection runs serially, so no
  host boot lands in the middle of the test.
- No new host is created. `StyleSheetTests` reads source files found by searching upward for
  `Envanex.slnx` (patch :2340-2350).
- `StyleSheetTests` has no `[Collection]`, so it runs in parallel with `DatabaseCollection`. That is harmless
  for file reads, and the project has no `xunit.runner.json`.
- No developer-local configuration reaches a test host by a new path.

F12. No mutation proofs run in the pipeline. The 19 mutations (plan :110-111) ran outside it and are
declared not evidence, and none is scheduled on committed code. If the human wants them, candidates are:
- drop the GET guard in `Login.OnInitialized`;
- render the badge by `Demo:Email` instead of the marker;
- drop `_handler` or `<AntiforgeryToken />` from `AccountActions`;
- drop `data-enhance-nav="false"`;
- show any notice value, not only the known one.

Observation.

### Validation and records

F13. The validation commands.
- `dotnet build -warnaserror`, `dotnet format --verify-no-changes` and `dotnet test` are the repository's
  own commands (CLAUDE.md, Commands).
- The test counts hold only after R2. R2 adds no case.
- The grep and the `git ls-files` count are correct only after R1.
- The patch strips BOMs, which `.editorconfig:4` (`charset = utf-8`) expects.

F14. Roadmap :226's new measurement names no raw output, unlike its 2026-10-23 entry. No file in the
repository or in TestResults holds "1 m 28 s". `45a7def` is the last commit of the 7a branch
(TestResults/feat-pr7-session-security/gates.txt:1, :132). The figures themselves are UNVERIFIED. Settle
by recording where the raw output of the three runs is. Observation.

F15. Visual choices that fall outside a technical delegation.
- Decision 11 (plan :89-90) changes the drawn look, which the human decided "as drawn" (visual note
  :17-19). It is a visual choice, not a technical one.
- So are the signed-out notice's colours: the palette has no info notice.
- So is the wording: "Çıkış yap" in the shell (patch :370) against "Oturumu kapat" on the page, for one
  action.
- Name them for the human's look in step 4. Observation.

F16. The ADR answer (plan :39-42) gives only the render-mode reason.
- Decisions 1 and 4 settle R3 questions 30, 52, 53 and 54, which the visual note lists as "Open, not
  decided here" (:91-94).
- `CardLayout` answers part of R3 question 5 (R3 :1074).
- Whether any of these needs an ADR is the human's call. The plan should say that it considered them.
- Observation.

F17. "No journal entry in this part" (plan :225-226) skips the explainer step of CLAUDE.md's pipeline. That
is the human's call. Observation.

## Required changes

R1. Say how the 44 Bootstrap deletions arrive.
- Do one of these:
  - name the exact step in "How the change arrives" (plan :101-104) and in step 2 of "Pipeline and order"
    (plan :218). For example, `git rm -r -q src/Envanex.Web/wwwroot/lib`, run together with
    `git apply --index` and before `git write-tree`;
  - or have the patch regenerated with the deletions in it.
- Replace "the tree that the patch was made from" (plan :103) with the expected tree hash after both steps.
  The patch header says "made from main at ff77d2a" (patch :1), so the current wording reads as ff77d2a's
  own tree.

R2. Add `tests/Envanex.IntegrationTests/Sessions/CookieSessionRevalidationTests.cs` to Phase 1's Files
(beside plan :152-153).
- Point its `NotFoundPageMarker` (:47) at `id="not-found-message"`.
- Give the Error page's message a stable id, for example `error-message`. Name that id in Signatures beside
  `not-found-message` (plan :144-145, :168), and point `ErrorPageMarker` (:48) at it.
- The patch must carry both changes. Otherwise the assertions at :615 and :632 fail.

R3. Decide the two login-card states that no part owns, or assign each to a named part.
- The states:
  - a session that ended elsewhere (7a plan :9-10; visual note :87-89; R3 :763 and question 39);
  - a request in flight (visual note :87-89; R3 :767).
- These decisions would be acceptable if Decision 8 (plan :82-85) states them with the reason:
  - "no marker: the card shows its first-load state";
  - "the browser's own indicator, no script".

R4. Complete the table (plan :50-56) and the matching roadmap text (roadmap :64-67, :89-93), or narrow the
claim at plan :47-48. The table needs:
- (a) 7b2 records Radzen's request count as an input to 7c's limiter (7a plan :84).
- (b) A named part, and a named means, that measures contrast and focus visibility on the implemented pages,
  7b1's pages included (visual note :79-80).
- (c) The demo notice on first arrival, in 7b5's row (visual note :24-26; plan :30).
- (d) For roadmap :207 ("before the grid is wired"), either:
  - say that putting 7b3 after 7b2 holds only if 7b2's grid does not use the datasource path (R3
    question 15), and that :207 and :208 move into 7b2 otherwise;
  - or reword :207's cell.
- (e) An owner for the visual note's hosting measurement (:97-111), including who defines the observable
  "usable" signal for the shell.

R5. Make the human's step (plan :212-213) list what plan :199-201 and the Goal (plan :20-21) leave to him.
- The checks:
  - open and close the menu: tap, Escape, tap outside, and after a navigation;
  - a keyboard pass: the skip link, the Tab order, and the h1 after a navigation;
  - a screen-reader pass;
  - a run with JavaScript off;
  - 320 px, and text at 200 %;
  - the Error page;
  - the demo badge, with the account he signs in with and the `Demo:Enabled` setting it needs.
- Say that the reconnect dialog and the error bar first appear in 7b2.
- Name the browser checks that 7b2 takes over for 7b1's pages: the menu, focus, the skip link, reflow at
  320 px, axe on each state, and the reconnect dialog.
- Or narrow the Goal's claims to what is actually verified.

R6. Rewrite the Goal's last bullet (plan :22).
- Keep the part that holds: who may sign in or out, and how a session is checked, stay as they are.
- Say what changes in what pages show:
  - GET `/login` sends a signed-in user to `/`, and a user with no role then gets the 403 body;
  - `/login`, `/sign-out`, `/not-found` and `/Error` no longer render the shell or the signed-in email;
  - the shell signs out in one POST.
- Name the case of a user with no role in Decision 8, with its tests:
  - `GetLoginPage_WhileSignedIn_ShouldRedirectToHome`, whose user has no role (LoginPageTests.cs:40);
  - `CookieAuthPipelineTests.Cookie_AuthenticatedUserWithNoRole_ShouldReturn403WithABodyAndNotTheNotFoundPage`.
