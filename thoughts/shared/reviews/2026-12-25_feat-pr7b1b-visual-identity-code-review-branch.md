Verdict: NEEDS_REVISION
Reviewer: code-reviewer
Scope: whole branch
Range: 7d4a2763904611eabd14a12286fac53c2223cc6f..ed007e8be1c34553846f51e5dd77bbbd99ef55d2
Head: ed007e8be1c34553846f51e5dd77bbbd99ef55d2

## Findings

How this review was made. I read the plan, the identity note, the roadmap and the pointer added to the
note of 2026-11-07. I read the patch TestResults/7b1b.patch up to line 2556, and after that only the
licence hunk; the favicon I viewed as an image. I read every changed file under src/ and tests/ on disk,
and compared each route, each guard attribute, the sign-out form and the order of the shell's parts with
the old lines. I checked the 107 Code 128 symbols against the standard table from memory, not from a
fetched copy of ISO/IEC 15417. I recomputed by hand the check symbol of all eleven test texts. I compiled
and ran nothing. The build, the format check and the test counts are the caller's report, not mine. In
Required changes I count a statement as false only if a later part would act on it; every other
imprecise statement is listed below as an observation.

### What holds (no action)

- Routes and guards are unchanged: /login is [AllowAnonymous] and
  [EnableRateLimiting(AuthController.LoginRateLimitPolicy)] (Login.razor:1,7,10), /sign-out is
  [Authorize] (SignOut.razor:1,5), /not-found and /Error are [AllowAnonymous] (NotFound.razor:1,6;
  Error.razor:1,5), and / is [Authorize(Policy = EnvanexPolicies.CanRead)] (Home.razor:1,5). Only the
  @layout lines changed. Program.cs and CookieSignInService are untouched.
- The shell's sign-out form has the same action, method, antiforgery token and _handler as before
  (AccountActions.razor:12-16). Only a class was added. It is rendered once, and the test now requires
  exactly one (AuthenticatedShellTests.cs:72).
- The shell's order is skip link, then header, then `<main id="main-content" tabindex="-1">`, with the h1
  after the form (MainLayout.razor:15-25). Both order tests were moved to the bar
  (AuthenticatedShellTests.cs:130, 148-150).
- Code128 (Code128.cs):
  - All 107 symbols match the standard table.
  - The check symbol is (104 + sum of value times position) mod 103 (line 47).
  - The stop symbol 2331112 is drawn with its final 2-module bar (lines 30, 58).
  - Empty text, or any character outside ' '..'~', gives null (line 41).
  - All eleven test vectors are consistent; I recomputed check symbols 26, 16, 50 and 95 to 102.
    Together they draw every symbol that code set B can draw (0-102, 104 and 106).
- ShelfLabel:
  - Text that a user typed is safe. Razor encodes all four parameters. The path and the viewBox are built
    from integers only. There is no MarkupString and no inline style (ShelfLabel.razor:8-17).
  - A code of 50 characters is the domain's limit (Product.cs:8). It gets label-code-small and wraps
    (ShelfLabel.razor:40-45; ShelfLabel.razor.css:32, 43-45), and the label grows with it (min-height,
    not height).
  - A code without a barcode keeps its code and price, and that is tested. Such codes exist:
    Product.cs:83 upper-cases with the invariant culture, so a code can hold Ç, Ğ, İ, Ö, Ş or Ü.
- Tokens and classes:
  - Every var(--ev-*) in use is defined (app.css:66-94), and every defined token is used, --ev-scrim
    included (ReconnectModal.razor.css:42).
  - Every class in the markup has a rule or is a framework hook (.dismiss), and every selector matches
    markup.
  - No menu, popover, app.js, CardLayout, badge or Roboto file is left in src/ or tests/, and wwwroot holds
    the seven files that the plan names.
- The pages follow the note's table of values:
  - colours: app.css:69-90;
  - focus ring: app.css:151-154;
  - icons of 20 px with a 1.75 px square-ended line: DemoBadge.razor:9, Login.razor:26,37,
    MainLayout.razor:33.

  The favicon shows the two triangles on yellow, and BrandMark spells E, N, the V triangle, the A triangle,
  N, E, X in currentColor.
- The roadmap's row, paragraph and known-gaps row are true of the code, and so is the pointer in the note
  of 2026-11-07. The source link matches the origin recorded in an earlier plan, and the MIT LICENSE makes
  "açık kaynaklı" true.

### Findings

F1, medium (Required change 1). tests/Envanex.IntegrationTests/Blazor/Code128Tests.cs:58-79, 81-82.
The width helper cannot tell a bar from a space when two drawn rectangles touch, and it skips path data
that its regex does not match.
- Remove `if (i % 2 == 0)` at Code128.cs:58. Every space is then drawn, and the barcode is a solid black
  block. Yet `Widths` reads the touching rectangles as one width each, returns the expected string, ends
  at `Width`, and the theory passes. One space filled exactly passes the same way.
- An extra rectangle such as `M0 0h189v1h-189z` never matches the single-digit regex, so the helper does
  not see it.
- The class summary (lines 9-12) says the bars are compared with another implementation's, so that a
  wrong bar is caught. That is not true for an extra bar.

The caller asked whether the tests would notice one wrong bar:
- caught: a wrong width, a wrong or swapped symbol, a wrong check symbol, a wrong start or stop, a missing
  bar, and bars and spaces swapped (that last one only by the end check at line 76);
- not caught: an extra bar that fills a space.

F2, medium (Required change 2). The login page's h1 does not follow the note as written.
- Where: src/Envanex.Web/Components/Layout/LoginLayout.razor.css:76-80, against
  thoughts/shared/notes/2026-12-25_visual-identity.md:55,57.
- What the note says: "titles outside the shell" are Sofia Sans Extra Condensed, and titles in the shell
  are Sofia Sans 800. The message pages follow it (MessageLayout.razor.css:28-32).
- What the code does: the login page's only h1, "Giriş yap" (also its tab title), is outside the shell
  but is set in the text face. LoginLayout.razor.css:76-80 sets no font-family, so app.css:105 and :128
  apply.
- The plan treats the login layout's title as the slogan (Decision 3, plan:59; StyleSheetTests.cs:91).
  The note does not say so.
- Either the page or the note is wrong. I cannot see the canvas to tell which.

F3, low-medium (observation). The label face's latin-ext file is preloaded on two pages that never use it.
- Where: src/Envanex.Web/Components/Layout/LabelFontPreload.razor:1-2, 6; plan Decision 3 (plan:59-62);
  StyleSheetTests.cs:84-87.
- On /login the label face sets only the slogan (ASCII and ü, LoginLayout.razor:10), the codes (ASCII)
  and the prices (digits, TL, $ and €; U+20AC is in the latin range, app.css:34).
- On /sign-out it sets only "Oturumu kapat" (ASCII).
- None of these characters is in the latin-ext range (app.css:42). So
  sofia-sans-extra-condensed-latin-ext.woff2 is preloaded on those pages and never used. That is the
  "download for nothing" that the component's own comment warns against.
- The font test requires a preload for every url(), so it enforces the waste.
- Two ways out: preload only the label face's latin file, let latin-ext load when a page needs it, and
  name that exception in the font test; or keep it and reword the comment.
- UNVERIFIED: open /login in Chrome with DevTools; the console should warn that this file was preloaded
  but not used.

F4, low-medium (observation). The display titles do not grow when the reader enlarges the text.
- Where: MessageLayout.razor.css:31; LoginLayout.razor.css:30, 117. They are sized in vw inside clamp().
- At 1280 px the message pages' h1 is 112 px. At 200 % zoom, or with the browser's text size doubled, it
  is 115 px.
- On a 360 px phone it grows 1.25 times, because of the 18vw cap. The login slogan grows about 1.7
  times. Body text and the other h1s grow 2 times.
- Under the test of WCAG 2.2 failure F94 (SC 1.4.4), these headings fail.
- Why I list it as an observation and not a fault: the heading is never below 52 px, and the cap is a
  deliberate trade-off for phones (the comment at MessageLayout.razor.css:30).
- The human's look should include /not-found at full width and 200 % zoom.
- UNVERIFIED in a browser; I computed the numbers from the CSS.

F5, low (observation, for 7b2). A long code draws a grey band, not a readable barcode.
- Where: ShelfLabel.razor.css:57-60; Code128.cs:67.
- A code of n characters is 11n+35 modules wide: 189 for the longest example, 585 for 50 characters.
- The bars get at most 45cqi: 126 px on the login page's 17.5rem label, and perhaps 160 to 180 px in
  7b2's panel. One module is then 0.67 px for the example, and 0.2 to 0.3 px for 50 characters.
- That is fine for a picture hidden from assistive technology. But Decision 5 ("a real barcode") and
  Code128Tests.cs:50 ("a wrong one would send the reader to another product") assume that someone can
  scan it.
- 7b2 should decide a length above which no barcode is drawn, or a minimum module width.
- No test covers a code longer than 15 characters, or a long price.
- A price can reach about 26 characters (Product.cs:10). Wrapped at line-height 0.78
  (ShelfLabel.razor.css:70), its two lines may touch. UNVERIFIED in a browser.

F6, low (observation). Decision 1, the light lane (plan:49-54), rests on a premise that does not hold.
- CLAUDE.md gives the light lane to small docs, fix and chore PRs with no new public behaviour. This is a
  large feat that adds public behaviour: a component, an external link, example data and a theme colour.
- The plan's premise is that this part "decides nothing that a plan review could weigh". But:
  - Decision 2 reverses the 7b1 plan's Decision 2 (the whole palette defined up front, so that its
    contrast is checked in one place);
  - Decision 3 replaces the 7b1 plan's Decision 3 (every page preloads every font file);
  - F3 and F4 are the kind of point that a plan review weighs.
- The owner's delegation of 2026-12-22 is on record in the PR 7a plan, so the choice stands as the
  owner's call. The plan should say so, rather than present it as following from there being nothing to
  weigh.

F7, low (observation). Decision 2's list of removed tokens (plan:55-58) is incomplete.
- Also removed: --ev-surface, --ev-border, --ev-text-title, --ev-primary-active, --ev-radius-card,
  --ev-radius-pill and --ev-danger-border.
- "The tints" went, but --ev-danger-tint stays (app.css:85).
- The note's colour for lines, #D3D8DC, has no token. That is consistent with the decision, and 7b2 will
  need one for Radzen.

F8, low (observation). The Goal's "two shelves" (plan:16-17) holds only at 64em wide and 50em high or
more.
- A narrow screen or a low window shows one shelf (LoginLayout.razor.css:98-100, 125-127).
- A small phone shows none: the shelves are hidden below 48em wide and 45em high.

F9, low (observation). The number of requests per page changed, and the 7b1b plan does not record it for
7c.
- The global limiter is one partition of 100 requests a minute for the whole app (Program.cs:103-108).
  The 7b1 plan's Decision 13 (lines 140-143 of the 7b1 plan) records nine requests per first visit as an
  input for 7c.
- app.js is gone and two label-face files were added. By my count from App.razor and the layouts, /login
  and the message pages now make about ten requests, and the shell about eight.
- UNVERIFIED: count them in the browser's network panel.

F10, low (observation). LabelFontPreload is fragile in one way that no test watches.
- Where: LabelFontPreload.razor:4-7. It works through `<HeadContent>`, which rests on sections.
- When several SectionContent components share an id, the outlet renders only the last one rendered
  (Microsoft Learn, "ASP.NET Core Blazor sections"). That HeadContent is built on SectionContent is my
  knowledge, UNVERIFIED.
- A page under LoginLayout or MessageLayout that adds its own `<HeadContent>` would then silently drop the
  preload, or be dropped by it.
- No page does so today, and the font tests read source files, not the rendered `<head>`.

F11, low (observation). Two details of the fallback faces (app.css:47-54, 49, 58) show only until the
fonts load.
- The text face's fallback has no bold face, so weights 600 to 800 are synthesised from Arial Regular
  until Sofia Sans arrives.
- On Android, local("Roboto") and local("Roboto Bold") stand in, with metrics tuned for Arial. The comment
  says "scaled to the same width", which is not so there.
- So the Goal's "Roboto ... gone" has this one exception, before the font loads.

F12, low (observation). Two comments say Code 128 has no Turkish capitals.
- Where: Code128Tests.cs:49; plan:69-70 (Decision 5): "Code 128 has none of them", "a capital that Code
  128 does not have, such as Ç".
- Code set B lacks them, and Code128.cs:35 says exactly that. But Code 128 with FNC4 can carry the
  ISO 8859-1 letters Ç, Ö and Ü; only Ş, Ğ and İ lie beyond it.
- The decision to draw no barcode stays right. Consider saying "code set B".
- UNVERIFIED: no copy of ISO/IEC 15417 was available in this session.

F13, low (observation). Smaller gaps in the label tests.
- ShelfLabelTests.cs:33-44: the no-barcode test does not check the name ("Vida").
- No test ties the svg's viewBox to the barcode's width (ShelfLabel.razor:13). No test notices an empty
  `<path>` either: the test only looks for `<svg`.
- LoginPageTests.cs:177-182 checks that label markup lies between the shelves' opening tag and the h1,
  not inside the element hidden from assistive technology. A label rendered after the shelves' closing
  tag would still pass.

F14, low (observation). Three small points against the note.
- An outline button under the pointer turns #000 (app.css:190-194), where the note says #333333
  (note:49). The canvas may show it so.
- .notice lost the 7b1 border (app.css:238-246), so in forced-colours mode the sign-in error and notice
  have no visible boundary.
- The note's list of template signs names "a radius that everything shares" (note:74-75), while its
  table gives the one 3 px radius that the pages share.

F15, low (observation). src/Envanex.Web/wwwroot/fonts/LICENSE.txt:1 names only the Sofia Sans files in
its copyright line. The Extra Condensed files share the same authors and the same OFL text, so this is
very likely enough. UNVERIFIED against that package's own LICENSE.

## Required changes

1. tests/Envanex.IntegrationTests/Blazor/Code128Tests.cs:58-79. Make `Widths` fail when a space is filled
   or path data is added:
   - assert that the matched bars make up the whole path: the concatenation of the matches equals
     `barcode.Path`;
   - assert that the first bar starts at 0, and that each later bar starts after the previous one ends
     (`start > position`). Then a gap is always written, and the `if` around it goes.

   The proof is a /mutate run on the committed code: with `if (i % 2 == 0)` removed at Code128.cs:58,
   TryCreate_ShouldDrawTheBarsThatAnotherImplementationDraws must fail. Today it passes.

2. Make the login page's h1 and thoughts/shared/notes/2026-12-25_visual-identity.md:57 agree. The human
   checks the canvas and then picks one:
   - (a) If the canvas sets "Giriş yap" in the label face, add `font-family: var(--ev-font-label)` and
     weight 850 to LoginLayout.razor.css:76-80, and check its sizes at full width, 820 px and 360 px.
   - (b) If the canvas keeps it in Sofia Sans, change the note's row so that it names what is set in the
     label face outside the shell: the login page's sentence and the message pages' titles. "Titles
     outside the shell" must no longer cover the login page's h1.
