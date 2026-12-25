Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: ff77d2a395017e3e5e2237e2ed6bcd22b317d263..d0a5169b321f9ea0ca5edcb6aad11046828665b3
Head: d0a5169b321f9ea0ca5edcb6aad11046828665b3

Re-review r2 of the branch. Plan: thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md. First
review ("r1"): thoughts/shared/reviews/2026-12-25_feat-pr7b1-design-shell-code-review-branch.md, on 177a2de.

What this round read: exactly what TestResults/7b1-v3.patch changes. That is the plan, roadmap row :222, and
eight files: App.razor, MainLayout.razor, MainLayout.razor.css, SignOut.razor, app.css, AuthenticatedShellTests.cs,
PageMarkupTests.cs and StyleSheetTests.cs.
- I read the eight files in the working tree. This session's git status gives it as clean at d0a5169, and each
  file matches the patch's new side.
- To judge the header's width, I also read PageHeading.razor, Home.razor, AccountActions.razor(.css) and
  DemoBadge.razor. I did not judge them again.
- "plan :N" and "roadmap :N" are the files at Head.

What rests on r1 and was not read or judged again:
- R1 to R6 (r1 A).
- Login.razor, AccountActions.razor, the routes and the guards (r1 B).
- The menu, the order of header and heading, and the skip link's behaviour (r1 C1 to C3), and C8.
- The tests this patch does not touch, and the isolation between test classes (r1 D1, D3).
- The first commit's seams (r1 F).
- Every r1 E item that the patch does not touch.
- r1's runtime items. They stay UNVERIFIED, with the commands r1 gives. The plan now reports the author's Chrome
  trial of several of them (plan :356-359). That is a report, not evidence.

No shell: I built, ran and diffed nothing. The build without warnings, the format check and the 61 tests of the
Blazor folder are the caller's report. By reading, the folder holds 61 cases (7 + 3 + 5 + 11 + 5 + 2 + 28), which
agrees. Tree ids, test outcomes and browser behaviour below are UNVERIFIED unless I name a source.

## Findings

### 1. The three required changes of r1

RC1: met.
- SignOut.razor:10-14 now speaks of "The one sign-out that a user asks for".
- It names SessionCookieValidator as the place where a session that fails its check ends. That is true:
  RejectAsync rejects the principal and signs out, which clears the cookie (SessionCookieValidator.cs:109-118).
- One precision about scope is in section 3.

RC2: met, by its first option (widen the pattern).
- StyleSheetTests.cs:19-22 adds hwb, lab, lch, oklab, oklch, color and color-mix to rgb(a) and hsl(a).
- It adds every named colour (:144-148) and lets `transparent` (:146) and `currentColor` pass.
- The test reads only declaration values, after comments and strings are blanked (:133-138).
- A control of its own follows (:44-53).
- Decision 2's "a test holds them to it" (plan :87) now holds for what Tests to add names exactly (plan :266-268).
- The old comment that overstated the pattern is gone.

RC3: met, all four.
- app.css:1-4 names four parts, and they are in that order:
  - the font faces (:9-27);
  - the tokens (:29-69);
  - the base elements (:71-128);
  - the building blocks (:130-270).
- app.css:1-4 also defines a building block as a look that any page may ask for, "even if only one page asks for
  it today". That covers .notice, .field, .badge, .icon-button and .button-outline.
- app.css:272 now says the framework renders the element empty and the second rule (:281-283) gives it its text.
- AuthenticatedShellTests.cs:12-15 names the shell around the signed-in pages.
- plan :179 says "the main landmark". PageMarkupTests.cs:48 and AuthenticatedShellTests.cs:137-139 test it.

### 2. The changed code

2.1 The header's width (MainLayout.razor.css:118-120). The arithmetic is right. It has a side effect: medium,
UNVERIFIED.
- Arithmetic. W is the shell body's width: the window minus the 240 px menu.
  - The header ends 32 px before the cell's right edge. Its left edge is therefore at least
    W - 32 - (0.6(W - 64) - 16) = 0.4W + 22.4.
  - The heading's text ends at 32 + 0.4(min(W, 1236) - 64). While main is not capped (W <= 1236, a window up to
    about 1476 px), that is 0.4W + 6.4, so the gap is exactly 16 px.
  - Above that width the heading stops at 500.8 px, and the gap grows.
  - With `overflow-wrap: anywhere` (2.2) the text cannot leave its area. Plan :350's "stays 16 px clear of a
    heading of any length" holds, and so does the comment at :100-101.
- Side effect. The rule takes 54.4 px from the header at every width from 768 px. Near 768 px, the demo account's
  header no longer holds its contents. At a 768 px window, W = 528, and the header gets 262.4 px instead of the
  316.8 px it had at 60 %. Its contents:
  - the badge. It cannot shrink (`white-space: nowrap`, app.css:247), and it shows its detail from 768 px on,
    because :239 hides the detail only below that width. About 10 + 14 + 6 + 110 + 10 = 150 px.
  - two gaps of 12 px (:117, :128).
  - the sign-out form, which cannot shrink (`flex: none`, :133). About 107 px.
  - the account span (`min-width: 0`, AccountActions.razor.css:5), which gets what is left.
- These need about 281 px before the email gets any room. My text widths are estimates from Roboto's advance
  widths, so the following is an estimate:
  - The email gets 0 px up to a window of about 840 px. Under the old rule it kept an ellipsis.
  - Up to about 800 px, the header's content runs about 19 px past its box, into the 32 px margin.
  - The 18 px user icon spills out of the 0 px account span, and its right edge lies under the button.
  - At 100 % zoom this causes no horizontal scroll.
- Nothing covers that range now:
  - The plan's trial line "Nothing overflowed between 320 px and 1920 px, nor with the text at 200 %"
    (plan :171-172) predates this change. For this answer, only the tests that render pages ran again
    (plan :166-167).
  - The human's look covers full width and 360 px (plan :289-292), not 768 to 880 px.
- To settle: sign in as the demo account and open `/` in DevTools device mode at 768 px and at 820 px. Look at
  the email, and at the button's right edge against the page's 32 px right padding.
- If it shows, two cheap answers:
  - hide `.badge-detail` in the header below a wider width, as :239 already does below 768 px;
  - or let the badge shrink, with an ellipsis.

2.2 The heading's two rules: right.
- `overflow-wrap: anywhere` (:157):
  - The h1 is a flex container (:151), so its text is an anonymous flex item. That item's minimum width is its
    min-content width.
  - Unlike `break-word`, `anywhere` lowers that width. A word longer than the text area therefore breaks instead
    of running under the header.
  - The property is inherited, so the anonymous item gets it. Nothing resets it below 768 px.
- `min-height: 56px` (:257):
  - The narrow header keeps `height: 56px` (:247).
  - Its menu button (4 + 44 px) lies inside the heading's 52 px left padding. The badge without its detail
    (about 74 px, plus the header's 8 px) lies inside its 96 px right padding (:259).
  - So a heading that grows taller meets neither, and its background and border grow with it.

2.3 The close button's rule (:95-98): right.
- It is more specific than the `display: none` at :89-93 wherever the scope attribute goes. Below 768 px it sets
  the same value as :214-217.
- It matters only for a menu that is open from 768 px on. That happens only when a window grows while the drawer
  is open. The menu is then in the top layer, and the button now closes it.
- A browser without `:popover-open` drops the rule, which changes nothing there.
- Decision 4's browser floor (plan :98-99) matches my knowledge of when the popover API shipped. No source in this
  session confirms it (UNVERIFIED). MDN's compatibility data for the `popover` attribute would settle it.

2.4 The skip link's address (MainLayout.razor:81): right.
- At `/` it renders `./#main-content`. Against `<base href="/">` that resolves to `/#main-content`, the same
  document, so only the fragment changes, as before.
- With a query, `./?x=1#main-content` still names the same document.
- A relative reference that starts with "." cannot start with a scheme or with "//". A path like `javascript:...`
  or `//host` therefore comes out as a path on this site, which closes r1 C7.
- The tests protect both:
  - AuthenticatedShellTests.cs:180 now requires the `./`, so a version without it fails.
  - :134 fails if the link moves after `<nav`, or if no `<nav` is found (IndexOf gives -1).

2.5 The two preloads (App.razor:11-12): right.
- Both hrefs resolve to the URLs that app.css:14 and :23 resolve to, because app.css is served from the root.
- Both carry `as="font"`, `type` and `crossorigin`.
- Every page shows Latin Extended letters, so neither preload goes unused:
  - Giriş (Login.razor:21);
  - istediğinizden (SignOut.razor:19);
  - Aradığınız (NotFound.razor:10);
  - oluştu (Error.razor:7);
  - İçeriğe (MainLayout.razor:17).
- The test compares the two lists without regard to order (StyleSheetTests.cs:83-85), so a missing or extra
  preload fails it.
- That the browser reuses both preloads stays UNVERIFIED (r1 E, with its check).

2.6 What counts as a colour (StyleSheetTests.cs:18-22, :133-148, :165-169): right for what the plan says
(plan :266-267).
- Where it looks: inside declaration values only (:168-169), after comments and double-quoted strings are blanked
  (:165-166). Selectors, property names, media queries and @font-face descriptors stay outside, so `#fade` or
  `#blazor-error-ui` cannot count.
- What it counts:
  - a `#` with 3 to 8 hexadecimal digits;
  - eleven function names;
  - the named colours, in any case, but not inside a longer word or a token. The lookarounds at :20-21 keep
    `--ev-...` and `white-space` out.
- The names come from KnownColor. Microsoft Learn's KnownColor page for net-10.0 lists:
  - 140 web colours (values 28 to 167);
  - RebeccaPurple (175);
  - Transparent (27);
  - system colours (1 to 26, and 168 to 174).
- Leaving out Transparent and the system colours keeps 141. Seven of those contain "Gray", and their "Grey"
  spellings make 148: CSS's list.
- That IsSystemColor is true for exactly those two ranges is my reading of the runtime, and the count was not run
  (UNVERIFIED).
- What passes: `transparent`, `currentColor` (not a KnownColor) and `var(--ev-*)`.
- Not caught (low; none occurs in today's stylesheets):
  - CSS's own system colours, such as Canvas, CanvasText, AccentColor, LinkText, and the deprecated ButtonFace or
    Highlight. These are not CSS named colours, and the system colours are left out on purpose. `light-dark()`
    with such arguments passes too.
  - A colour in a value that also holds a colon outside double quotes, such as
    `background: red url(data:...)` or `url(https://...)`. The pattern at :168 cannot match before that colon, so
    `red` goes unread. The only url()s today are quoted (app.css:14, :23).
- Counted although they are not colours, so the test fails rather than misses: a single-quoted string, a
  `url(#id)` reference, an unquoted font family named like a colour. No stylesheet has a single-quoted string
  today; the only apostrophes are in comments.

2.7 Would the control fail if that rule went blind? Yes.
- ColoursIn_ShouldTellAWrittenColourFromAnythingElse (:44-53) fails if the rule stops seeing colours altogether,
  or loses any one of its parts:
  - hexadecimal, written in capitals (:46);
  - functions, in the space syntax, with one value closed by `}` (:47-48);
  - names: a compound name, the Grey spelling and mixed case (:49). Without IgnoreCase, both :46 and :49 fail;
  - the blanking (:51). Without comment blanking it reads `red`. Without string blanking it reads `Tan` and
    `Snow`. Reading outside values, it counts `#fade`.
- :50 holds what must pass.
- With the guard at :29 (more than ten colours in the tokens), the main rule cannot pass by seeing nothing.
- Gap (low): eight of the eleven function names have no case. Dropping rgba, hsla, hwb, lab, lch, oklab, color or
  color-mix from :20 would stay green.

2.8 PageMarkupTests.cs:49 and :73-74: right.
- `<h1[ >]` counts an h1 whatever it holds, so a second h1 with nested markup now fails (r1 D2).
- PageHeading.razor:5 is the only h1 under Components.

### 3. New and changed comments and sentences

True of the code:
- SignOut.razor:10-14.
- MainLayout.razor:79-80.
- MainLayout.razor.css:95 and :100-101 (now true, see 2.1).
- App.razor:9-10.
- app.css:1-4 and :272.
- AuthenticatedShellTests.cs:12-15, and the message at :134.
- StyleSheetTests.cs:18, :29, :44, :133 and :140-143, with the precisions below.
- PageMarkupTests.cs:49.

True in the plan, sentence by sentence:
- Goal :26 and :32. DemoBadge.razor:6 keys on the marker.
- Decision 3 :94-95, by 2.5.
- Decision 4 :98-99: see 2.3.
- Decision 7 :105-107, by 2.4.
- Decision 11 :132-133. EnvanexAuthenticationEvents.cs:43 says "oturumu kapatın".
- Decision 12 :135-136. There are six new cases (38 + 6 = 44), and StyleSheetTests holds 3 facts + 6 + 19 = 28.
- How the change arrives :153-155. The tree ids are UNVERIFIED: `git rev-parse d0a5169:src d0a5169:tests`
  settles them.
- What checks the pages :179. Each item there has a test.
- Tests to add :252-253 and :266-270.
- Validation :282-283. The arithmetic holds; the run is the tester's.
- Pipeline :302-306.
- Review response :328-329 and :332-333.
- Branch review response :336-362. Each item matches the patch and r1's numbering. Its reason for R4 (a) holds:
  the roadmap lists no inputs for 7c's limiter (roadmap :68, :96-97).
- roadmap :222 now names PR 7b4, as plan :70 does.
- plan :166-169 and :356-359 are the author's reports, and the plan says so.

Precisions (low, observations). Each is true in its context:
- SignOut.razor:10, "The one sign-out that a user asks for": this holds for the browser session. The REST API has
  its own, `POST /api/auth/logout` (AuthController.cs:62-63), which revokes a refresh token. The wording is the
  one r1 proposed, and r1 did not weigh that endpoint. "The one sign-out of a browser session that a user asks
  for" would be exact.
- SignOut.razor:11-12 still calls the 403 body "the access-denied page", while plan :17 and roadmap :222 say it is
  not a page yet. The wording is unchanged, and r1 passed it.
- AuthenticatedShellTests.cs:13, "The shell around the signed-in pages": /sign-out is a signed-in page that has
  the card. This is also r1's proposed wording. It reads as the shell's own name for itself
  (MainLayout.razor:4).
- StyleSheetTests.cs:133, "comments and strings aside", means double-quoted strings only (:165). A single-quoted
  string is read, which can only make the test fail.
- StyleSheetTests.cs:18, "or by its name": CSS's system colours are names, and they pass (2.6).
- MainLayout.razor.css:118-119 equates the grid cell's 100 % with main's width. That holds up to a window of about
  1476 px. Beyond it, main stops at 1236 px while the header follows the window's right edge, so the 16 px only
  grows.
- The C4 summary in Branch review response (plan :350-351) does not say what the header gave up (2.1).

### 4. Seams

- No leftovers:
  - The old test name, Fonts_ShouldExistAndIncludeTheOneThatEveryPagePreloads, appears only in r1.
  - No other test or file reads the skip link's address.
  - The new rule at :95-98 and the narrow query's rule at :214-217 agree.
- The answer changes one thing that the first commit built in a way the plan does not mention: the header's room
  (2.1).
- The session's git log shows e39bcfe (docs) and then d0a5169 (fix) on top of 177a2de. That each commit holds only
  its own half is UNVERIFIED: `git show --stat e39bcfe d0a5169` settles it.

## Required changes

None.

The one finding that may need a change is 2.1, and it is UNVERIFIED. The human's look in step 4 (plan :304) can
settle it before /security-review: sign in as the demo account and look at `/` at 768 px and at 820 px. If the
email is gone, or the button stands past the page's right padding, 2.1 goes to the coder.
