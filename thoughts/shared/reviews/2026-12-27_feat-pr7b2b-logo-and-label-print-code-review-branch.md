Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: af62a2480afbd6aec2753f103cc01948c770eb20..48e7967b636b61fcb13d10c448e6c15153158770
Head: 48e7967b636b61fcb13d10c448e6c15153158770

## Findings

How this review was made. I read the plan, the identity note and the roadmap, and TestResults/7b2b.patch up to line 1095. I
viewed the icon as an image on disk. I read every changed file under src/ and tests/ on disk at the head, and their neighbours:
CopyCode, ProductList, ProductDetail, the three layouts, PageHeading, App.razor, data-grid.css, Code128.cs, Product.cs,
BrowserFixture, PageLayoutTests and ReconnectModal.razor.js.

To see how the print rules were rewritten, I read the compiled scoped stylesheet that a build on this machine left:
src/Envanex.Web/obj/Debug/net10.0/scopedcss/bundle/Envanex.Web.styles.css, lines 87-168, 196-200, 726-730 and 1225-1232. I
compiled, ran and printed nothing. The build, the format check and the test counts are the caller's report.

Lengths below are worked out from the stylesheets, in cqi of the label's width. Where a result depends on glyph widths, I
mark it UNVERIFIED.

### Required

**R1. On a label narrower than 50 mm a barcode is drawn without its quiet zone, and the test that says "any paper" cannot
see it.** Severity: medium. It is a requirement of the plan that is not met, and a false test name.
- **Where:** ShelfLabel.razor.css:11, :51, :63-66 and :114-121; PrintLabelTests.cs:24, :109-112 and :192-194.
- **How the CSS places the bars:**
  - On paper the face keeps its padding of 5cqi on each side (:11).
  - Take a code of up to 14 characters. Its foot is `row-reverse wrap` (:114-121), and the price has `margin-left: auto`
    (:66). So the price stands at the right, and the bars stand at the left edge of the face's content box.
  - The left quiet zone is therefore 5 % of the label's width.
  - The right quiet zone is the 4cqi gap (:51) plus whatever room is left over.
- **What the test demands:** it calls a barcode whole only with 2.5 mm on both sides (:192-194). That is ten modules,
  ISO/IEC 15417's minimum.
  - 5cqi is less than 2.5 mm on any label narrower than 50 mm.
  - 4cqi is less than 2.5 mm on any label narrower than 62.5 mm, when the bars only just fit beside the price.
- **What the plan and the note promise:**
  - The note: "on a smaller one the label is smaller", with no lower bound, and "Where the whole barcode has no room, there
    is none" (note:89-93).
  - The plan's Goal: "a barcode that a scanner can read or with none" (plan:15-16).
  - The plan's trial printed down to 40 by 30 mm (plan:98-100).
- **Example:**
  - A 40 x 30 roll gives a label 40 mm wide, and a content box of 36 mm.
  - A code of 5 characters has 11*5+35 = 90 modules, which is 22.5 mm.
  - With "adet" and "6,85 TL" it needs about 22.5 + 1.6 + 8 = 32 mm, so the bars are drawn.
  - They stand 2.0 mm from the edge of the label. The glyph widths are my estimate (UNVERIFIED).
- **Why the test does not see it:**
  - Its papers stop at 58 mm (:24), where 5cqi is 2.9 mm.
  - In each of its cases the bars have free room beside the price, so the right side is never tried at its minimum either.
  - Its name and its comment still say any paper (:109-112).

### Observations

**O1. Two activations with no sign between them leave a product's code in the title.** app.js:200-226. Low.
- **What goes wrong:**
  - The second click snapshots the title while the first click's code is still in it (:201-203).
  - When a sign comes, the first cleanup runs before the second, in listener order.
  - Take products A and B in the panel. The title's nodes start as ["", "Ürünler", " · Envanex"] (PageHeading.razor:7).
  - They end as ["A", "Ürünler", " · Envanex"], which reads "AÜrünler · Envanex". It stays until Blazor writes that node
    again.
- **Who can reach it:** a mouse, touch or a key always sends a sign before its click. Whether an assistive technology's or
  voice control's activation in Chromium comes without focus or pointer events is UNVERIFIED.
- **Fix:** keep the pending cleanup in a module variable and run it first in the handler.
- **Test:** `locator.DispatchEventAsync("click")` twice, with two codes, then a tap.

**O2. Until a sign comes, every print is the label.** app.js:218-226; plan:45-52. Low.
- That includes the browser's own menu: the page comes out as the label, and the PDF is named after the code.
- On a touch screen, two actions reach no listener: tapping the browser's menu, and the system back gesture.
- After such a back gesture to the list below 75em, the hidden panel's label would print. That is the label of the product
  last opened if it is on that page of the list, or else of the first product.
- Decision 3 says "Printing the page in the browser's own way stays as it was". That holds only after a sign. Decision 4
  implies this window, but no part of the plan says what the window means for a print of the page.
- Either state it, or add a cheap sign such as `popstate`.

**O3. A code that needs one more line than its size allows spills onto a second label.** ShelfLabel.razor.css:26-45 and
:86-121; plan:98-100; note:88. Low. It is a decision the plan leaves open.
- On a 2:1 roll with a two-line name, the label's height comes to:

  | Code | Height |
  |---|---|
  | large | 49.32cqi |
  | medium | 47.94cqi |
  | small, with bars | 48.76cqi |
  | small, two lines, no bars | 44.49cqi |

- The limit is 50cqi minus 1px.
- One more line of code adds 14.26, 12.88 or 7.73cqi, so the label grows past the paper. The foot, which holds the price,
  moves to the second label.
- The plan reports this only for a code of twelve W and M. By the same sums these spill too:
  - 13 or 14 wide capitals;
  - 50 characters that need three lines, which takes an average glyph wider than about 0.44 em (UNVERIFIED);
  - 15 to 20 W's, with their bars.
- The plan's sentence about a code of 50 characters holds for its own string.
- The note promises "One product, one label" (note:88). The plan should decide this, or name it under Non-goals.

**O4. Behaviour on paper that no test would miss.** Low.
- **The two-line clamp of the name** (ShelfLabel.razor.css:92-98):
  - The only name that is printed takes two lines anyway (PrintLabelTests.cs:225, :234).
  - Removing `-webkit-line-clamp: 2` or `display: -webkit-box` would fail no test.
  - A name of 200 characters is printed nowhere.
- **The unit's dots beside the longest price** (:155-159): unprotected, as the plan says.
- **Signs:** the print test brings its reader back only by a tap, which gives pointerdown and the heading's focus. Removing
  "keydown" or "pointermove" (app.js:220) would pass.
- **The "crowded" check** compares with the label's outer edge (PrintLabelTests.cs:178-179).
  - In a foot with `overflow: hidden`, text that runs 5cqi or less into the face's padding is clipped on paper.
  - The check does not see that.
  - I estimate the highest TL price at 80 to 89cqi of the 90cqi line, so it fits (UNVERIFIED).
  - Comparing with the face's content box would make the check exact.

**O5. "Blazor still writes the title" may pass whatever app.js does to the nodes.** PrintLabelTests.cs:103-105. Low,
UNVERIFIED.
- SectionOutlet may build its content again when the PageTitle that provides it changes. If so, going from the product to the
  list brings a new `<title>`.
- Then the step passes even if app.js replaced the text nodes.
- Settle it by changing `rename` to set `document.title` for one run.

**O6. The forced-colours test protects app.css:145-150 only if Chromium leaves `fill` alone in forced colours.**
AccessibilityTests.cs:89-106. UNVERIFIED.
- That is Decision 2's premise.
- Settle it by deleting the block for one run.

**O7. In the panel from 1200 px to about 1263 px the two buttons stand one below the other.** ProductList.razor.css:230,
:240; ProductFacts.razor.css:43-48. Note.
- At 1200 px the panel's content is 336 - 56 = 280 px. Two tracks of 9rem and the gap need 298 px.
- That follows Decision 8. But the trial compared 1440, 820 and 390 px, and the human's look names only full width and
  390 px. Add 1200 px.
- The other widths:
  - **320 px:** one below the other, 288 px each.
  - **Product page from 48em:** side by side, 2 x 267 px.
  - **390 px:** side by side, 2 x 174 px.
  - **Letters twice as large:** at 320 px one below the other, 256 px each, one line each by my estimate. The panel does the
    same, from 2400 px.
- Nothing overflows, and PageLayoutTests covers sideways scrolling at all of these widths.

**O8. The turns in the window for a lost connection.** ReconnectModal.razor.css:47-60, :99-103. Note.
- In ordinary colours each triangle turns from its colour to #d3d8dc, half a turn apart from the other. That is correct.
- In forced colours each turns from the text's colour to #d3d8dc. On a dark theme those two are nearly alike.
- This is no regression: 7b2's `from` was currentColor too.

**O9. WebKit may resolve `200vh` against the window, as the comment says it does for media queries.** app.css:377 and
:387-388. UNVERIFIED.
- If so, the label on a 100 x 40 roll is 100 by 50 mm and takes a second page.
- The trial's sentence about WebKitGTK names no roll.
- iOS Safari's print timing against the signs is untested too. The plan says this about a real phone.

**O10. "Blazor picks that up again by itself" holds only within the circuit's retention period.** app.js:211-213. Low.
- Program.cs sets no circuit options, so the defaults apply.
- If print() holds the page's script, the server drops the connection after 30 s, and keeps the circuit for 3 minutes.
- After that, ReconnectModal.razor.js resumes the circuit or reloads the page (:18-19, :35-37).

**O11. Decision 1 takes the light lane, which CLAUDE.md gives to PRs "with no new public behavior".** plan:36-41. Process.
- The plan says so, and rests the choice on the owner's delegation.
- This review has weighed the plan as a plan review would.

**O12. On paper the bars give way to a large or medium code's price.** note:91-93. Wording.
- The bars do not get room from the price. "the code and the price make room for that" is true only of a small code's price.
- Codes of 15 to 20 characters lose their bars on every label up to 71 mm. That holds even for a 15-character code (50 mm),
  which would fit a 58 mm roll with its quiet zones.
- This is conservative, and agrees with "whole or none".

### What holds (no action)

- **The screen label is unchanged.**
  - Every new rule for paper sits in `@media print` and starts with `[data-print]`.
  - The compiled bundle shows that the scope went only to the last compound and that `@container` was kept
    (Envanex.Web.styles.css:87-168).
  - `@page label` reaches only pages named by `page: label`, which only `[data-print] body` sets.
  - On screen `.label-bars` is `flex: 0 1 45cqi; min-width: 0` (ShelfLabel.razor.css:57-61). A definite flex-basis
    decides its width, so the new `width` attribute changes nothing: not on the login page's shelves
    (LoginLayout.razor.css:57-60), not in the panel, not on a product's page.
  - Inline-size containment on `.label` keeps the attribute out of the label's intrinsic width as well.
- **Only the label is on the paper.**
  - The label's ancestors become `display: contents`. Everything else gets `display: none !important`: the dialog, the
    error bar, the skip link and Radzen's popups.
  - No ancestor has a `::before` or `::after` with content. I searched all three stylesheets.
  - The !important rules win over the panel's `display: none` below 75em, the product page's max-width and the facts'
    border.
- **The sizes match the test's rectangles** (PrintLabelTests.cs:54-57):

  | Paper | Label |
  |---|---|
  | A4 | 100 x 50 mm at 12 / 12 mm, with the outline |
  | 100 x 50 roll | filled |
  | 100 x 40 roll | 80 x 40 mm, centred |
  | 58 x 40 roll | 58 x 29 mm |

- **The numbers behind the bars are right.**
  - Code128 is 11n+35 modules, so 20 characters are 255 modules, 63.75 mm.
  - The 71 mm bound with a 10 % padding is right.
  - 101 * 0.25 = 25.25.
  - `string.Create(CultureInfo.InvariantCulture, ...)` keeps the point, and the Turkish culture flows into the renderer.
- **The longest values, apart from O3:**
  - A unit of 200 characters ends in an ellipsis. With a code of up to 14 characters it takes the whole line, so the bars
    drop (tested, :124).
  - The highest price, 99.999.999.999.999,9999 TL, fits on one line at 9cqi in both feet (tested, :123 and :129).
  - A name of 200 characters is clamped to two lines with an ellipsis (untested, see O4).
  - Each cut that I traced ends in its dots. The only label that comes out split is the case in O3.
- **The two colours are everywhere the pair stands.**
  - BrandMark, which stands in the bar, on the login page and on the message pages.
  - The window for a lost connection.
  - favicon.png, which I viewed: red ▼ on the left, blue ▲ on the right, on yellow.
  - The path geometry agrees: -out is ▼ and -in is ▲, in both drawings.
  - The sort triangle stays currentColor, which is black (data-grid.css:74-86), as the note asks.
  - No other drawing of the pair exists. I searched `<svg` and the path data.
- **The contrast figures hold.** Recomputed: red 3.84:1 on yellow and 5.61:1 on white; blue 7.15:1 and 10.45:1. Blue on black
  is 2.01:1, as Decision 2 says.
- **Forced colours work as intended.** The tokens become currentColor and resolve at each path: LinkText in the bar's link,
  CanvasText in the dialog.
- **app.js does what the plan says.**
  - data-print and the title are set before print(). The cleanup is added after print() returns.
  - The title's nodes are changed, not replaced, and restored only where they still hold the code.
  - One AbortController removes all four listeners.
  - The code goes into Text.data and never into markup.
- **The buttons are sound.**
  - CopyCode's status span is absolutely positioned, so the grid has exactly two items. app.js:184 still finds the span.
  - The removed ProductDetail rule leaves nothing behind.
- **The documents agree with the code.**
  - The roadmap's rows and paragraph agree.
  - The note's new sections and its Values row agree: #C62A15/#123A8C = app.css:110-111.
  - Decisions 2 and 5 to 8 agree.
  - The plan's file list matches the 20 files in the patch.

### UNVERIFIED claims of the plan, not contradicted by the code

- Chrome on Android before 151 (plan:49-51), WebKit's media queries in print (app.css:387-388), and FocusOnNavigate at
  v10.0.16 (plan:71). Each is settled by reading the cited source at the cited version.
- That the expected lists of papers hold on Ubuntu Chrome as well as on Windows Edge. Glyph advances can round differently
  there, and the closest margin I estimate is about 15 px. The tester's CI run settles this.

## Required changes

1. **(R1) On every paper, the barcode on paper must be either whole or absent.** Whole means at least 2.5 mm, ten modules,
   of quiet zone on both sides. Files: ShelfLabel.razor.css (the print block) and PrintLabelTests.cs.
   - **CSS.** For example:
     - `[data-print] .label-face { padding-inline: max(5cqi, 2.5mm); }`
     - `[data-print] .label-foot { column-gap: max(4cqi, 2.5mm); }`, keeping the row gap at 4cqi, since that gap hides a
       wrapped line of bars.
     - Or hide the bars below 50 mm with a container query.
   - **Test.** Add to `Papers` a paper narrower than 50 mm: 40 x 30, which the trial used. Add a case with a code of about
     5 characters, a short price and a short unit, which fits beside the price there. Today that case gives "bars of
     0.25 mm, with 2 mm beside them".
   - **If the owner accepts a shorter quiet zone below 50 mm instead:**
     - say so in the plan and in the note's section The label on paper;
     - rename `Label_OnAnyPaper_ShouldFitItWithAWholeBarcodeOrNone`;
     - reword its comment (PrintLabelTests.cs:109-110), so that neither claims any paper.
   - **Check:** `dotnet test tests/Envanex.BrowserTests --filter "FullyQualifiedName~PrintLabelTests"`.
