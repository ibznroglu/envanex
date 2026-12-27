Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: af62a2480afbd6aec2753f103cc01948c770eb20..c52eb873b15db53d0d8b5b09e8945017f8c4f347
Head: c52eb873b15db53d0d8b5b09e8945017f8c4f347

## Findings

### How this review was made

This is re-review r2. I read all of TestResults/7b2b-r2.patch (lines 1-497) and the first review.

I read these files on disk at the head:
- ShelfLabel.razor.css
- ShelfLabel.razor
- app.css, lines 1-200 and 330-401
- app.js
- PrintLabelTests.cs
- the plan
- the identity note

For context only, I read:
- Code128.cs
- PrintLabel.razor
- ProductFacts.razor and its .css
- ProductDetail.razor.css
- PageHeading.razor:7
- ReconnectModal.razor.js
- BrowserFixture.cs:120-177
- App.razor:23-41
- Product.cs:8-9
- obj/Debug/net10.0/scopedcss/bundle/Envanex.Web.styles.css:137-139, which keeps the new margin as written

I viewed favicon.png as an image.

I ran, built and printed nothing. The build, the format check and the counts 155, 183, 77 and 822 are the caller's report.

How the numbers were worked out:
- Lengths come from the stylesheets, in cqi of the label's width.
- In the test's windows the label is 151 px wide on 40 x 30, 219 px on 58 x 40, 302 px on 100 x 40 and 378 px on 100 x 50 and A4.
- A result that depends on glyph widths or on how an engine prints is marked UNVERIFIED.

### Required

**N1. On a label taller than its paper, the plan and a comment contradict each other. r2's body decides which of them is true.**
Severity: medium. It is a false statement; which statement is false is UNVERIFIED.

- **The statements:**
  - (a) The Non-goal says that on a roll a W/M code's label "can go on to a second one" (plan:26-28).
  - (b) ShelfLabel.razor.css:87, unchanged, says: "a fraction of a pixel too high, and the label would take a second page".
  - (c) The O3 answer says that a 50-character code with three lines "stays on one page: with three lines only the empty lower edge of its label goes past the paper" (plan:196).
- **Why they cannot all hold:**
  - (a) and (b) say that what goes past the paper is printed on another label. (c) says that it is not printed.
  - An engine either cuts that part at the paper's edge or carries it to another page. Either way it treats 1 px of empty label and 0.4 to 2.5 mm of empty label alike. So at least one statement is false.
  - (b)'s excess is empty min-height. (c)'s is empty padding.
- **What r2 changed:**
  - html and body are now as high as the paper, and body has size containment (app.css:365-373). So a label taller than the paper no longer makes body taller.
  - At 48e7967 body grew with the label, and the excess went to a second page, as the trial at plan:109-111 reports.
  - CSS Containment makes a box with size containment monolithic (quoted from memory, UNVERIFIED). If so, nothing inside body is carried to another page by fragmentation. Whether the engine then cuts the excess or paints it on further pages is UNVERIFIED (Chromium's `LayoutBox::IsMonolithic` and its printing of monolithic overflow).
- **What each outcome would mean:**
  - **The excess is cut.** (a), (b) and the trial bullet are wrong. A code of 12 W takes two lines at 15.5cqi: 49.32 + 14.26 = 63.58cqi, by round 1's sizes. That is 13.6 mm past a 100 x 50 roll, so the amount of its price and most of the height of its bars would be cut off, not moved to another label. The owner accepted the Non-goal on another description.
  - **The excess is carried over.** (c) is wrong: the 50-character label with three lines puts its empty lower edge on a second label.

### Observations

**O1. Beside a price, the test now reads the right-hand quiet zone from the stylesheet and no longer measures it.** PrintLabelTests.cs:227-230. Low.
- `kept` is the foot's column gap plus the bars' right margin. That is the space the layout guarantees, and the test catches a margin or a gap that goes missing:
  - without either margin, VIDA8 on 40 x 30 fails;
  - without the right margin, VIDA8 and TSL-115-1 on 58 x 40 fail (kept = 2.32 mm).
- The check assumes, though, that the bars stand left of the price.
  - Suppose ShelfLabel.razor.css:115 becomes `flex-flow: row wrap`. The bars then go right of the price, with only the gap and the left margin between them: 1.6 + 0.5 = 2.1 mm on the 40 mm label.
  - The check still says "whole", and no expected list changes.
  - Round 1's measured `next - bars.right` would have gone negative and failed.
- `Math.min(price.left - bars.right, gap + marginRight)` would keep both guards.

**O2. The expected lists depend on how wide the letters are.** PrintLabelTests.cs:152-153. UNVERIFIED. The closest cases, by my estimate:
- **VIDA8 on 40 x 30:** the price may be 39.5 px wide for the bars to fit. "6,85 TL" at 13.6 px comes to about 32 px.
- **TSL-115-1 on 58 x 40:** 61.0 px of room against about 54 px. r2's right margin took 0.69 px of that room.
- **How I estimated:** Arial Bold scaled by the fallback's 69 % (app.css:84-92). The font files are the same on every machine, so only the rounding of glyph advances can differ.
- **What does not depend on glyphs:** the quiet-zone check, and the "crowded" check, which compares boxes of the face's content box with 1 px to spare.
- **How to settle it:** the tester's CI run on the other OS.

**O3. A code of 50 characters that are nearly all W probably takes four lines.** plan:26-28, :196. Low, UNVERIFIED.
- At the small size a line holds 10.7 em. With a W of about 0.64 em, 16 fit on a line, so 50 W's take four lines.
- The label is then 59.95cqi high, and its price is in the part past a 2:1 roll.
- The Non-goal's example stops at 20 characters, and the O3 answer speaks of three lines. Name codes of 21 to 50 such characters too.

**O4. Decision 4 states that the page waits for its reader. It does not say that the page can change while it waits.** plan:56-58. Low.
- A phone's back gesture sends no sign.
- Blazor then writes the list's title around the code. Until a sign, the title reads "KLP-W4-40-60Ürünler" (PageHeading.razor:7 gives three text nodes).
- A print from the browser's menu in that time is named so, and holds the panel's label.
- The end of the wait does put the title right (What holds, app.js).

**O5. favicon.png.** Note.
- Viewed: a red ▼ on the left and a blue ▲ on the right, on white, as note:41-46 and Decision 9 say.
- At the size it was shown to me, I cannot tell transparent corners from white, or count its pixels. "The corners are transparent ... size of 64 px" (plan:72-73) is UNVERIFIED.
- Settle with `file src/Envanex.Web/wwwroot/favicon.png` and the alpha of pixel (0,0).

### What holds (no action)

- **R1 is met.**
  - The left quiet zone is 5cqi + max(0, 2.5mm - 5cqi) = max(5cqi, 2.5mm).
  - Beside a price, the right quiet zone is at least 4cqi + max(0, 2.5mm - 4cqi) = max(4cqi, 2.5mm), plus the price's auto margin (ShelfLabel.razor.css:51, :66, :138).
  - A flex line takes the bars only when their margin box and the gap fit. So no zone is squeezed, on any width.
  - Below a price (15 to 20 characters), the bars show only above 71 mm (:169-173). There both margins are 0, and at least 71 - 3.55 - 63.75 = 3.7 mm stays free on the right.
  - The margins are inline. A line of bars that does not fit still starts 13.22 + 4 = 17.22cqi below the foot's content top, past its edge at 15.2cqi, and the foot hides it (:114-121).
  - The code's line keeps 90cqi, as the R1 answer says.
- **app.css, apart from N1:**
  - **A4 sheet:** body is 210 x 297 mm and 200cqh is 594 mm. The label is min(210, 594, 100) mm wide, which gives 100 x 50 mm at 12/12 mm with the cut line, as before.
  - **100 x 40 roll:** 200cqh is 80 mm. The label is 80 x 40 mm (less 1 px), centred, and the width now comes from the paper in WebKit too.
  - **58 x 40 roll:** the label is 58 x 29 mm.
  - **40 x 30 roll:** the label is 40 x 20 mm, at the top.
  - **Containers:** body is the only block-axis container for `.label`'s cqh. `.label` is the nearest container for every cqi and for the query at :169.
  - **Without data-print, or on the screen, nothing acts:**
    - every rule is inside `@media print` and behind `[data-print]`;
    - a bare `[data-print]` matches only the html element that app.js:213 marks;
    - no element in src carries that attribute, and `data-print-label` is another name.
- **app.js:**
  - **A second click before any sign:** :203 aborts the first wait. The signal removes that print's four listeners, its abort listener (:224-227) puts its own snapshot back, and only then is the new snapshot taken.
  - **A click long after the last print:** abort() on an aborted controller fires nothing, so nothing is undone twice.
  - **Blazor writes the title in between:**
    - `rename` restores only the nodes that still hold the code's values, and Blazor writes only the frames that changed, so Blazor's new text stays;
    - if Blazor replaced the nodes, the cleanup touches detached ones.
  - **One print's end cannot undo another's:** a print's listeners are removed (:203) before the variable is reassigned (:223). The listener's `untilBack.abort()` reads the variable, so that order matters, and the new test guards it.
  - **Scope:** app.js is a module (App.razor:27), so `let untilBack` clashes with no global.
  - **The comments:**
    - :202 and :216-217 are true;
    - ReconnectModal.razor.js:16-19 and :31-41 retries, resumes or reloads.
- **The new and changed checks fail when what they look at breaks:**
  - **The signs:** each one is sent alone (PrintLabelTests.cs:118-121), so removing any one from app.js:229 fails its step.
  - **Two clicks without a sign:**
    - on the round-1 code the title ends as "KLP-W4-40-60" followed by the product's name and " · Envanex";
    - without :203 the title ends as "KLP-W4-40-60" alone.
  - **The quiet zone:** `> 2.49` leaves 0.01 mm for layout rounding, on a zone that is exactly 2.5 mm by construction.
  - **"crowded":** name, code and price are block or full-width boxes of the face's content box, so any part that runs into the padding now fails.
  - **The 200-character name (:269):** without the clamp it takes about five lines, and the label runs past the 100 x 50 and 100 x 40 papers. That fails as "larger than the paper", whatever the glyph widths.
- **The documents, apart from N1 and O3-O5:**
  - Decisions 3, 4, 6 and 7, the Goal, the inputs and the table of checks agree with the code.
  - The response's rows for R1, O1, O2, O4 and O7 to O12 are true of it.
  - O5 and O6 rest on the author's runs, and nothing here contradicts them.
  - The note's new lines agree with the code. "From 15 characters on" is ShelfLabel.razor:50-55.

### What rests on the first review

- **Not re-read:** everything outside TestResults/7b2b-r2.patch rests on the first review at 48e7967. That covers the fifteen other files of the branch and the unchanged lines of these five.
- **Its "What holds":** it stands, except for what r2 touched, which I checked again above:
  - the controller that removes the listeners;
  - the icon, which is now on white, not on yellow;
  - Decisions 6 and 7;
  - the table of sizes, which I derived again with 200cqh, with the same result.
- **Its UNVERIFIED claims:** they stand. WebKit's media queries and vh in print now sit at app.css:363-364 and plan:62-64. The author's WebKitGTK run speaks for them, and nothing here contradicts it.

## Required changes

1. **(N1) Settle what a label taller than its paper does at this head. Then make the plan and the comment say that one thing.**
   - **Print:**
     - Use the browser the tests use and the helpers in PrintLabelTests.cs.
     - Put `RenderAsync("WWWWWWWWWWWW", "218,00 TL", "paket")` into `.facts-label`, as `PapersWithABarcodeAsync` does, and set `data-print`.
     - Call `PrintAsync(page, (100, 50))`, count `PageOfAPdf()`, and look at the page for the price.
     - Do the same with a 50-character code that takes three lines, such as the author's own string, or `new string('M', 50)` by my estimate.
     - Run it with `dotnet test tests/Envanex.BrowserTests --filter "FullyQualifiedName~PrintLabelTests"`.
   - **If the excess is cut:**
     - Reword the Non-goal (plan:26-28): the label is cut at the paper's edge, and its price can be lost.
     - Reword the reason in ShelfLabel.razor.css:87.
     - Mark the trial bullet at plan:109-111 as a result from 48e7967.
   - **If the excess is carried over:** correct the O3 answer (plan:196).
   - **If the PDFs show all three statements true:** say in the plan what tells the cases apart.
