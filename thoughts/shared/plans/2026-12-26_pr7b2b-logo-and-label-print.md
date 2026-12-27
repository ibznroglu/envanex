# Plan: PR 7b2b, the logo's two colours and the label on paper

**Branch:** `feat/pr7b2b-logo-and-label-print`, from `main` at `af62a24`

**Inputs:**

- `thoughts/shared/notes/2026-12-25_visual-identity.md` ("the identity note"), sections The logo and The label on
  paper: both decided by the project owner on 2026-12-26, and the ground of the tab's icon on 2026-12-27
- `thoughts/shared/plans/2026-12-25_pr7b2-product-list.md` ("the 7b2 plan") and the last reviews of that part

## Goal

- The logo's two triangles have a colour each: brick red for stock going out, cobalt blue for stock coming in. So has
  the pair wherever it stands on its own: as the tab's icon, which is a white square now, and in the window for a lost
  connection.
- "Etiketi yazdır" stands beside "Kodu kopyala", in the panel beside the list and on a product's page. It prints that
  product's shelf label and nothing else, with a barcode that a scanner can read or with none.
- Everything else stays as it is: every route, every permission, every call to the server.

## Non-goals

- Several labels at once, a choice of sizes, a preview of our own: in no plan.
- The two colours on movements of stock: PR 10.
- What the window for a lost connection says: 7b4 (identity note).
- The label on the screen: it looks as before.
- A code that is too wide for its line. The sizes are for ordinary letters (`ShelfLabel.razor`). Some codes of up to 20
  characters that are nearly all W and M take a second line, on the screen as well, and a longer code of wide letters
  can take more than two. On a roll such a label can be taller than its paper. What does not fit goes on to a second
  label then, and in Chrome the margins of the print dialog can cut the price there. PR 7b4 closes this (roadmap, Known
  gaps).

## Touches schema? (yes/no — db-reviewer required if yes)

No. No entity, mapping, migration, query or configuration key changes, and no package. No db-review.

## ADR needed? (title, or "no")

No. It changes styles and one script of the web project, and can be undone in one commit.

## Decisions

1. **The light lane, although this is a `feat`.** CLAUDE.md gives that lane to small docs, fix and chore PRs without a
   schema change or new public behaviour. This part is small and has no schema change, but a button that prints is new
   behaviour. It takes the lane as 7b1b did (Decision 1 of that plan), under the owner's delegation of 2026-12-22, which
   asks for a faster process at the same quality: the owner asked for both things and chose the colours, and no rule,
   route or permission moves. What a plan review would weigh falls to the code review of the whole branch, which reads
   this plan beside the code. The security review, the tester, `/gate` and `/pr` run as always.
2. **Two tokens, named for what they mean:** `--ev-stock-out` and `--ev-stock-in`, so that PR 10 can use them.
   A browser that shows a page in its reader's own colours (forced colours) leaves a drawing the colours that it names,
   and cobalt on a black page has a contrast of 2 to 1. So both tokens are the text's colour there.
3. **The page prints itself.** The label is on the page already, so printing it needs no request, route or window. While
   `data-print` is on the page, `app.css` leaves the label on the paper and nothing else. Before that and after it,
   printing the page in the browser's own way stays as it was.
4. **The page is ready for the paper until its reader is back on it.** Neither the end of `print()` nor `afterprint`
   says for sure that the dialog is closed. On Android, Chrome before version 151 did both at once and laid the page out
   for the paper after that, once more for every change in the dialog (`print_render_frame_helper.cc`,
   `PrintingContext.java` and `PrintingControllerImpl.java`, read at 150.0.7871.323). So the script waits for a sign of
   the reader: the focus, the pointer or a key. Another click on the button ends the wait too. Until then the browser's
   own menu prints the label as well. That takes a browser which does not give the page its focus back, and a reader who
   goes from the dialog to the menu without touching the page.
5. **A PDF is named after the product.** A browser offers the page's title as the file's name, so the title is the
   product's code for that time. Blazor writes the title and holds on to the texts in it, so the script changes those
   texts and puts no new one in their place.
6. **The printer's paper decides on the size,** and the app names none. The page's `body` is as large as the paper, and
   the label goes by that as by a container: its width, its height and the line to cut along. Media queries and `vh`
   would not do, because WebKit answers them for the window and not for the paper.
7. **The bars have a width of their own on paper,** 0.25 mm for the thinnest: two dots of a label printer with 203 dots
   to the inch. The width stands in the drawing's own `width` attribute, so there is still no inline style. Both ends
   keep 2.5 mm empty, the ten modules that a scanner needs. Where the whole barcode has no room for that there is none,
   because one that is cut or squeezed is not read, or read wrong.
8. **The two buttons are as wide as the label, side by side, as in the drawing.** Where half of that is too narrow for a
   button they stand one below the other.
9. **The tab's icon is a white square with round corners.** On yellow the owner found that the two colours do not look
   right. On white both have their best contrast, and the square can be told from a dark row of tabs. The corners are
   transparent, and the file keeps its name and size of 64 px.

## What 7b2's last reviews left open

| Observation | Where it goes |
|---|---|
| Code review r2, O2: the focus, when a product comes late while the window for a lost connection is open | 7b4, with that window |
| Code review r2, O4: the focus, when a read fails that began in the grid | 7b4 |
| Code review r2, O7: whether `FocusOnNavigate` moves the focus when a static page loads | Settled: it does, by its source at v10.0.16 (`FocusOnNavigate.ts`) |
| Db-review, O1 and O2: the last key of an order, and the search, under another collation | 7b3's plan |
| Db-review, O3 and O4: three tests, and `AsNoTracking` in the seeder | 7b3 |
| Db-review, O5: what the sample catalogue's switch does while it is on | 7c, which turns it on |

The other observations are taken up in #23 or ask for nothing.

## How the change arrives

As in 7b1b, the change was written and tried outside this pipeline, on the source of `af62a24`. The main session applies
it from one patch file, the documents and the code in two commits, so no coder agent runs. If a check fails after that,
the step stops and the patch goes back to its author. Nobody repairs it on the spot. An answer to a review arrives the
same way: the code in one commit, the documents with that review in another.

The author reports these results from the trial, with SQLite and other stand-ins in place of what that environment
lacks. They are not evidence for the reviewers or the tester, who check the branch itself:

- All browser tests passed, three runs in a row, and so did the integration tests that render a page or read a
  stylesheet.
- Things in the change were broken on purpose, one at a time. The tests noticed all but a few. Those only change how a
  long unit and a long code's price stand in their line, or show in Safari's engine alone.
- Chrome 158 printed the label into PDF files, and a decoder read them back as a printer of 203, 300 and 600 dots to
  the inch would draw them. On a roll of 100 by 50 mm the barcode of every code from 5 to 20 characters was read. With
  bars that follow the label's width, as they do on the screen, some codes of 16 and more characters were not read at
  203 dots, and one was read as another text.
- On that roll every product of the sample catalogue has its barcode, except the one with a code of 25 characters,
  which has none on the screen either. On a roll of 80 by 40 mm four products have none, and on one of 58 by 40 mm
  most have none.
- Eight products with short and long texts were printed on 15 papers, from A4 to 40 by 30 mm: one page each. Only a
  code of twelve letters that are all W and M takes two lines, and on most of the rolls a second page. A code of 50
  characters that takes two lines took one page on each paper too, with a name and a unit of 200 and the highest price.
- In a real window the print dialog stood open over the list for 100 s. The page went on at once after it, without a
  reload.
- WebKitGTK 2.52.6, which has Safari's engine, printed the label alone too, whole and on one page: on a sheet, with the
  line, and without it on rolls from 100 by 50 to 40 by 30 mm. Firefox and a real phone were not tried.
- Every page was compared with 7b2's at 1440, 820 and 390 px, pixel by pixel. Only the two triangles and the two
  buttons differ, and on the error page the number of the request.
- The old icon and the new one stood side by side in Chrome's row of tabs, light and dark.

## What checks the pages

| What | By |
|---|---|
| The label alone on the paper, its place and its size, on a sheet and on three rolls | `Label_OnPaper_ShouldFillARoll_AndHaveItsRealSizeInTheCornerOfASheet` |
| A whole barcode with its empty ends or none, for short and long codes and prices, on those papers and a smaller roll | `Label_OnAnyPaper_ShouldFitItWithAWholeBarcodeOrNone` |
| The page and its title while a dialog is open, and after it | `PrintButton_ShouldKeepTheLabelOnThePaperUntilItsReaderIsBack`, `PrintButton_ShouldGiveThePageBackAtAnySignOfItsReader` |
| The width of the bars on a host with a Turkish culture | `Label_OnAHostWithATurkishCulture_ShouldNameTheWidthOfItsBarsAsABrowserReadsIt` |
| The triangles in a reader's own colours | `Triangles_InTheReadersOwnColours_ShouldHaveTheColourOfTheTextAroundThem` |
| The triangles' contrast on yellow and on white | `Tokens_ThatMeet_ShouldHaveEnoughContrast`, with four more pairs |
| The new button's focus ring, its room at every width, axe | 7b2's tests, which look at every page |
| The look, the browser's real dialog, the name of a PDF | The human's look |
| A label on real paper under a scanner, a real phone's dialog, Firefox | Nothing in this part |

## Phase 1: the colours and the label on paper

### Files

Under `src/Envanex.Web/`:

- `wwwroot/app.css` — modified: the two tokens, the reader's own colours, the paper
- `wwwroot/app.js` — modified: "Etiketi yazdır"
- `wwwroot/favicon.png` — replaced
- `Components/Labels/ShelfLabel.razor`, `.razor.css` — modified: the bars' width, the label on paper
- `Components/Layout/BrandMark.razor`, `.razor.css`, `Components/Layout/ReconnectModal.razor`, `.razor.css` — modified:
  the colours
- `Components/Products/PrintLabel.razor` — created
- `Components/Products/ProductFacts.razor`, `.razor.css`, `Components/Pages/ProductDetail.razor.css` — modified: the
  two buttons

Under `tests/`:

- `Envanex.BrowserTests/PrintLabelTests.cs` — created; `AccessibilityTests.cs` — modified
- `Envanex.IntegrationTests/Blazor/ShelfLabelTests.cs`, `StyleSheetTests.cs` — modified

Documents, in a commit of their own: this plan, the identity note, `docs/roadmap.md`.

### Signatures

- `PrintLabel`: `[Parameter, EditorRequired] string Code`
- Unchanged: the parameters of `ShelfLabel`, every route and every attribute that guards a page

### Tests

The section What checks the pages names them.

### Validation

- `dotnet build -warnaserror`
- `dotnet format --verify-no-changes`
- `dotnet test`: 155 (Domain.Tests), 183 (Application.Tests), 822 (IntegrationTests) and 77 (BrowserTests), each with
  Failed: 0 and Skipped: 0
- Human only, on the committed code and before the security review, signed in as the demo account and with the sample
  catalogue on: the logo on the list, on the login page and in the browser's tab; the two buttons at full width, at
  1200 px and at 390 px; and "Etiketi yazdır" into a PDF, from the list and from a product's page

## Pipeline and order

1. The documents in one commit; the code in a second one.
2. The code review of the whole branch, with its `Range:` from `git merge-base main HEAD`.
3. The human looks at the pages, which may start while the review runs, then runs `/security-review` and sets its
   verdict.
4. The reviews in one commit; then the tester; then `/gate` and `/pr`.

No journal entry in this part (the 7b1 plan, Pipeline and order).

## Code review response

Answers `thoughts/shared/reviews/2026-12-27_feat-pr7b2b-logo-and-label-print-code-review-branch.md`, NEEDS_REVISION on
`48e7967`.

| Finding | Answer |
|---|---|
| R1, the empty ends of the bars on a small label | Done, as margins of the bars and not as the label's padding, so that the line of the code keeps its room. A roll of 40 by 30 mm is among the test's papers. Beside a price the test looks at what the layout keeps free, because a short price leaves more by chance |
| O1, a second click without a sign in between | Taken up, with a test |
| O2, a print of the page before any sign | Decision 4 says it |
| O3, a code that needs one more line | Under Non-goals |
| O4, what no test would miss | Taken up: a name of 200 characters, each sign on its own, and the room inside the label in place of its outer edge. The dots of a long unit stay without a test |
| O5 and O6, two tests in doubt | Settled by the runs that they name. With `document.title` in place of the title's texts, and without the rule for a reader's own colours, the tests fail |
| O7, the panel from 1200 to 1263 px | It stays, and the human looks at 1200 px too |
| O8, the turns of the triangles in a reader's own colours | 7b4, with that window (identity note) |
| O9, `200vh` in WebKit | It was so: WebKitGTK cut the label of a roll of 100 by 40 mm in two. The label goes by its container now (Decision 6) |
| O10, a connection that does not come back by itself | The comment names the script that sees to it |
| O11, the light lane | Stays, for the reason in Decision 1 |
| O12, what makes room for the bars | The note says it now |

The icon's white ground is no answer to a finding. The owner asked for it after the look at the pages (Decision 9).

The second round, `2026-12-27_feat-pr7b2b-logo-and-label-print-code-review-branch-r2.md`, NEEDS_REVISION on `c52eb87`,
asked for one change, N1: this plan and the comment on the label's height in `ShelfLabel.razor.css` said opposite things
about a label that is taller than its paper. The author made the prints that the round names, from the code of that
commit, in Chrome, with the helpers of `PrintLabelTests.cs` and on a roll of 100 by 50 mm. A code of twelve W took two
pages, and the margins cut its price on the second. Codes of 50 M and of 50 W took two pages as well, the second one
empty. In WebKitGTK the rest goes on to a second page too. So the comment is right. The first answer to O3 was wrong: it
said that a code of 50 characters with three lines stays on one page. The label that it went by had a name of one line,
and a name of two lines leaves less room.

The round's observations:

- O1, the right end of the bars measured as well as read from the styles, and O4, a phone's way back as one more sign of
  the reader: 7b4, with the code that is too wide.
- O2, the width of the letters on another machine: CI shows it.
- O3, codes of 21 to 50 wide letters: under Non-goals too.
- O5: the icon's file has 64 by 64 pixels, and its corners are transparent. The author read both from the file.

## Rollback notes

Revert the squash commit. There is no migration, no configuration key and no package to undo.
