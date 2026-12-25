# Plan: PR 7b1b, the visual identity

**Branch:** `feat/pr7b1b-visual-identity`, from `main` at `7d4a276`

**Inputs:**

- `thoughts/shared/notes/2026-12-25_visual-identity.md` ("the identity note"): logo 3 and direction A,
  decided by the project owner
- `thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md` ("the 7b1 plan"): the ground
  that this part stands on

## Goal

- Every page that Envanex has today carries the identity note's look: the logo, Sofia Sans, yellow, black
  and white. The cream page, the petrol green, Roboto's files and the shadowed cards are gone.
- The login page says what the app is: beside the form, or above it on a narrow screen, stands a sentence
  with shelves of product labels under it. A wide and high window has room for two shelves, others for
  one, and a narrow and low one for none.
- The shell is one bar. Its menu had one item, the page that the user is on, so it goes until there is a
  second page to go to.
- Everything else stays as it is: every route, every attribute that guards a page, the sign-in, the
  sign-out, the session checks, and which user sees which page.
- Beside the look, the pages say three things differently. The login page has the sentence, the example
  products and a link to the source code, in place of "Stok ve envanter yönetimi". The shell has no menu.
  The demo account reads "Demo hesabı, salt okunur" instead of "Demo · salt okunur".

## Non-goals

- The product list, its search field, and the grey column with the selected product's label: 7b2. The
  landing page still says that the list comes here.
- "Demoyu aç" on the login page: 7b5, with the password decision (OQ-1). The drawing shows it; nothing on
  the page pretends to do it.
- The 403 body, the 429 answer and a page for every status: 7b4, on this part's message layout.
- Sofia Sans Condensed, for the codes of a list: 7b2 adds its files with the list.
- The reconnect dialog's own layout and motion: 7b2, which brings the first circuit. No page can show it
  before that. Here it only takes the new tokens.
- Printing a label: in no plan (identity note).
- A dark theme.

## Touches schema? (yes/no — db-reviewer required if yes)

No. No entity, mapping, migration, query or configuration key changes, and no package. No db-review.

## ADR needed? (title, or "no")

No. It replaces styles, layouts and one ornament of the web project, and can be undone in one commit.

## Decisions

1. **The light lane, although this is a `feat`.** CLAUDE.md gives that lane to small docs, fix and chore
   PRs without a schema change or new public behaviour, and this part is neither small nor without new
   behaviour. It takes the lane under the owner's delegation of 2026-12-22 (on record in the plan of PR
   7a), which asks for a faster process at the same quality: the owner chose the look, and no rule, route
   or permission moves. What a plan review would weigh, above all that Decisions 2 and 3 change two
   decisions of the 7b1 plan, falls to the code review of the whole branch, which reads this plan beside
   the code. The security review, the tester, `/gate` and `/pr` run as always.
2. **The token names stay where their meaning stays,** so that 7b2 maps Radzen's variables onto them as
   planned. `--ev-brand`, `--ev-on-brand` and `--ev-font-label` are new. The sixteen that nothing uses are
   gone: the card's surface, radius and shadow, the thin line, the title's colour, the pressed button, the
   pill's radius, the tint of the primary colour, the border of a danger notice, and all of success,
   warning and the demo's own. The 7b1 plan's Decision 2 defined the whole palette up front. Now the part
   that needs a token brings it back, with its contrast pair.
3. **The text face is preloaded by every page, the label face by the two layouts that use it.** Both come
   unchanged from the npm packages `@fontsource-variable/sofia-sans` and
   `@fontsource-variable/sofia-sans-extra-condensed` 5.3.1 (OFL-1.1), two files each: 59 KB and 59 KB,
   where Roboto had 73 KB. Nothing preloads the label face's second file, Latin Extended: only the error
   page's title has a letter of it, the ş, and that page fetches it. This replaces the 7b1 plan's Decision
   3, by which every page preloads every font file.
4. **Two fallback faces keep the text in place until the fonts arrive.** They are the system's own Arial,
   scaled to the width of each face. Without the second one, a product code in Arial is half as wide
   again, takes two lines, and makes its label a third taller until the font arrives. Android has no Arial,
   so Roboto stands in there, and fits less closely.
5. **The shelf label is a component, `ShelfLabel`, with a real barcode.** The login page shows ten
   examples, and 7b2 shows the selected product with the same component. The barcode is Code 128, code
   set B, drawn as SVG by a small class of ours: 107 symbols and a check digit do not need a package. A
   product's code may hold a capital that code set B does not have, such as Ç; such a label shows no
   barcode.
6. **No inline style.** The label sizes its code by a class, from the code's length, and measures itself
   in container units. 7b5's content security policy can then refuse inline styles. A code that is too
   wide for its size, such as one full of W, takes a second line, and a long price takes its room from
   the barcode.
7. **The example shelves are hidden from assistive technology.** They are a picture made of text. A screen
   reader would read ten products before it reaches the form.
8. **Lengths are in rem, and the width breakpoints in em,** 48 and 64. A reader who sets a larger text
   size in the browser gets the layout that has room for it. The two breakpoints in px and the popover of
   the 7b1 plan's Decision 4 go with the menu, and `wwwroot/app.js` with them. The login page's sentence
   and the message pages' titles follow the window's width instead. At 1280 px they still grow twofold
   when the reader zooms to 200 % or doubles the browser's text (WCAG 2.2, 1.4.4 and its failure F94).
   A phone held sideways shows the login form beside the sentence, so that the form is in the first
   screen. That rule asks for a coarse pointer, because zoomed text makes a low window on a desktop too.
9. **`favicon.png` keeps its name** (the 7b1 plan's Decision 10).
10. **The browser floor is lower than 7b1's.** Container units need Chrome or Edge 105, Safari 16 or
    Firefox 110. An older browser shows the pages without the labels' proportions.
11. **Requests per page.** A first visit makes nine requests, as with 7b1; the shell makes eight and the
    error page ten. Roboto's two files and `app.js` went, Sofia Sans's two files and the label face's
    first one came. The number is an input for the limiter in 7c, as in the 7b1 plan's Decision 13.

## How the change arrives

As in 7b1, the change was written and tried outside this pipeline, on the source of `7d4a276`. The main
session applies it from one patch file, documents and code in two commits, so no coder agent runs. The
answer to the branch review arrives in the same way, from a second patch file and in two more commits. The
staged trees must then be these:

- The code: `src/` is `71c86965afc95fd7b14bd7c7e3a6b12ccc25eb37`, `tests/` is
  `2c2bb6c92b58d12c7287866bc3b63e6b714824c8`
- The answer: `src/` is `6eed203d7920060ca4dd1559d5ba2343d18f5188`, `tests/` is
  `91291a9b39076072bba52b8c7ca6a20701bf16a6`

If a check fails after that, the step stops and the patch goes back to its author. Nobody repairs it on
the spot.

The author reports these results from the trial, with SQLite and other stand-ins in place of what that
environment lacks. They are not evidence for the reviewers or the tester, who check the branch itself:

- The tests that render pages or read the stylesheets, with the anonymous exemptions, the login limiter
  and the security headers: 102 of 102 passed.
- 40 faults were put into the new code, one at a time. Each made at least one of these tests fail. The one
  that the branch review names is among them.
- In Chrome, seven states (login, its error, its signed-out notice, the shell with the demo account,
  sign-out, not found, error) at every 8 px from 320 to 1920 px, each at two window heights and with the
  browser's text size at 16 and at 32 px: nothing passes its box or the window, and nothing overlaps.
  axe-core finds no violation of WCAG 2.0 to 2.2 A and AA or of its best practices at 360, 820 and
  1280 px.
- In Chrome with touch, at 13 sizes of phones and tablets from 568 × 320 to 820 × 1180: nothing passes its
  box there either. On a phone held sideways the sign-in button is in the first screen, as long as no
  error stands above the form.
- In WebKitGTK 2.52.6, which has Safari's engine, the same states from 320 to 1920 px, in wider steps and
  at 16 px: nothing passes its box or overlaps there either, and signing in and out work. Firefox was not
  tried.
- Impeccable's checker (4.13.20) reports nothing on these pages at 1440 px and at 390 px. As a control,
  on 7b1's login page it reports the cream page.
- With JavaScript off, signing in and signing out work. With the keyboard, every stop shows its ring, and
  the skip link is the first stop in the shell and leads into the page.

## What checks the pages

| What | In this part | From 7b2 on |
|---|---|---|
| Language, titles, the main landmark, one heading and its place, the tied error, the skip link, the sign-out form, the hidden shelves, the label and its barcode, the tokens' contrast, the fonts | 7b1's tests and the ones below | The same tests |
| The look at full width, at 820 px and at 360 px; a phone held sideways; 200 % zoom; the skip link by keyboard | The human's look | Browser tests |
| 320 px, large text, JavaScript off, axe on every state | The author's trial only | Browser tests |
| A real screen reader | Nothing | The human, once, in 7b5 |

## Phase 1: the identity on every page

### Files

Under `src/Envanex.Web/`:

- `wwwroot/app.css` — rewritten: the four font faces and two fallbacks, the tokens, the base elements, the
  building blocks
- `wwwroot/app.js` — deleted
- `wwwroot/fonts/` — Roboto's two files deleted; `sofia-sans-latin.woff2`, `sofia-sans-latin-ext.woff2`,
  `sofia-sans-extra-condensed-latin.woff2` and `sofia-sans-extra-condensed-latin-ext.woff2` created;
  `LICENSE.txt` replaced by Sofia Sans's
- `wwwroot/favicon.png` — replaced
- `Components/App.razor` — modified: the text face's preloads, the theme colour, no `app.js`
- `Components/Labels/Code128.cs`, `Components/Labels/ShelfLabel.razor`, `.razor.css` — created
- `Components/Layout/LoginLayout.razor`, `.razor.css` — created: the shelves and the form
- `Components/Layout/MessageLayout.razor`, `.razor.css` — created, in place of `CardLayout.razor` and
  `.razor.css`, which are deleted
- `Components/Layout/LabelFontPreload.razor` — created
- `Components/Layout/MainLayout.razor`, `.razor.css` — rewritten: skip link, bar, error bar
- `Components/Layout/AccountActions.razor`, `.razor.css` — modified: rendered once, so without its
  parameter
- `Components/Layout/BrandMark.razor`, `.razor.css`, `Components/Layout/DemoBadge.razor` — modified;
  `DemoBadge.razor.css` — created
- `Components/Layout/ReconnectModal.razor.css` — modified: tokens
- `Components/Pages/Login.razor` — modified: its layout, its two icons, one sentence less, one class
  less; `Login.razor.css` — deleted
- `Components/Pages/SignOut.razor`, `NotFound.razor`, `Error.razor` — modified: their layout's name;
  `Error.razor.css` — modified
- `Components/Pages/Home.razor`, `.razor.css` — modified: the sentence without its card

Under `tests/Envanex.IntegrationTests/Blazor/`:

- `Code128Tests.cs`, `ShelfLabelTests.cs` — created
- `AuthenticatedShellTests.cs`, `LoginPageTests.cs`, `PageMarkupTests.cs`, `StyleSheetTests.cs` — modified

Documents, in a commit of their own: this plan, the identity note, a pointer to it in the note of
2026-11-07, and `docs/roadmap.md`.

### Signatures

- `Code128`: `public sealed record Code128(string Path, int Width)`, `static Code128? TryCreate(string text)`
- `ShelfLabel`: `[Parameter, EditorRequired] string Code, Name, Unit, Price`
- `AccountActions`: its parameter `EmailId` is gone, and the id `menu-user-email` with it; the id
  `nav-user-email` stays
- Unchanged: every route, every `[Authorize]`, `[AllowAnonymous]` and `[EnableRateLimiting]` attribute,
  every id that a test relies on, `CookieSignInService` and `Program.cs`

### Tests

- `Code128Tests`
  - `TryCreate_ShouldDrawTheBarsThatAnotherImplementationDraws`: eleven texts, which between them draw
    every symbol that code set B can
  - `TryCreate_WithoutTheCharacters_ShouldDrawNothing`: a Turkish capital, a control character, nothing
- `ShelfLabelTests`, which render the label alone
  - `Code_OfAnyLength_ShouldBeSetInItsSize`: 12, 13, 14 and 15 characters
  - `Label_WithACodeThatHasNoBarcode_ShouldStillShowTheProduct`
  - `Label_ShouldDrawTheBarcodeOfItsCode`
- `LoginPageTests.GetLoginPage_ShouldHideTheShelvesFromAScreenReader`
- `PageMarkupTests.Page_ShouldPreloadTheFacesThatItsTextIsSetIn`: five pages
- `StyleSheetTests`
  - `Fonts_ShouldExistAndBePreloaded`, in place of `Fonts_ShouldExistAndBePreloadedByEveryPage`
  - `Layouts_ThatSetATitleInTheLabelFace_ShouldPreloadIt`
  - `ThemeColour_ShouldBeTheBrandColour`: the one colour that is written twice
  - `Tokens_ThatMeet_ShouldHaveEnoughContrast`: 12 pairs, for 19
- `AuthenticatedShellTests`, for one form and a bar in place of two forms and a menu:
  `ShellSignOutButton_ShouldSignOutInOnePostAndLandOnALoginPageThatSaysSo`,
  `GetHome_ShouldOfferALinkThatSkipsTheBar`, `GetHome_ShouldPutTheHeadingAfterTheSignOutButton`,
  `GetHome_ShouldShowTheDemoBadgeOnlyToTheAccountThatCarriesTheMarker`

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 169 (Application.Tests) and 686 (IntegrationTests: eight cases gone,
  28 new), each with Failed: 0 and Skipped: 0
- This prints nothing and exits 1:
  `grep -rniE --exclude-dir=bin --exclude-dir=obj -e roboto-latin -e cardlayout -e 'app\.js' src/Envanex.Web`
- `git ls-files src/Envanex.Web/wwwroot` prints seven files
- Human only, after the code review, signed in as the demo account: the login page, a wrong password, the
  shell, sign-out and its notice, an address that does not exist and `/Error`, at full width, at 820 px
  and at 360 px; the login page on a phone held sideways, in the browser's device mode; the address that
  does not exist at 200 % zoom; and with the keyboard on `/`, that the skip link is the first stop in the
  page

## Pipeline and order

1. The documents in one commit; the code in a second one.
2. The code review of the whole branch, with its `Range:` from `git merge-base main HEAD`. Its answer in
   two more commits, the mutation proof that it asks for (`/mutate`), and the re-review.
3. The human looks at the pages, then runs `/security-review` and sets its verdict.
4. The reviews in one commit; then the tester, once; then `/gate` and `/pr`.

No journal entry in this part (the 7b1 plan, Pipeline and order).

## Branch review response

Answers `thoughts/shared/reviews/2026-12-25_feat-pr7b1b-visual-identity-code-review-branch.md`,
NEEDS_REVISION on `ed007e8`.

| Required change | Answer |
|---|---|
| 1, the barcode test | `Widths` demands that the path is made of bars alone, that the first one starts at 0, and that a space stands between each two. The proof, a `/mutate` run on the commit with this answer, is pending here. The re-review reads it in `TestResults/feat-pr7b1b-visual-identity/mutations/M1-spaces-as-bars.txt` |
| 2, the login page's h1 | The canvas sets "Giriş yap" in the text face, as the page does. The note was too wide, and now names what the label face sets |

Its observations, by its own numbers:

- Taken up in the code: F3 (Decision 3), F4 (Decision 8), F10 (a test reads the preloads of five rendered
  pages), F13, and from F14 the outline button and the border of a notice.
- Taken up in the text: F5 (the note's section for 7b2), F6, F7, F8, F9 (Decision 11), F11 (Decision 4;
  bold letters stay synthesised until the font arrives), F12, and from F14 the note's word about round
  corners.
- Left as it is: F15. The two packages' licence files differ in one place, the name of an italic file that
  this project does not ship. The copyright statement is the same.

While answering, the author found two more things. On a phone held sideways the login page's first screen
had no form (Decision 8). And the not-found page asked for the label face's second file because of ı, a
letter that the file does not have: `app.css` named the two files in the opposite order to the packages'
own.

## Rollback notes

Revert the squash commit. There is no migration, no configuration key and no package to undo.
