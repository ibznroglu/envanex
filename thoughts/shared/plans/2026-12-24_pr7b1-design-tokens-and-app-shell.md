# Plan: PR 7b1, the app's own look

**Branch:** `feat/pr7b1-design-shell`, from `main` at `ff77d2a`

**Inputs:**

- `thoughts/shared/notes/2026-11-07_pr7-visual-design-decisions.md` ("the visual note"): direction
  B, its values and its constraints, decided by the project owner
- `thoughts/shared/research/2026-11-05_pr7-ui-and-data-architecture.md` ("R3")
- `thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md` ("the 7a plan"), section
  Slicing rationale: what 7a leaves to 7b

## Goal

- Every page that Envanex has today looks like Envanex: Turkish, built on one set of design tokens
  with direction B's values. Bootstrap is gone, and so are the Blazor template's layout and texts.
  The 403 body is not a page yet (Non-goals).
- The pages are the login card, the signed-in shell with its landing page, sign-out, not found and
  error. The reconnect dialog and the error bar follow the same tokens, but nothing can open them
  before 7b2, because no page starts a circuit yet.
- The pages are built for 320 px upwards, for a keyboard and for a browser without JavaScript, and
  their markup gives a screen reader its landmarks, one heading and the tied error message. The
  target is WCAG 2.2 AA. The section What checks the pages says how much of that is shown here, and
  by what.
- Who may sign in or out, and how a session is checked, stay as they are. What the pages show
  changes in four ways:
  - `GET /login` sends a signed-in user to `/`. A user with no role then gets the 403 body, which
    offers the way out.
  - `/login`, `/sign-out`, `/not-found` and `/Error` show a card instead of the shell, so they no
    longer show the signed-in email or a sign-in link.
  - The shell signs out in one POST, without the sign-out page in between.
  - The demo account sees a badge that says what it is.

## Non-goals

- Radzen's theme, script, fonts and components, and any interactive component: 7b2.
- A browser test project: 7b2, with the sign-in flow and the live circuit tests.
- The 403 body (`EnvanexAuthenticationEvents`), the 429 answer, a page for a failed antiforgery
  check and `/status/{code}`: 7b4. The not-found and error pages get their look here, because they
  are the template's pages today. Which failure is answered by which page is 7b4's subject.
- The login card's notice that a session has ended: 7b2 (Decision 8).
- The one-click demo, its password and the demo notice on first arrival: 7b5.
- Seed data: 7b3. The landing page says that the product list comes here.
- The https-redirect warning on the http profile: 7c, with HTTPS and the forwarded headers.
- A dark theme (visual note, decision 6).

## Touches schema? (yes/no — db-reviewer required if yes)

No. No entity, mapping, migration, query or configuration key changes, and no package. No db-review.

## ADR needed? (title, or "no")

No. The pages stay statically rendered, as they are today. The decision that needs an ADR, how the
first interactive page is rendered and authorized, belongs to 7b2. Decisions 1 and 4 also answer
R3's questions 30, 52, 53 and 54, and `CardLayout` answers half of its question 5. They concern the
styles and layouts of one project, can be changed without touching another layer, and are recorded
here, so none of them gets an ADR of its own.

## How 7b is split

The 7a plan foresaw two plans inside 7b. It becomes five pull requests, each with its own short
plan, so that each shows something and can be reviewed in one sitting. The table places what the
roadmap, the visual note and the 7a plan give to 7b.

| Part | What it brings | What it closes |
|---|---|---|
| 7b1 | Tokens, login card, shell, Turkish pages | The look's known gap, except the https-redirect warning (7c) |
| 7b2 | The product grid, the first interactive component. Its invoker comes first, with the conditions that the 7a plan carries for it (section Conditions carried from review): `CanRead` on every call, a token and a deadline per operation, out-of-order `LoadData` results. The Radzen theme built from the same tokens, with the visual note's adaptations and its two checks of the grid, made on test data. The notice that a session has ended. A browser test project: the sign-in flow, the 7a plan's five named live circuit tests, and the browser checks listed under What checks the pages. Radzen's request count, an input to 7c's limiter | The session blocker's live half, the demo disable's live case, the `NotAuthorized` template's gap |
| 7b3 | Turkish seed catalogue, collation, indexes, and the corrections that the known-gaps table asks of the datasource and the unit list | The datasource and unit-list gaps |
| 7b4 | A page for every status, the 429 answer and a failed antiforgery check included; ProblemDetails for every API error | The access-denied gap |
| 7b5 | The one-click demo after the password decision (OQ-1), with its notice on first arrival and the password of an existing demo account; content security policy; README; the empty shell projects; one pass with a screen reader | The rest of the demo blocker, the README and shell-project gaps |

Two things follow from the order:

- 7b2 comes before 7b3 because its grid is expected not to read through the DevExtreme datasource
  (R3 question 15, a leaning). 7b2's plan settles that. If it decides otherwise, the two gaps that
  such a grid would meet move into 7b2: the casing of the selectors, and a sort entry without one.
- The visual note's hosting measurement, with its signal for a usable shell, goes to 7c, which has
  the real host.

## Decisions

1. **Plain CSS on the static pages, no Radzen.** Static pages need nothing that Radzen offers, and
   its Material theme, script and icon font would be loaded for nothing. The tokens are CSS custom
   properties named `--ev-*` in `wwwroot/app.css`. 7b2 maps Radzen's `--rz-*` variables onto them
   (R3 questions 30, 52 and 54).
2. **A colour is written once.** Component stylesheets use tokens only, and a test holds them to it.
   The whole palette of the visual note is defined now, although success and warning are first used
   by later parts, so that its contrast is checked in one place.
3. **The app serves Roboto itself:** two variable `woff2` files, 43 KB and 29 KB, one of them for
   the Latin Extended letters that Turkish needs. They come unchanged from the npm package
   `@fontsource-variable/roboto` 5.3.1 (OFL-1.1; tarball SHA-1
   `098708e36df076b6d8ae26900081e8b14d63c114`), with its licence beside them. The family is named
   `Roboto Variable`, because Radzen's Material theme declares a family `Roboto` of its own. Turkish
   text needs both files, so every page preloads both.
4. **One menu for both widths.** Below 768 px the panel is a drawer: the browser's own `popover`.
   Opening it, Escape and a tap outside need no script. `wwwroot/app.js` only closes it after an
   enhanced navigation, which keeps the layout's elements. On a narrow screen this needs Chrome or
   Edge 114, Safari 17 or Firefox 125, or later. Below 1280 px the email and the sign-out button
   stand at the foot of the menu, as they do in the drawer, because the header can be too narrow for
   them. Both breakpoints are on Radzen's scale.
5. **One-click sign-out.** The shell's button is a form that posts to the sign-out page's existing
   handler, with `_handler=sign-out` and an antiforgery token. A GET still signs nobody out, and the
   page stays, because the 403 body links to it.
6. **The h1 comes after the header in the markup.** `FocusOnNavigate` puts the focus on the h1. With
   the header after it, the next Tab would land on the sign-out button.
7. **The skip link opts out of enhanced navigation** (`data-enhance-nav="false"`), which would
   scroll to the target without moving the focus there. Its address starts with `./`, so it stays a
   path whatever address the request came with.
8. **Login card states.** The visual note leaves them open. They are decided here, or given to a
   part:
   - Failed sign-in: the message is tied to both fields, named in the tab's title, and replaces a
     notice.
   - Already signed in: `GET /login` goes to `/`. For a user with no role that ends at the 403 body.
     `GetLoginPage_WhileSignedIn_ShouldRedirectToHome`, whose user has no role, covers the first
     step, and `CookieAuthPipelineTests` covers the second, with
     `Cookie_AuthenticatedUserWithNoRole_ShouldReturn403WithABodyAndNotTheNotFoundPage`. A POST is
     still a sign-in attempt, whoever sends it.
   - Signed out: the card says so, through `?notice=signed-out`. Anyone can write an address, so the
     page shows only a notice that it knows.
   - Session ended: until 7b2 the card shows its first-load state. The redirect does not say why it
     came, and a guess would greet first-time visitors with it.
   - Request in flight: the browser's own indicator and no script. A double click sends two
     attempts, as it does today.
   - Failed antiforgery check and 429: 7b4. The demo's offer: 7b5.
9. **The demo badge reads 7a's marker claim**, never the address. It informs and does not warn: it
   has its own tokens, an information icon and no alert role (visual note, first constraint). It is
   the first component that uses a type of Envanex.Infrastructure, the constants of
   `DemoAccountMarker`, and it touches neither EF Core nor a `DbContext`.
10. **`favicon.png` keeps its name**, because 7a's session tests request it as a static file.
11. **Four visual choices are not in the drawings.** They are for the human's look. The sign-out
    icon's arrow leaves the door; the board drew it going in, which is the usual icon for signing
    in. The signed-out notice uses the colours of the selected menu item, because the palette has
    none for plain information. The shell's button says "Çıkış yap", as drawn, while the sign-out
    page says "Oturumu kapat" and the 403 body "oturumu kapatın". The drawings show 1280 px and 360
    px; between the two, the account stands at the foot of the menu (Decision 4).
12. **The integration suite's duration.** At the end of 7a its median was 87 s, over ADR 0007's 60 s
    line. The roadmap row now says that its follow-up comes before PR 8. This part adds 44 cases; 28
    of them start no host.
13. **Requests per page.** A first visit makes nine requests where the template made seven:
    Bootstrap goes, `app.js` and the two fonts come. The app's one limiter counts them all, 100 a
    minute for everybody (`src/Envanex.Web/Program.cs:101-109`). It is not touched here. Its limits
    and exemptions are 7c's, and this number is one of their inputs.

## How the change arrives

The change was written and tried outside this pipeline, on the source of `ff77d2a`. The main session
applies it in three steps, so no coder agent runs:

1. `git rm -r -q -- src/Envanex.Web/wwwroot/lib` deletes Bootstrap's 44 files. The patch leaves them
   out, so that it can be read.
2. `git apply --index` applies everything else, from one patch file.
3. The staged tree must then hold `0cbe14ddb27cfc7a0e3c2f3deccd9bcf36abd1c4` as `src/` and
   `fb87b3efba606a67b43f885412bfec4cd277e67b` as `tests/`.

The answer to the branch review arrives in a patch of its own, on top of `177a2de`, by steps 2 and 3
alone. The staged tree must then hold `95b90d93b84beef14ecafe59cf0e92a7d27771d5` as `src/` and
`c568fc6e78427de20bde1e7516727a4a3d12dc6c` as `tests/`. The answer to the re-review arrives the same
way, on top of `d0a5169`. It changes `src/` to `62f420c4cdf730ace1883962182a2bc3e4d18bff` and leaves
`tests/` as it is.

If a check fails after that, the step stops and the patch goes back to its author. Nobody repairs it
on the spot.

The author reports these results from the trial, with SQLite and other stand-ins in place of what
that environment lacks. They are not evidence for the reviewers or the tester, who check the branch
itself:

- The integration tests, without the `Persistence` folder and `RefreshTokenServiceTests`: 514 of 561
  cases passed. The other 47 fail on `main` in the same environment too, so none of them fails
  because of this change. For the answer to the branch review, the tests that render pages ran
  again. What failed there fails on `main` too.
- Each new or extended test was seen to fail when the code it protects was broken (36 changes, one
  at a time).
- In Chrome, axe-core found no WCAG 2.0 to 2.2 A or AA violation on the login card, its error, the
  shell, the open menu, sign-out, not found and error, at 1280 px and at 360 px. Nothing overflowed
  between 320 px and 1920 px, nor with the text at 200 %. After the re-review's answer the shell was
  measured again, every 8 px in that range: at both text sizes nothing in the header overlaps, and
  nothing passes its padding. axe found nothing on the shell at 768 px either.
- With JavaScript off, signing in, the menu and signing out worked.

## What checks the pages

| What | In this part | From 7b2 on |
|---|---|---|
| Language, titles, the main landmark, one heading, its place after the header, the tied error, the skip link's markup and place, both sign-out forms, the tokens' contrast | The tests below | The same tests |
| The menu: its button, Escape, a tap outside, and closing after a navigation | The human's look | Browser tests |
| The keyboard: the skip link comes before the menu and the sign-out button | The human's look | Browser tests |
| The header's items have room beside the heading, at every width from 768 px | The human's look, at full width and at 820 px | Browser tests |
| Where the focus goes: into the page after the skip link, to the heading after a navigation | The author's trial only | Browser tests |
| 320 px, text at 200 %, JavaScript off, axe on every state, contrast and focus ring as rendered (visual note, acceptance checks) | The author's trial only | Browser tests |
| The reconnect dialog and the error bar | Nothing: no page can open them | Browser tests |
| A real screen reader | Nothing: nobody has tried one | The human, once, in 7b5 |

## Phase 1: tokens, login card, shell and pages

### Files

Under `src/Envanex.Web/`:

- `wwwroot/lib/` — deleted: Bootstrap, 44 files
- `wwwroot/app.css` — rewritten: font faces, tokens, base elements, shared building blocks
- `wwwroot/app.js` — created: closes the open menu after an enhanced navigation
- `wwwroot/fonts/roboto-latin.woff2`, `wwwroot/fonts/roboto-latin-ext.woff2`,
  `wwwroot/fonts/LICENSE.txt` — created
- `wwwroot/favicon.png` — replaced by the brand mark
- `Components/App.razor` — modified: `lang="tr"`, font preload, no Bootstrap, `app.js`
- `Components/Layout/MainLayout.razor`, `.razor.css` — rewritten: skip link, menu, header, error bar
- `Components/Layout/NavMenu.razor`, `.razor.css` — deleted; the menu is part of the layout
- `Components/Layout/CardLayout.razor`, `.razor.css` — created: one centred card, for pages outside
  the shell
- `Components/Layout/BrandMark.razor`, `.razor.css` — created
- `Components/Layout/PageHeading.razor` — created: the tab's title and the page's only h1
- `Components/Layout/AccountActions.razor`, `.razor.css` — created: the user's email and the
  sign-out form
- `Components/Layout/DemoBadge.razor` — created
- `Components/Layout/ReconnectModal.razor`, `.razor.css` — modified: Turkish texts, tokens, reduced
  motion; its script and its ids stay
- `Components/Pages/Home.razor` — modified; `Home.razor.css` — created
- `Components/Pages/Login.razor` — modified; `Login.razor.css` — created
- `Components/Pages/SignOut.razor` — modified: `CardLayout`, a way back, the notice in its redirect
- `Components/Pages/NotFound.razor` — modified: Turkish; its message has the id `not-found-message`
- `Components/Pages/Error.razor` — modified: Turkish, without the template's Development block; its
  message has the id `error-message`. `Error.razor.css` — created

Under `tests/Envanex.IntegrationTests/`:

- `Blazor/PageMarkupTests.cs`, `Blazor/StyleSheetTests.cs` — created
- `Blazor/AuthenticatedShellTests.cs`, `Blazor/LoginPageTests.cs`, `Blazor/SignOutPageTests.cs` —
  extended
- `Blazor/CookieAuthPipelineTests.cs`, `Api/AnonymousExemptionTests.cs`,
  `Sessions/CookieSessionRevalidationTests.cs` — the not-found page is recognised by
  `id="not-found-message"`, and in the last of the three the error page by `id="error-message"`,
  instead of the template's English sentences

`docs/roadmap.md` changes with this plan, not with the code. Its row on the look is written so that
it holds before and after the merge; the next part marks 7b1 done, as this one does for 7a.

### Signatures

- `PageHeading`: `[Parameter, EditorRequired] string Title`, `[Parameter] bool HasError`
- `AccountActions`: `[Parameter, EditorRequired] string EmailId`. The layout renders it twice, as
  `nav-user-email` in the header and as `menu-user-email` in the menu; CSS shows one of the two.
- `Login`: `public const string NoticeParameter = "notice"`,
  `public const string SignedOutNotice = "signed-out"`,
  `[SupplyParameterFromQuery(Name = NoticeParameter)] private string? Notice`
- `SignOut`: `public const string FormName = "sign-out"`
- Unchanged: every route, every `[Authorize]`, `[AllowAnonymous]` and `[EnableRateLimiting]`
  attribute, the ids `nav-user-email` and `login-error`, `CookieSignInService` and `Program.cs`
- New ids that tests rely on: `login-notice`, `not-found-message`, `error-message`

### Tests to add

- `PageMarkupTests.Page_ShouldBeTurkishWithOneMainAndOneHeadingThatTheTabRepeats`: five pages,
  signed in where the page asks for it
- `AuthenticatedShellTests`
  - `ShellSignOutButton_ShouldSignOutInOnePostAndLandOnALoginPageThatSaysSo`: posts the hidden
    fields of each of the two rendered forms
  - `GetHome_ShouldShowTheDemoBadgeOnlyToTheAccountThatCarriesTheMarker`
  - `GetHome_ShouldOfferALinkThatSkipsTheMenu`: also that it comes before the menu, and that its
    target is `<main>` and can take the focus
  - `GetHome_ShouldPutTheHeadingAfterTheSignOutButtons`: Decision 6
  - renamed: `GetHome_WhileSignedInAsAnAdministrator_ShouldRenderTheSignedInUsersEmailInTheHeader`
- `LoginPageTests`
  - `PostLoginForm_WithAnInvalidPassword_ShouldTieTheMessageToBothFieldsAndToTheTab`: posted from
    `/login?notice=signed-out`, so the message also has to replace the notice
  - `GetLoginPage_WhileSignedIn_ShouldRedirectToHome`
  - `PostLoginForm_WhileSignedIn_ShouldSignInAgain`
  - `GetLoginPage_ShouldShowANoticeOnlyWhenItKnowsIt`: known, none, unknown
- `SignOutPageTests`
  - extended: `PostSignOutForm_WhileSignedIn_ShouldClearTheAuthCookieAndRedirectToTheLoginPage`,
    which also checks that the redirect names the notice
- `StyleSheetTests`, which read the files and start no host
  - `Colours_ShouldBeWrittenOnlyAsTokens`: hexadecimal colours, eleven colour functions and all
    148 names; `transparent`, `currentColor` and the tokens pass
  - `ColoursIn_ShouldTellAWrittenColourFromAnythingElse`: the control for the test above, six cases
  - `Tokens_ThatAreUsed_ShouldAllBeDefined`
  - `Fonts_ShouldExistAndBePreloadedByEveryPage`
  - `Tokens_ThatMeet_ShouldHaveEnoughContrast`: 19 pairs, 4.5:1 for text and 3:1 for borders

No new host is created, so no developer-local configuration reaches these tests by a new way. Users
are created idempotently under addresses that only these tests use. The one account that carries the
demo marker is deleted by its own test, because every host that boots with the demo off deletes
marked accounts.

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 169 (Application.Tests) and 666 (IntegrationTests: 622 before
  this part, 44 new), each with Failed: 0 and Skipped: 0
- This prints nothing and exits 1:
  `grep -rni --exclude-dir=bin --exclude-dir=obj -e bootstrap -e learn.microsoft.com src/Envanex.Web`
- `git ls-files src/Envanex.Web/wwwroot` prints six files
- Human only, after the code review. He starts the app with `Demo:Enabled=true` and a `Demo:Email`
  that no older account holds, signs in as that demo account, and looks at:
  - at full width: the login card, a wrong password, the shell with the demo badge, sign-out by the
    button and its notice, an address that does not exist, and `/Error`
  - at phone width, 360 px in the browser's device mode: the login card, the shell, and the menu. He
    closes it with its button, with Escape, with a tap outside and by following its link
  - at tablet width, 820 px: the shell, with the email and the sign-out button at the foot of the
    menu
  - with the keyboard, on `/`: Tab reaches the skip link before the menu and the sign-out button

## Pipeline and order

1. This plan and the roadmap's split, committed; then the plan review; then this revision, committed
   with that review (Review response).
2. Bootstrap deleted and the patch applied (How the change arrives), validated; then the code
   commit.
3. The code review of the whole branch, with its `Range:` from `git merge-base main HEAD`. There is
   one phase, so this is the phase's review and the PR-end review in one. Its first round asked for
   changes. The second approved, and found the header too narrow near 768 px. Two commits answer
   each of them, and a third round reads the last answer (Branch review response).
4. The human looks at the pages, then runs `/security-review` and sets its verdict.
5. The last code review and the security review, in one commit; then the tester, once; then `/gate`
   and `/pr`.

No journal entry in this part. 7b gets one entry, after its last part that adds something
interactive, because that is where the new ideas are: render modes, circuits and the invoker.

## Review response

Answers `thoughts/shared/reviews/2026-12-24_feat-pr7b1-design-shell-plan-review.md`, NEEDS_REVISION
on `85545c8`.

| Required change | Answer |
|---|---|
| R1 | How the change arrives, steps 1 to 3 |
| R2 | Files, Signatures and the patch. The first patch had missed both tests, and the author's trial had not run them; it now covers their folder too |
| R3 | Decision 8, its last three items |
| R4 | How 7b is split: the table and the two points under it. What checks the pages. The roadmap's text and its row on the selectors' casing |
| R5 | Goal, What checks the pages, and the last item of Validation |
| R6 | Goal, its last item; Decision 8, its second item |

Of the observations, these are taken up: F4 (Decision 9), F5 and F6 (two comments in the patch), F9
(the error beside a notice, the heading's place, the skip link's target, the preloaded font), F14
and the datasource's order (roadmap), F15 (Decision 11), F16 (ADR), and the split of the error pages
(Non-goals). Two are answered without a change. F12: the broken versions of the trial are enough
for static pages, so no mutation run is scheduled here. F17: Pipeline and order says when 7b's
journal entry comes.

No second plan review runs. What changed since the first is text, two constants in one test file,
one id, one new test, one replaced test and a few assertions. The code review of the whole branch
reads this plan beside the code, and it is asked whether R1 to R6 are met.

## Branch review response

Answers `thoughts/shared/reviews/2026-12-25_feat-pr7b1-design-shell-code-review-branch.md`,
NEEDS_REVISION on `177a2de`. It found R1 to R6 met. Its three required changes are about statements
that the code contradicts, not about what the code does.

| Required change | Answer |
|---|---|
| 1 | The comment in `SignOut.razor` speaks of the sign-out that a user asks for, and names who ends a session that fails its check |
| 2 | The test's pattern is widened, and has a control of its own (Tests to add) |
| 3 | The two comments in `app.css`, the one in `AuthenticatedShellTests`, and the first row of What checks the pages |

Its observations, by its own numbers:

- Taken up in the code: C4 (from 768 px on, the header stays 16 px clear of a heading of any length;
  a long word breaks; on a narrow screen the line of the heading grows with it), C5 (a menu that is
  open while the window grows keeps its close button), C6 (both fonts are preloaded), C7 (Decision
  7), and from D2 the skip link's place and a second h1 of any shape.
- Taken up in the text: the browser floor of C5 (Decision 4), the three inaccurate sentences of E
  (Goal, Decision 11, Review response), and the roadmap row of F.
- Tried by the author, and so a report rather than evidence: both changes that D2 proposes for
  `Login.razor` turn their tests red. In Chrome the heading has the focus after "Vazgeç", `<main>`
  has it after the skip link, `NavLink` renders `aria-current="page"`, and each font is requested
  once, without a preload warning. The two font files are byte for byte the package's.
- Left as they are: the three untested items of D2, because tests for them would gain little; C8,
  for the human's look and 7b2; and R4 (a), because the roadmap does not list the inputs of 7c's
  limiter.

The re-review,
`thoughts/shared/reviews/2026-12-25_feat-pr7b1-design-shell-code-review-branch-r2.md`, is APPROVED
on `d0a5169`. By reading, it found that the answer to C4 had left the demo account's header too
little room near 768 px (its 2.1). The author measured it in Chrome, and so it was: at 768 px the
email had no width, and the button stood 17.5 px past the page's padding. The answer is the second
breakpoint of Decision 4. The review's own idea, a shorter badge, was tried too. It keeps the button
in its place, but at 768 px it leaves the email two letters, and none with the text at 200 %.

Of the re-review's precisions, `SignOut.razor` takes up two: its comment now speaks of a browser
session, and of the 403 body. The others stay as they are. The review calls each of them true in its
context, and what the colour test would miss occurs in no stylesheet today.

## Rollback notes

Revert the squash commit. There is no migration, no configuration key and no package to undo.
