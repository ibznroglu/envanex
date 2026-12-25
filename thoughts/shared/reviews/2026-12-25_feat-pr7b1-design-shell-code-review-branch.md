Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: ff77d2a395017e3e5e2237e2ed6bcd22b317d263..177a2de5ee26d5c1373b48f5a5f5352066347f15
Head: 177a2de5ee26d5c1373b48f5a5f5352066347f15

Plan: thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md. It has one phase, so this is the
phase's review and the PR-end review in one.

References: "plan :N" and "roadmap :N" are the files at Head. "patch :N" is TestResults/7b1-v2.patch. Other paths
are read from the working tree; the git status this session was given shows no change there apart from this
file. I have no shell, so I built, ran, diffed and queried nothing. A runtime claim is marked UNVERIFIED, with
the command or step that settles it. The clean build, the format check and the 155/169/660 passed tests are the
caller's report. They are not my evidence.

## Findings

### A. The plan review's six required changes

R1: met.
- Plan: How the change arrives (plan :143-147) names `git rm -r -q -- src/Envanex.Web/wwwroot/lib`, then
  `git apply --index`, then the expected tree ids for src/ and tests/. Pipeline and order step 2 (plan :287-288)
  points to it.
- Code, by reading: wwwroot holds six files and no lib/. Nothing under src/Envanex.Web matches "bootstrap" or
  "learn.microsoft.com". My search skips ignored files, so the plan's exact `grep -rni` and `git ls-files` are
  still the tester's to run. The tree ids at Head come from the caller, not from me.

R2: met.
- Plan: Files (plan :214-217) names Sessions/CookieSessionRevalidationTests.cs. Signatures (plan :233) names
  `error-message`.
- Code: Error.razor:9 carries the id. CookieSessionRevalidationTests.cs:47-48 point both markers at the new ids,
  and the assertions at :615 and :632 are unchanged. NotFound.razor:10 carries `not-found-message`, which
  AnonymousExemptionTests.cs:103 and :138 assert positively. So the negative assertion at
  CookieAuthPipelineTests.cs:48-51 still tests something.

R3: met.
- Plan: Decision 8's last three items (plan :115-119), Non-goals (plan :40), and 7b2's row (plan :67).
- Code: Login.razor:36 shows a notice for `signed-out` only. A challenge redirect (`?ReturnUrl=`) therefore gets
  the first-load card, as decided. The card has no script.

R4: met, through its first option: the table is complete, and the roadmap text matches it at the roadmap's level
of detail. The claim was reworded rather than narrowed: "Nothing that the roadmap or the 7a plan gives to 7b is
dropped" (patch :119-120) became "The table places what the roadmap, the visual note and the 7a plan give to 7b"
(plan :61-62).
- (a) Radzen's request count, as an input to 7c's limiter: 7b2's row (plan :67). The roadmap's 7b2 row and text
  (roadmap :64, :89-92) leave it out. It is the one item the roadmap does not repeat (low).
- (b) Contrast and focus measured on the pages: What checks the pages, row 5 (plan :174). 7b2's browser tests
  carry it (plan :67; roadmap :91-92).
- (c) The demo notice on first arrival: plan :70; roadmap :67 and :93-94.
- (d) The datasource gaps: plan :74-76; roadmap :209-210.
- (e) The hosting measurement and its "usable" signal go to 7c: plan :77-78; roadmap :96-97.
- 7b2's row now also carries the 7a plan's conditions from review, which the plan review raised as an
  observation (plan review :153-156).

R5: met, by its option of narrowing the Goal, together with part of its list.
- The Goal (plan :21-24) says "built for" and points to What checks the pages (plan :166-176). That table says
  who checks each item, now and from 7b2 on.
- The plan says the reconnect dialog and the error bar cannot open before 7b2 (plan :19-20, :175). The code
  agrees: no component under Components/ sets a render mode.
- The human's step (plan :275-281) names Demo:Enabled and the demo account, /Error, the badge, the four ways to
  close the menu at 360 px, and the skip link's place in the Tab order.
- JavaScript off, 320 px, text at 200 %, axe and where the focus lands remain "the author's trial only". The
  table says so openly.
- The table's first row overstates one item: required change 3.

R6: met.
- Plan: the Goal (plan :25-31), and Decision 8's second item (plan :108-112), which names both tests.
- Code: the GET-only redirect is Login.razor:89-92. The four card pages are Login.razor:6, SignOut.razor:3,
  NotFound.razor:2 and Error.razor:3. The one-POST sign-out is AccountActions.razor:19-30.
- The redirect test's user holds no role. LoginPageTests.cs:40 creates it without one.

### B. Login.razor, SignOut.razor and AccountActions.razor

B1. Routes and guard attributes are unchanged (info). I compared each with its old lines (patch :725-735,
:775-781, :794-806, :907-919 and :929-940):
- `/login` keeps `[AllowAnonymous]` and `[EnableRateLimiting(AuthController.LoginRateLimitPolicy)]`
  (Login.razor:1, :7, :10).
- `/sign-out` keeps `[Authorize]` (SignOut.razor:1, :5).
- `/not-found` and `/Error` keep `[AllowAnonymous]`, and `/` keeps `CanRead`.
- In those headers only the `@layout` lines and the BOMs changed. Program.cs and CookieSignInService are not in
  the patch.

B2. The redirect of a signed-in user (Login.razor:89-92) (info). It reads HttpContext.User after the cookie
validator has run (UseAuthentication, Program.cs:186). It acts on GET only and has a fixed target, so it can
neither redirect off-site nor loop: a user with no role ends at the 403 body (CookieAuthPipelineTests.cs:29-52).
The login limiter counts POSTs only (Program.cs:129-132), so the redirect spends no permit.
- One thing to know (low): Envanex.Web.csproj:27 sets BlazorDisableThrowNavigationException. NavigateTo
  therefore does not throw, and OnInitialized carries on after line 91. Any code later added after that line
  would also run on the redirected GET.

B3. The notice from the address (Login.razor:36-45, :74-76) (info). It is compared with a constant, its text is
fixed and never echoed back, and an error replaces it (`else if`). LoginPageTests.cs:104-125 reaches that branch
only if the query also binds on a POST; see D2.

B4. The shell's form that posts to the sign-out page's handler (AccountActions.razor:19-30) (info).
- It posts the antiforgery token and `_handler=sign-out` to `sign-out`, which `<base href="/">` resolves to
  `/sign-out`.
- Authorization runs before antiforgery (Program.cs:186-189). An anonymous post, or one whose session the
  validator rejects, gets the login 302. A signed-in post without the token fails antiforgery (400, as
  LoginPageTests.cs:166-176 shows for the login form).
- It is a plain form without `data-enhance`, so it works the same without JavaScript.
- New on `/`: two antiforgery fields and the antiforgery cookie. The plan review already passed that to
  /security-review (plan review :188-191).

### C. MainLayout.razor, its styles and app.js

C1. The menu at both widths (info, by reading).
- At 768 px and wider, `.menu { display: flex }` (MainLayout.razor.css:32-48) overrides the browser's popover
  hiding, so the panel shows without being open.
- Below 768 px, `.menu:not(:popover-open)` (:194) hides it. The browser's own popover then opens and closes it
  from the button, Escape and a tap outside, with no script.
- app.js:6-12 closes it after an enhanced navigation. A full navigation starts with it closed anyway.
- One copy of the account actions and of the badge shows at each width.

C2. Header before heading (info). The header (MainLayout.razor:48-58) comes before `<main>` (:59-61), so the
h1 follows both sign-out forms. AuthenticatedShellTests.cs:142-152 tests this.

C3. Skip link (MainLayout.razor:17, :81) (info). It is the first focusable element in the body. It opts out of
enhanced navigation and targets `<main id="main-content" tabindex="-1">`. With JavaScript off it is a plain
fragment link.

C4. Header and heading can overlap (low). The header's `max-width: 60%` (MainLayout.razor.css:113) is measured
against the grid cell. The heading's `padding-right: 60%` (:148) is measured against main's content box, which
is 64 px narrower and at most 1172 px wide (:139-140).
- With the window between 768 px and about 1570 px wide, a header at its full width can therefore cover up to
  the last 38.4 px of the heading's text area.
- "Ürünler" never reaches that area, so nothing shows in 7b1. Longer titles from 7b2 on would, and the comment
  at :95-96 ("leaves that heading room") would no longer hold.

C5. Popover edge cases (low; by reading the CSS, UNVERIFIED in a browser).
- A menu opened below 768 px stays open in the top layer if the window is widened past 768 px. There its close
  button is hidden (:89-93). Escape and a click outside still close it. To settle: open the menu at 360 px in a
  browser, then widen the window.
- In a browser without popover support (Safari before 17, Firefox before 125), the rule at :194 is dropped as an
  invalid selector, and the drawer stays visible below 768 px. The plan names no browser floor.

C6. Only one font file is preloaded (low). App.razor:11 preloads only the Latin file. Every page also has text
in the Latin Extended file's range (app.css:16 and :25), through ş, ğ or İ: "Giriş yap", "İçeriğe geç",
"Çıkış yap", "istediğinizden", "Aradığınız", "oluştu". That file is therefore found only once app.css has been
parsed, and it swaps in later. Preloading both would add no request. UNVERIFIED: on a first visit to /login, the
DevTools Network panel shows when each font request starts.

C7. Latent risk for /security-review (low). MainContentUrl (MainLayout.razor:81) writes the request's own
relative path into an href.
- Today that is safe, because only `/` uses the shell.
- A future route whose first segment is a parameter (`@page "/{x}"`) would let `/javascript:alert(1)//` render
  as `href="javascript:alert(1)//#main-content"`.
- Putting `./` in front of the relative path keeps it a path, whatever the request.

C8. The selected menu item (low). Its state shows as a tint at about 1.2:1 against the menu surface, plus weight
500 and `aria-current`. With one item there is nothing to compare it with yet. These are the colours that
Decision 11 calls the selected item's. The human's look and 7b2's browser checks should judge them once the menu
has more items.

### D. Tests

D1. Each new or extended test would fail if the behaviour in its name broke, by reading. None protects nothing.
- ShellSignOutButton (AuthenticatedShellTests.cs:64-89) fails in four cases:
  - either form loses its token or its `_handler`: no handler signs out, so the 302 with a cleared cookie
    (:83-86) does not come;
  - `action` changes: its regex finds no form;
  - the cookie is not cleared;
  - the notice is missing (:88).
- The badge test (:93-118) fails if the badge keys on the address, or always shows.
- The heading test (:142-152) fails if the header moves after `<main>`, or if the h1 disappears.
- LoginPageTests.cs:104-164 and SignOutPageTests.cs:49 each pin their branch. For :124, see D2.
- PageMarkupTests.cs:37-51 pins the language, one `<main>`, one h1 and the title.
- StyleSheetTests has its own controls (:21-22, :28, :50, :61, :66, :104), so none of its tests can pass by
  matching nothing.

D2. Partial coverage (low).
- The skip-link test (AuthenticatedShellTests.cs:120-138) does not check that the link comes before `<nav>`.
  Moved after the menu, it would stay green. The plan leaves that order to the human (plan :172). An IndexOf
  comparison, like the heading test's, would make it a markup test.
- PageMarkupTests checks "Turkish" through `lang="tr"` and the Turkish heading only. Its h1 pattern
  (PageMarkupTests.cs:72) skips an h1 with nested markup, so a second h1 of that shape would go uncounted.
- The plan review's F9 noted three untested items; this branch leaves them untested:
  - the removal of the Error page's Development block;
  - the badge's lack of an alert role;
  - `menu-user-email`.
- What the colour test covers: required change 2.
- TieTheMessage's last assertion (LoginPageTests.cs:124) protects "the message replaces the notice" only if
  `[SupplyParameterFromQuery]` also binds on a POST. If it does not, Notice is null on the post, and the
  assertion passes whatever Login.razor:36 says. Nothing in the test shows that the notice would otherwise be
  there. UNVERIFIED. To settle:
  - at Login.razor:36, change `else if` to a separate `if`;
  - run `dotnet test tests/Envanex.IntegrationTests --filter "FullyQualifiedName~LoginPageTests"`;
  - this test must fail.
- PostLoginForm_WhileSignedIn_ShouldSignInAgain protects the behaviour in its name. Whether it would also fail
  if only `&& HttpMethods.IsGet(...)` were removed depends on whether the form handler still runs after a
  non-throwing NavigateTo (see B2). If it does, the mutated page still signs in, so the test passing is correct.
  UNVERIFIED. To settle: drop that condition at Login.razor:89 and run the same filter.

D3. Nothing is left behind for another class (info).
- The new addresses are used by these tests only. The users are Viewers, created idempotently.
- The one marked account is deleted in `finally` (AuthenticatedShellTests.cs:112-117).
- DemoAccountSeederTests resets identity before and after each test (DemoAccountSeederTests.cs:68-70), so the
  extra Viewers cannot change its user counts.
- With the new wrong-password test, login-page@ reaches at most three failures in a run, under the lockout
  threshold of five.
- The limiters are off in the shared host (EnvanexWebApplicationFactory.cs:49, :54).
- StyleSheetTests has no collection and only reads files.

### E. The comments and the plan: is each statement true of the code?

False, and they must change (see Required changes):
- SignOut.razor:10;
- StyleSheetTests.cs:130, with plan :86;
- app.css:1-3 and :271;
- AuthenticatedShellTests.cs:12-13;
- plan :170.

Inaccurate, but misleading little (low, observations):
- Decision 11 (plan :128-129) quotes the 403 body as "Oturumu kapat". It says "oturumu kapatın"
  (EnvanexAuthenticationEvents.cs:43): the same phrase, in another form.
- The Goal's "changes in three ways" (plan :25-26) leaves out the demo badge, a fourth change in who sees what.
  Decision 9 covers the badge, with its test.
- The Review response says what changed since the first patch is "text, two constants in one test file, one id
  and a few assertions" (plan :319-320). That understates the change. It leaves out one new test (patch :2100)
  and one replaced test: AppStyles_ShouldNameOnlyFilesThatExist (TestResults/7b1.patch:2287) became
  Fonts_ShouldExistAndIncludeTheOneThatEveryPagePreloads (patch :2392). This review covers both.

Checked and true:
- The comments in:
  - App.razor:9-10;
  - AccountActions.razor:2-9;
  - DemoBadge.razor:2-3;
  - MainLayout.razor:4-8 and :79-80;
  - Login.razor:14-19, :80 and :87-88.
- MainLayout.razor:65, against the Blazor error-handling docs: "When an error occurs, the framework applies
  display: block to the element."
- MainLayout.razor.css:1: 768 px is Radzen's "sm", per the research's reading of the Radzen source (RZ7).
- Decision 3's file sizes: 43136 and 29392 bytes (patch :3216, :2641).
- Decision 9: DemoBadge is the only file under Components/ that imports Infrastructure.
- Decision 10: two 7a tests request favicon.png (CookieSessionRevalidationTests.cs:42,
  DemoDisableRevocationTests.cs:46).
- Decision 12: 38 new cases (5 + 5 + 6 + 22); TieTheMessage is new (patch :2162).
- Decision 13: 100 requests per 60 s (Program.cs:60-61).

Runtime claims I cannot check (UNVERIFIED):
- Focus lands on the h1 after a navigation, through FocusOnNavigate under static rendering. MainLayout.razor:10-12,
  app.css:123-124 and AuthenticatedShellTests.cs:140-141 say so. To settle: with JavaScript on, open /sign-out,
  click "Vazgeç" (an enhanced navigation to `/`), then read `document.activeElement` in the console. The plan
  already lists this as "the author's trial only".
- MainLayout.razor:15-16 says the browser moves the focus to `<main>` after the skip link. To settle: Tab to the
  link, press Enter, then check that `document.activeElement.id` is `main-content`.
- MainLayout.razor.css:83 depends on NavLink rendering `aria-current="page"`. To settle: look for that attribute
  in the signed-in HTML of `/`.
- App.razor:9-11: whether the browser uses the preloaded font instead of fetching it again. To settle: on a
  first visit, DevTools shows one request for roboto-latin.woff2, and the console shows no "preloaded but not
  used" warning.
- app.css:8-10 says the fonts are unchanged from the npm package. To settle: run
  `npm pack @fontsource-variable/roboto@5.3.1`, unpack it, and run `git hash-object` on the two wght-normal files.
  They must give the patch's blob ids, 9b0f1416... (latin) and 1ee37693... (latin-ext).
- roadmap :228 says the description of #20 quotes the three runs. To settle: `gh pr view 20 --json body`.

### F. Seams between the commits

- The code part of the patch is exactly the plan's Files list: 37 files, with diff headers from :386 to :3212.
  The 44 Bootstrap files are deleted outside the patch, as step 1 says. The code matches Signatures and Tests to
  add, and the counts agree: 622 + 38 = 660.
- Nothing is implemented outside the plan. The error bar's `role="alert"`, the dialog's `aria-label`, the
  `type="button"` attributes and the un-nested `[open]` rule all belong to the planned restyle of those two
  elements.
- Roadmap leftover (low). The access-denied row (roadmap :222) still closes "PR 7, when the UI gets its second
  screen". The plan gives that gap to 7b4 (plan :69). Rows :209-210 were reworded for the split, but this one
  was not. "PR 7b4" would remove the ambiguity.

## Required changes

1. SignOut.razor:10 says "The one place that signs a user out." That is false.
   SessionCookieValidator.cs:111-115 also signs a user out, and clears the cookie, whenever it rejects a session.
   A later change might hook only this handler, for example an audit entry or a token revocation on sign-out. It
   would then miss that path. Narrow the sentence to the sign-out a user asks for. For example: "The one sign-out
   a user asks for: the button in the shell posts straight to this page's handler; ..."

2. StyleSheetTests.cs:130 says the pattern catches "Hexadecimal and functional colours". Decision 2 says "a test
   holds them to it" (plan :86). The pattern at :131 matches only hexadecimal values, rgb(), rgba(), hsl(),
   hsla(), white and black. Everything else passes: hwb(), lab(), lch(), oklab(), oklch(), color(), color-mix()
   and every other named colour. That includes `lightyellow`, the colour the template's error bar used
   (patch :1351). Do one of these:
   - widen the pattern to the other colour functions and to named colours, allowing `transparent` (app.css:181,
     :220) and `currentColor`;
   - or state exactly what is caught, both in the comment at :130 and in Decision 2.

3. Correct four more statements that the code contradicts. All are text edits.
   - app.css:1-3 makes three claims:
     - the file has three parts;
     - it holds "the few building blocks that more than one page uses";
     - "Whatever belongs to one component lives in that component's .razor.css".

     None holds. The font faces (:8-26) are a fourth part, and they come first. Several blocks serve one
     component only:
     - `.notice*` and `.field`: Login.razor (:27, :38, :48, :52);
     - `.badge*`: DemoBadge.razor;
     - `.icon-button`: MainLayout.razor;
     - `.button-outline`: SignOut.razor:22.

     Either say that the building blocks are meant for more than one page, or move these blocks into their
     components' stylesheets.
   - app.css:271 says "The framework writes this one's text through CSS." The framework renders an empty element.
     The Blazor docs say so: "The ErrorBoundary component renders an empty <div> element using the
     blazor-error-boundary CSS class". The text comes from this stylesheet (:280-282). For example: "The framework
     renders this one empty; the rule below gives it its text."
   - AuthenticatedShellTests.cs:12-13 says "The layout around every page". That was true before this branch.
     Since it, /login, /sign-out, /not-found and /Error have CardLayout. Name the shell around the signed-in
     pages instead.
   - plan :170 lists "landmarks" among what the tests check. They count one `<main>` (PageMarkupTests.cs:48) and
     check its id and tabindex (AuthenticatedShellTests.cs:135-137). Nothing tests the menu's `<nav>` and its
     label, or the `<header>`. This is the table that R5's narrowing rests on. Say "the main landmark", or add
     the test.
