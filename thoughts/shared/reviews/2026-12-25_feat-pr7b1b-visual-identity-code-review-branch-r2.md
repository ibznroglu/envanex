Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: 7d4a2763904611eabd14a12286fac53c2223cc6f..33f0592494ec62a451766594ee40ebe59e1b5e98
Head: 33f0592494ec62a451766594ee40ebe59e1b5e98

## Findings

### How this re-review was made

- What I read in full:
  - the plan and the identity note;
  - TestResults/7b1b-v2.patch;
  - the mutation log;
  - the /mutate skill and its two scripts.
- What I read on disk:
  - The nine changed files under src/ and tests/. Each holds what its hunks in the patch say.
  - For context: Code128.cs, ShelfLabel.razor and its .css, LoginLayout.razor, MessageLayout.razor, App.razor, BrandMark.razor.css, AccountActions.razor.css and the five pages.
  - I searched src/ for every use of --ev-font-label, HeadContent and button-outline.
- What I checked against other sources:
  - Decision 2's count, against the token hunk of the first patch (TestResults/7b1b.patch:1856-1914);
  - Decision 11, against Decision 13 of the 7b1 plan (2026-12-24_pr7b1-design-tokens-and-app-shell.md:140);
  - one page on Microsoft Learn, "ASP.NET Core Blazor sections".
- What I did not do:
  - I compiled and ran nothing.
  - The build, the format check, the 81 Blazor tests and the author's measurements in Chrome and WebKit are the caller's report, not my evidence.
  - Every font size below I computed from the CSS at a 16 px default. None is measured.
- The standard of the first review applies: an imprecise statement that no later part acts on is an observation.

### What rests on the first review

Everything that the v2 patch does not touch was read at ed007e8, is not read again, and rests on the first review:

- the routes and their guards, the sign-out form, and the order of the shell's parts;
- Code128.cs, its 107 symbols, its check symbol and the eleven test vectors;
- ShelfLabel.razor's encoding and its size classes;
- the tokens and classes, the icons, the favicon and BrandMark;
- the roadmap, the pointer in the note of 2026-11-07, and the licence (F15 is left as it is);
- the plan's Decisions 6, 7, 9 and 10, the file sizes in Decision 3, and the record of the owner's delegation in the PR 7a plan, which Decision 1 cites.

### Question 1: the two required changes

**Required change 1, the barcode test: met.**

The helper, Code128Tests.cs:
- 61-62: the matches must make up the whole path, so path data outside the bar pattern fails.
- 71-74: the first bar must start at 0.
- 75-79: each later bar must start after the previous one ends, and the space is always written. The old `if (start > position)` is gone.
- 85: the drawing must still end at Width.

The proof is TestResults/feat-pr7b1b-visual-identity/mutations/M1-spaces-as-bars.txt:
- Lines 1-4: both clean checks exit 0 before the mutation.
- Lines 5-19: one Edit at Code128.cs:58, `if (i % 2 == 0)` to `if (i % 2 >= 0)`.
- Lines 20-209: 11 of 14 tests fail, and the run ends with exit=1.
  - All 11 are cases of TryCreate_ShouldDrawTheBarsThatAnotherImplementationDraws.
  - Each fails on the test's own assertion at Code128Tests.cs:line 77: "start should be greater than 2 but was 2", with "Two bars that touch are one bar to a reader."
  - The 3 that pass are the cases of TryCreate_WithoutTheCharacters_ShouldDrawNothing, which never call Widths.
- Lines 210-213: both clean checks exit 0 after the inverse Edit.

The mutated condition is true for every i >= 0, so every space is drawn, as removing the if would do. It is not a compile-time constant, so CS0162 does not apply.

The log fits the code on disk:
- Its stack trace names line 46, which holds `Widths(barcode).ShouldBe(widths);`, and line 77, which holds the ShouldBeGreaterThan call.
- Its diff context is Code128.cs:55-61 as it stands.

The log records no commit hash. Its tie to 33f0592 is the caller's PRE check of the trees, which is the caller's report. UNVERIFIED: `git rev-parse --short=7 33f0592:src/Envanex.Web/Components/Labels/Code128.cs` should print f50691d, the HEAD side of the log's diff.

By reading only, line 62 also catches the extra rectangle `M0 0h189v1h-189z` named in F1. No run proves that, and none was asked for.

**Required change 2, the login page's h1: met, by option (b).**

The note's rows 57-58 now name exactly what the code sets in the label face, and "titles outside the shell" is gone:

| Note's row | Code |
|---|---|
| The label's code, 850 | ShelfLabel.razor.css:28-29 |
| The login page's sentence, 850 | LoginLayout.razor.css:29-31 |
| The titles of the message pages, 850 | MessageLayout.razor.css:29-32 |
| The label's price, 800 | ShelfLabel.razor.css:67-69 |

- The unit line of the price goes back to the text face (ShelfLabel.razor.css:78), so no row has to name it.
- "Giriş yap" stays in Sofia Sans 800, which is row 55. LoginLayout.razor.css:76-80 sets no font family, so app.css:106 and app.css:127-129 apply.
- That the canvas sets the h1 in the text face is the author's reading. I cannot see the canvas.

### Question 2: is each changed line of code right?

**app.css, the order of the font faces (14-44): right.**
- Each family now declares Latin Extended first and Latin last.
- When the ranges of two faces in one family overlap, the browser checks the face declared last first. That is the CSS Fonts rule, which I cite from memory and did not fetch.
- The two ranges overlap on U+0131, U+0152-0153, U+0304, U+0308, U+0329 and U+2020. So ı now goes to the Latin file, which every page that uses the face preloads.
- Nothing in U+0000-00FF moves, because the Latin Extended range starts at U+0100.
- With this order every preload on the five pages is used:
  - The text face's Latin Extended file is needed on every page: ş in "Giriş yap" (Login.razor:21); ğ and ş at NotFound.razor:10; İ and ğ at Error.razor:9; ğ at SignOut.razor:19; İ and ğ at MainLayout.razor:15, and ş at AccountActions.razor:15.
  - On /login, /not-found and /sign-out the label face sets only letters of its Latin file, ı among them.
- No test watches this order (O2).

**app.css, the outline button (186-193): right.**
- `.button-outline:hover` now sets only the text colour.
- The background and the border come from `.button:hover` (181-184): #333 under white text. That is the note's #333333 (note:49), and the pair is tested (StyleSheetTests.cs:126).
- No other rule overrides it. The only other rule on these buttons, AccountActions.razor.css:12-15, sets sizes only.

**app.css, the border of a notice (237-246) and of the error boundary (272): right.**
- In normal colours a transparent 1 px border is invisible, because the background shows through it. It adds 1 px on each side.
- In forced colours the browser replaces the border's colour with a system colour, so the box gets an edge. That is the usual technique.
- UNVERIFIED in a browser. To check: in Chrome, set DevTools > Rendering > "Emulate CSS media feature forced-colors: active", then sign in with a wrong password on /login.

**LabelFontPreload.razor: right.**
- The preload of sofia-sans-extra-condensed-latin-ext.woff2 is gone. Line 6 keeps the Latin file only.
- Of the text set in the label face, only "Bir hata oluştu" (Error.razor:7) holds a letter of the removed file: the ş. So /Error alone fetches that file, when it lays out its title.
- Until the file arrives, that one letter is drawn in the fallback face (app.css:57-65), which covers weight 850. That cost is accepted, and Decision 3 states it.

**LoginLayout.razor.css, the sizes of the sentence: right.**
- Below 64em the sentence is clamp(2.5rem, 14vw, 7rem) (line 119). The 48em block no longer sets a size (152-154).
- At 1280 px the sentence is 84 px. At 200 % zoom the window falls into the narrow block, where it is 89.6 CSS px, or 179 px on screen: 2.1 times. Doubling the browser's text also gives 179 px.
- On a tablet the sentence is now larger: 112 px at 820 px, where it was 90 px. It drops to 68 px at 1024 px.
- Where the twofold growth stops holding is in O1.

**MessageLayout.razor.css, the sizes of the titles: right.**
- min(7rem, 18vw) (line 31) is 112 px from a width of 622 px up.
- At 1280 px, both 200 % zoom and doubled text give 224 px: 2 times.
- Below 622 px the 18vw bound applies, which is where the comment at line 30 puts it.

**The rules for a phone held sideways: right.**
- In LoginLayout.razor.css, the rule at 202-220:
  - It applies at 35em to 63.99em wide and up to 30em high, with a coarse pointer.
  - It restores two equal columns. `grid-template-rows: auto` drops the empty 1fr row of the narrow block.
  - It gives the form column its `margin: auto` back, and sets the smaller sentence.
  - It comes after the 48em block and after the block for a low window, so it wins over both.
- The shelves stay hidden there through the block for a low window (189-197). That block now starts below 64em wide instead of below 48em, as the Goal says.
- A desktop window at 200 % zoom can be as low. Its pointer is fine, though, so it keeps the single column and the 14vw sentence that its zoom needs.
- MessageLayout.razor.css:56-69 only tightens the padding and the gaps, and caps the title at 4rem. Whether all of the page then fits the first screen is in O5.

**The tests: would each new or changed one fail if the behaviour in its name broke?**

- Code128Tests, the theory with the new helper: yes.
  - M1 proves it for spaces drawn as bars.
  - By reading, it also fails for path data outside the bar pattern, a gap before the first bar, overlapping bars and a wrong end.
  - Code128Tests.cs:49-50: only the comment changed.
- ShelfLabelTests.Label_WithACodeThatHasNoBarcode_ShouldStillShowTheProduct (33-46): yes.
  - It now fails if the code, the name, the unit or the price is missing.
  - Its control keeps the check for the svg honest.
  - This closes the first part of F13.
- ShelfLabelTests.Label_ShouldDrawTheBarcodeOfItsCode (49-58): yes.
  - It fails if there is no barcode, the barcode of another text, an empty path, or a viewBox of another width.
  - This closes the second part of F13. O4 covers preserveAspectRatio.
  - The new name in RenderAsync (line 68) changes nothing for Code_OfAnyLength_ShouldBeSetInItsSize.
- LoginPageTests.GetLoginPage_ShouldHideTheShelvesFromAScreenReader (169-184): yes.
  - `DivFrom` (240-255) follows the depth of nested divs from the shelves' opening tag to their own closing tag.
  - Lines 179-180 require every `label-code` paragraph of the page to lie inside that element. A label after the shelves' closing tag now fails, which closes the third part of F13.
  - The checks for focusable elements are unchanged.
- PageMarkupTests.Page_ShouldPreloadTheFacesThatItsTextIsSetIn (56-71): yes. It fails when:
  - a layout loses LabelFontPreload;
  - App.razor loses a preload of the text face;
  - the shell gains a preload of the label face;
  - the dropped Latin Extended preload comes back;
  - a page's own HeadContent displaces the layout's. Microsoft Learn says that "the matching SectionOutlet component renders the content of the last rendered SectionContent".

  The flag that says whether a page uses the label face is written by hand. StyleSheetTests.Layouts_ThatSetATitleInTheLabelFace_ShouldPreloadIt is what ties the layouts' CSS to their preload.
- StyleSheetTests.Fonts_ShouldExistAndBePreloaded (75-92): yes. It fails when a file is missing, when a preload is missing or extra, or when the on-demand file leaves app.css (line 86). O3 covers its name.

### Question 3: is every new or changed comment and sentence true of the code?

**True, in the code:**
- app.css:46-47 and app.css:237;
- LabelFontPreload.razor:1-3;
- LoginLayout.razor.css:199-201;
- MessageLayout.razor.css:30;
- Code128Tests.cs:49-50 and 58, and the messages at 62, 73, 77 and 85;
- LoginPageTests.cs:177 and 239;
- PageMarkupTests.cs:54-55. That HeadContent is built on SectionContent is my knowledge, UNVERIFIED. To settle it, add a HeadContent to NotFound.razor and run the /not-found case, which should then fail.
- ShelfLabelTests.cs:48;
- StyleSheetTests.cs:82-84.

**True, in the identity note:**
- rows 57-58;
- lines 69-70: 11 × 50 + 35 = 585 modules, and the bars get at most 45cqi;
- lines 77-79: no rounded box on these pages sits inside another rounded box.

**True, in the plan:**
- the Goal's "Roboto's files" and its count of shelves;
- Decisions 1, 3, 4 and 5;
- Decision 2: the sixteen tokens are exactly the names that TestResults/7b1b.patch:1859-1911 removes and does not add back, and the three new ones are right;
- Decision 8, on 1280 px and on the pointer;
- Decision 11 adds up: 9 - 3 + 3 = 9 for a first visit, 8 for the shell, and 10 for /Error with its file on demand. This is arithmetic on the 7b1 plan's nine. The counts themselves are UNVERIFIED, and the browser's network panel would settle them.
- the lists of files, tests and validation: 680 + 1 + 5 = 686 tests, 28 of them new;
- the section Branch review response, row by row. Its list accounts for all thirteen observations, F3 to F15.

**UNVERIFIED:**
- app.css:12-13, "as in the packages". To settle: `npm pack @fontsource-variable/sofia-sans@5.3.1` and read the order of the subsets in its index.css.
- app.css:12-13, "only the Latin file has it". To settle: read each woff2's cmap with fontTools, `TTFont(path).getBestCmap()`, and look for U+0131. The order of the faces is right whichever way this turns out.
- The same two facts in the plan's last paragraph (plan:260-263).
- MessageLayout.razor.css:55, "all of it fits the first screen". See O5.

**Imprecise:** see O6 and O7.

### Observations

**O1, low: what is left of F4. Zoom doubles the display text at 1280 and 1920 px, but not at every width.**

The sizes below are on screen, computed from the CSS for 200 % zoom. Doubling the browser's text gives the same ratios at these widths.

| Window | Login sentence, 100 % → 200 % | Message title, 100 % → 200 % |
|---|---|---|
| 360 px | 50 → 80 px (1.6×) | 65 → 65 px (1.0×) |
| 820 px | 112 → 115 px (1.03×) | 112 → 148 px (1.3×) |
| 1280 px | 84 → 179 px (2.1×) | 112 → 224 px (2.0×) |
| 1920 px | 112 → 224 px (2.0×) | 112 → 224 px (2.0×) |
| 2560 px | 112 → 169 px (1.5×) | 112 → 224 px (2.0×) |

- Decision 8 claims only 1280 px, and that claim holds.
- Below about 1244 px for the titles, and 1024 px for the sentence, the zoomed text is as large as before or larger. The ratio fell only because the unzoomed text grew.
- LoginLayout.razor.css:115 says "At 200 % zoom a wide window turns into this layout". That holds for windows of 1024 to 2047 px.
  - From 2048 px, the zoomed window stays in the wide layout.
  - There the sentence grows 1.2 times at 2048 px and 1.5 times at 2560 px.
  - It doubles again only from about 3400 px.
- Take the human's look at 200 % zoom at about 1280 px, the width that the claim names.

**O2, low: no test watches the order of the font faces.**
- If Latin moves back above Latin Extended in app.css, /not-found again fetches the label face's second file for ı, and every test still passes.
- A test in StyleSheetTests could require, for each family, that the -latin url() comes after the -latin-ext one.

**O3, low: two test names no longer say what their tests check.** This is a leftover between the two rounds.
- StyleSheetTests.cs:75, Fonts_ShouldExistAndBePreloaded: one font is now deliberately not preloaded. The test body names the exception, but the name does not.
- StyleSheetTests.cs:95, Layouts_ThatSetATitleInTheLabelFace_ShouldPreloadIt: the login layout sets a sentence in the label face, not a title. Decision 3 and LabelFontPreload.razor:1 now say "the layouts that use it".
- The plan names both tests at plan:206-207.

**O4, low: the label test does not check how the barcode fills its frame.**
- The comment at ShelfLabelTests.cs:48 says that the bars have to "fill their frame".
- Nothing checks `preserveAspectRatio="none"` (ShelfLabel.razor:13).
- Without it, the viewBox, W modules by 1, keeps its proportions, and the bars shrink to a thin strip.

**O5, low, UNVERIFIED: the message pages on a phone held sideways may not fit the first screen.**
- MessageLayout.razor.css:55 says that on a phone held sideways "all of it fits the first screen".
- By my estimate the tightest case is /Error on a 568 × 320 phone:
  - About 318 px if its request id takes two lines.
  - About 295 px if it takes one.
  - Both are measured against 320 px, less whatever the browser's own bars take.
- The plan's human look (plan:224-228) and the trial cover the login page held sideways, not the message pages. Add /Error to the look in device mode.

**O6, low: three sentences say more than the code does.**
- plan:16, "above it on a narrow screen": a phone held sideways is narrow, yet it shows the sentence beside the form, as Decision 8 says.
- LoginLayout.razor.css:188, "A low window": the rule also needs a narrow window. A wide, low window keeps one shelf (93-101).
- plan:84, "the width breakpoints in em, 48 and 64": the sideways rule adds 35em.

**O7, low: the proof is not part of the branch.**
- plan:247 marks the proof as pending, which was right at 33f0592.
- git ignores TestResults/ (.gitignore:31), so the mutation log will not be merged.
- This review records the proof's result, under Question 1. A documents commit can also record it in the plan.

**O8, low (scope): the plan's answer does not name two additions.**
- The border of `.blazor-error-boundary` (app.css:272) follows the notice's border, but the comment at app.css:237 names only `.notice`.
- The message layout's rule for a phone held sideways (MessageLayout.razor.css:55-69) is named neither in Decision 8 nor in the section Branch review response.
- Both are consistent with what the plan does name.

## Required changes

None.
