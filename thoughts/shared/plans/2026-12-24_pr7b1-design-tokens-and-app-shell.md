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
  error. The reconnect dialog and the error bar follow the same tokens.
- They work from 320 px upwards, without JavaScript, by keyboard and with a screen reader, to
  WCAG 2.2 AA.
- Who may sign in, how a session is checked and what each page may show stay exactly as they are.

## Non-goals

- Radzen's theme, script, fonts and components, and any interactive component: 7b2.
- A browser test project: 7b2, with the sign-in flow and the live circuit tests.
- The 403 body (`EnvanexAuthenticationEvents`), the 429 answer, a page for a failed antiforgery
  check and `/status/{code}`: 7b4.
- The one-click demo, its password and the demo notice on first arrival: 7b5.
- Seed data: 7b3. The landing page says that the product list comes here.
- The https-redirect warning on the http profile: 7c, with HTTPS and the forwarded headers.
- A dark theme (visual note, decision 6).

## Touches schema? (yes/no — db-reviewer required if yes)

No. No entity, mapping, migration, query or configuration key changes, and no package. No db-review.

## ADR needed? (title, or "no")

No. The pages stay statically rendered, as they are today. The decision that needs an ADR, how the
first interactive page is rendered and authorized, belongs to 7b2.

## How 7b is split

The 7a plan foresaw two plans inside 7b. It becomes five pull requests, each with its own short
plan, so that each shows something and can be reviewed in one sitting. Nothing that the roadmap or
the 7a plan gives to 7b is dropped.

| Part | What it brings | What it closes |
|---|---|---|
| 7b1 | Tokens, login card, shell, Turkish pages | The look's known gap |
| 7b2 | The product grid: the first interactive component, the invoker that checks `CanRead` on every call, the Radzen theme built from the same tokens, a browser test project with the sign-in flow and the 7a plan's five named live circuit tests | The session blocker's live half, the demo disable's live case, the `NotAuthorized` template's gap |
| 7b3 | Turkish seed catalogue, collation, indexes, and the corrections that the known-gaps table asks of the datasource and the unit list | The datasource and unit-list gaps |
| 7b4 | A page for every status, the 429 answer and a failed antiforgery check included; ProblemDetails for every API error | The access-denied gap |
| 7b5 | One-click demo after the password decision (OQ-1), content security policy, README, the empty shell projects | The rest of the demo blocker, the README and shell-project gaps |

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
   `Roboto Variable`, because Radzen's Material theme declares a family `Roboto` of its own.
4. **One menu for both widths.** Below 768 px, the one breakpoint, the panel is a drawer: the
   browser's own `popover`. Opening it, Escape and a tap outside need no script. `wwwroot/app.js`
   only closes it after an enhanced navigation, which keeps the layout's elements.
5. **One-click sign-out.** The shell's button is a form that posts to the sign-out page's existing
   handler, with `_handler=sign-out` and an antiforgery token. A GET still signs nobody out, and the
   page stays, because the 403 body links to it.
6. **The h1 comes after the header in the markup.** `FocusOnNavigate` puts the focus on the h1. With
   the header after it, the next Tab would land on the sign-out button.
7. **The skip link opts out of enhanced navigation** (`data-enhance-nav="false"`), which would
   scroll to the target without moving the focus there.
8. **Login card states.** An error is tied to both fields and named in the tab's title. A signed-in
   user who opens `/login` goes to `/`; a POST is still a sign-in attempt, whoever sends it. After a
   sign-out the card says so, through `?notice=signed-out`. Anyone can write an address, so the page
   shows only a notice that it knows.
9. **The demo badge reads 7a's marker claim**, never the address. It informs and does not warn: it
   has its own tokens, an information icon and no alert role (visual note, first constraint).
10. **`favicon.png` keeps its name**, because 7a's session tests request it as a static file.
11. **One difference from the drawings:** the sign-out icon's arrow leaves the door. The board drew
    the arrow going in, which is the usual icon for signing in.
12. **The integration suite's duration.** At the end of 7a its median was 87 s, over ADR 0007's 60 s
    line. The roadmap row now says that its follow-up comes before PR 8. This part adds 37 cases; 22
    of them start no host.
13. **Requests per page.** A first visit makes nine requests where the template made seven:
    Bootstrap goes, `app.js` and the two fonts come. The app's one limiter counts them all, 100 a
    minute for everybody (`src/Envanex.Web/Program.cs:101-109`). It is not touched here. Its limits and
    exemptions are 7c's, and this number is one of their inputs.

## How the change arrives

The change was written and tried outside this pipeline, on the source of `ff77d2a`, with SQLite in
place of SQL Server. It arrives as one patch, which the main session applies, so no coder agent
runs. `git write-tree` must then give the tree that the patch was made from. If a check fails after
that, the step stops and the patch goes back to its author; nobody repairs it on the spot.

The author reports these results from that trial. They are not evidence for the reviewers or the
tester, who check the branch itself:

- Of the integration tests, the `Blazor` folder, `AnonymousExemptionTests` and
  `LoginRateLimiterTests` passed, and each new or extended test was seen to fail when the code it
  protects was broken (19 changes, one at a time).
- In Chrome, axe-core found no WCAG 2.0 to 2.2 A or AA violation on the login card, its error, the
  shell, the open menu, sign-out, not found and error, at 1280 px and at 360 px. Nothing overflowed
  between 320 px and 1920 px, nor with the text at 200 %.
- With JavaScript off, signing in, the menu and signing out worked.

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
- `Components/Pages/Error.razor` — modified: Turkish; `Error.razor.css` — created

Under `tests/Envanex.IntegrationTests/`:

- `Blazor/PageMarkupTests.cs`, `Blazor/StyleSheetTests.cs` — created
- `Blazor/AuthenticatedShellTests.cs`, `Blazor/LoginPageTests.cs`, `Blazor/SignOutPageTests.cs` —
  extended
- `Blazor/CookieAuthPipelineTests.cs`, `Api/AnonymousExemptionTests.cs` — the not-found page is
  recognised by `id="not-found-message"` instead of the template's English sentence

`docs/roadmap.md` changes with this plan, not with the code. Its row on the look is written so that it
holds before and after the merge; the next part marks 7b1 done, as this one does for 7a.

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

### Tests to add

- `PageMarkupTests.Page_ShouldBeTurkishWithOneMainAndOneHeadingThatTheTabRepeats`: five pages,
  signed in where the page asks for it
- `AuthenticatedShellTests`
  - `ShellSignOutButton_ShouldSignOutInOnePostAndLandOnALoginPageThatSaysSo`: posts the hidden
    fields of each of the two rendered forms
  - `GetHome_ShouldShowTheDemoBadgeOnlyToTheAccountThatCarriesTheMarker`
  - `GetHome_ShouldOfferALinkThatSkipsTheMenu`
  - renamed: `GetHome_WhileSignedInAsAnAdministrator_ShouldRenderTheSignedInUsersEmailInTheHeader`
- `LoginPageTests`
  - `PostLoginForm_WithAnInvalidPassword_ShouldTieTheMessageToBothFieldsAndToTheTab`
  - `GetLoginPage_WhileSignedIn_ShouldRedirectToHome`
  - `PostLoginForm_WhileSignedIn_ShouldSignInAgain`
  - `GetLoginPage_ShouldShowANoticeOnlyWhenItKnowsIt`: known, none, unknown
- `SignOutPageTests`
  - extended: `PostSignOutForm_WhileSignedIn_ShouldClearTheAuthCookieAndRedirectToTheLoginPage`, which
    also checks that the redirect names the notice
- `StyleSheetTests`, which read the files and start no host
  - `Colours_ShouldBeWrittenOnlyAsTokens`
  - `Tokens_ThatAreUsed_ShouldAllBeDefined`
  - `AppStyles_ShouldNameOnlyFilesThatExist`
  - `Tokens_ThatMeet_ShouldHaveEnoughContrast`: 19 pairs, 4.5:1 for text and 3:1 for borders

No new host is created, so no developer-local configuration reaches these tests by a new way. Users
are created idempotently under addresses that only these tests use. The one account that carries the
demo marker is deleted by its own test, because every host that boots with the demo off deletes
marked accounts.

Not covered by a test in this part: the menu's opening and closing, where the focus really goes, and
the look itself. They need a browser, which 7b2's test project brings. Until then the human looks at
the pages (below).

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 169 (Application.Tests) and 659 (IntegrationTests: 622 before
  this part, 37 new), each with Failed: 0 and Skipped: 0
- `grep -rni --exclude-dir=bin --exclude-dir=obj -e bootstrap -e learn.microsoft.com src/Envanex.Web`
  prints nothing (exit 1)
- `git ls-files src/Envanex.Web/wwwroot` prints six files
- Human only: he runs the app and looks at the login card, a wrong password, the shell, sign-out by the
  button and a page that does not exist, at full width and at phone width

## Pipeline and order

1. This plan and the roadmap's split, committed; then the plan review.
2. The patch, applied and validated; then the code commit.
3. The code review of the whole branch, with its `Range:` from `git merge-base main HEAD`. There is
   one phase, so this is the phase's review and the PR-end review in one.
4. The human looks at the pages, then runs `/security-review` and sets its verdict.
5. The three review files, the plan review included, in one commit; then the tester, once; then
   `/gate` and `/pr`.

No journal entry in this part. 7b gets one entry, after its last part that adds something
interactive, because that is where the new ideas are: render modes, circuits and the invoker.

## Rollback notes

Revert the squash commit. There is no migration, no configuration key and no package to undo.
