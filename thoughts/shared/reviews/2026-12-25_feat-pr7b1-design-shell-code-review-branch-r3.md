Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: ff77d2a395017e3e5e2237e2ed6bcd22b317d263..633a0f1ed40008fd54c0d88c2d0f3db9c8e82f36
Head: 633a0f1ed40008fd54c0d88c2d0f3db9c8e82f36

Round r3 of the branch review. Plan: thoughts/shared/plans/2026-12-24_pr7b1-design-tokens-and-app-shell.md.
- r1: thoughts/shared/reviews/2026-12-25_feat-pr7b1-design-shell-code-review-branch.md, NEEDS_REVISION on 177a2de.
- r2: thoughts/shared/reviews/2026-12-25_feat-pr7b1-design-shell-code-review-branch-r2.md, APPROVED on d0a5169.

What this round read:
- TestResults/7b1-v4.patch, and the four files it changes, in the working tree:
  - the plan;
  - MainLayout.razor.css;
  - AccountActions.razor;
  - SignOut.razor.
- This session's git status gives the tree as clean at 633a0f1, and each file matches the patch's new side.
- I read MainLayout.razor.css in full, because its moved rules act together with lines that did not change.
- To measure the header and the menu, and to check the new sentences, I also read these. I did not judge them again:
  - MainLayout.razor, AccountActions.razor.css, DemoBadge.razor, app.css, PageHeading.razor, Home.razor(.css),
    BrandMark.razor(.css) and app.js;
  - AuthenticatedShellTests.cs:63 and :76, for the seams;
  - EnvanexAuthenticationEvents.cs:43;
  - the visual note, and research RZ7;
  - the compiled scoped stylesheet, obj/Debug/net10.0/scopedcss/Components/Layout/MainLayout.razor.rz.scp.css. It is
    a build artifact of unknown time, and its rules match the source line for line.
- "plan :N" and "css :N" refer to the plan and MainLayout.razor.css at Head.

What rests on r1 and r2, and was not read or judged again:
- From r1:
  - R1 to R6 (its A);
  - Login.razor, the routes and the guards (B);
  - the menu, the order of header and heading, and the skip link (C1 to C3, C8);
  - the tests and their isolation (D1, D3);
  - the first commit's seams (F);
  - its E items.
- From r2:
  - its section 1 (r1's three required changes are met);
  - in 2.1, the arithmetic of the header's max-width (css :120-122);
  - 2.2 to 2.8;
  - section 3, except the two precisions this patch takes up;
  - section 4.
- Every runtime item of r1 and r2 stays UNVERIFIED, with the command each gives.

No shell: I built, ran and diffed nothing.
- The build without warnings, the format check, the 61 tests of the Blazor folder and the author's measurements in
  Chrome (plan :175-179, :377-381) are reports.
- The patch changes no test, so the count is the one r2 read.
- Every width below is my estimate, from the CSS and from Roboto's advance widths, and so UNVERIFIED. DevTools settles
  each one.

## Findings

### 1. Question 1: r2's 2.1 is answered (by reading)

How I measured (estimates):
- W is the width of the shell's body: the window minus the 240 px panel. The header's limit is M = 0.6(W - 64) - 16
  (css :122).
- `/` is short (Home.razor, Home.razor.css), so no vertical scrollbar takes width.
- The header's items:
  - the demo badge with its detail, about 150 px (app.css:238-248, DemoBadge.razor:8-15);
  - the account's icon and its gap, 26 px;
  - two gaps of 12 px;
  - the header's button, about 107 px (css :138-142).
- With the text at 200 % the root font size doubles, and px values stay. The badge is then about 260 px, and the
  button about 160 px.
- The foot of the menu, from 768 px to 1279.98 px:
  - The panel's content box is 240 - 24 - 1 = 215 px (border-box, app.css:71-75).
  - It holds the account, whose email gets up to 189 px and then an ellipsis (AccountActions.razor.css:5-6, :9-13).
  - It holds the button, 215 px wide and 44 px high (css :215-218, app.css:135).
  - The badge is hidden there (css :207-209), so the foot is the same for both accounts.
  - With the text at 200 %, the button's content (about 152 px) still fits its 181 px inside.

| Window | M | Header, demo account | Header, another account | Foot of the menu |
|---|---|---|---|---|
| 768 px | 262.4 px | the badge only: about 112 px left; about 2 px with the text at 200 % | nothing: an empty header, 0 px wide | email (up to 189 px) and button, for both accounts |
| 1279 px | 569 px | the badge only: about 419 px left; about 309 px at 200 % | nothing | the same |
| 1280 px | 569.6 px | badge, email and button: the email gets about 262 px; about 100 px at 200 % | email and button: the email gets about 425 px; about 370 px at 200 % | hidden (css :91-95) |

- The header no longer runs out of room.
  - Below 1280 px it holds at most the badge.
  - At 1280 px, the first width at which it holds the account, it has 569.6 px.
  - For comparison, r2 had the email at 0 px near 768 px, and the content about 19 px past the header's box. The
    author measured 17.5 px.
- M grows with the window. So 768 px is the tightest point of the middle range, and 1280 px of the top one.
- 1280 px is the lowest of Radzen's steps that holds the demo account with the text at 200 %.
  - At 1024 px (md), M = 416 px.
  - At 100 % that holds the demo account: the email gets about 109 px.
  - At 200 % the header's button would stand about 28 px past the header.
- Thin place (low, UNVERIFIED): at 768 px with the text at 200 %, the badge is about 260 px wide in a 262.4 px header.
  - That margin is smaller than my estimate's error.
  - On a page that scrolls, a classic scrollbar takes about 15 px, and M drops to about 253 px. The badge would then
    pass the header's box by a few px, into the 32 px margin, and overlap nothing.
  - The author reports that nothing passes (plan :177-179).
  - To settle: open DevTools at 768 px and set the html font size to 32px. On `/` and on a page that scrolls,
    compare the right edge of `.shell-header .badge` with the header's content box.

### 2. Question 2: every changed line of MainLayout.razor.css is right in all three ranges

How the rules meet. In the compiled stylesheet (rz.scp.css:93, :197, :207, :220, :250), each competing pair has the
same selector shape, so their order in the file decides:
- css :197 (`.menu-account` shown) wins over :91-95.
- css :220 (`.header-account` hidden) wins over :127-132.
- Below 768 px, css :250-252 (the badge shown) wins over :207-209, because the narrow block comes later.
- Each of them outranks app.css's `.badge` by specificity.
- The header's DemoBadge (MainLayout.razor:54) is outside `.menu-account`, so :207-209 never reaches it.

Below 768 px, both blocks apply:
- :197-205 and :211-218 give the drawer's foot exactly what the narrow block gave it before.
- :250-252 undoes :207-209, so the drawer still shows the badge, with its detail.
- :220-222 hides the header's account, as the narrow block's combined rule did. That rule (:254-256) now holds only
  the badge's detail.
- :42 now gives the drawer its 100dvh. A browser without dvh uses the base 100vh, as before.
- Forms: the header's is hidden. The menu's is shown while the drawer is open, because :233-235 hides the closed
  drawer. With the drawer open, exactly one form is shown.

From 768 px to below 1280 px, only the wide block applies:
- :197-205 puts the account at the foot of the panel, by `margin-top: auto` in the column menu.
- :207-209 hides the panel's badge. The header keeps its own.
- :220-222 hides the header's account.
- :42 makes the panel 100dvh instead of 100vh.
  - On desktop the two are the same.
  - On a tablet whose toolbar shows, 100dvh keeps the button at the foot inside the visible area. This is my reading
    of the spec (UNVERIFIED).
  - The change is right, and the new foot needs it.
- Forms: the menu's is always shown, because the panel is not a drawer here.
  - A popover left open from a narrow window shows the same form, and the header's stays hidden.
  - So exactly one form is shown.
  - This range needs no popover support at all.

From 1280 px, neither block applies:
- :91-95 hides `.menu-account`, and :127-132 shows the header's account. Nothing shows `.menu-account` here, with
  the popover open or not.
- :42 changes nothing on desktop.
- Forms: the header's. Exactly one.

Edges. Both queries are max-width, over a complete base state.
- A fractional width such as 767.99 px or 1279.99 px falls into the wider state.
- So no width shows both forms. Only the closed drawer shows neither.

No leftovers.
- The narrow block no longer sets the menu's height, `.menu-account` or `.header-account`.
- The one rule that sets a value back (:250-252) does so on purpose.

### 3. Question 3: the new and changed sentences are true of the code

True:
- css :1-2.
  - 768 px and 1280 px are Radzen's sm and lg. This rests on research RZ7 (:68), from its reading of Radzen's source,
    which I did not read.
  - "can be too narrow" matches section 1.
- SignOut.razor:10-14.
  - The browser session's cookie is cleared in two places only. One is this page (SignOut.razor:42, through
    CookieSignInService.cs:107-111). The other is the check (SessionCookieValidator.cs:115).
  - The REST API's logout revokes refresh tokens (AuthController.cs:62-63).
  - The 403 body links to /sign-out (EnvanexAuthenticationEvents.cs:43).
- Decision 4 (plan :96-101). It names only the email and the button for the foot, which is exact. The badge stays in
  the header, where the visual note's decision 4 puts it.
- Decision 11 (plan :131-136).
  - There are four items, and section 2 bears out the fourth.
  - "The drawings show 1280 px and 360 px" is UNVERIFIED. The drawings are a private artifact, and no file in the
    repository names their widths.
- How the change arrives (plan :156-160).
  - The patch says it is made for d0a5169, and it changes no file under tests/.
  - The tree ids are UNVERIFIED. `git rev-parse 633a0f1:src 633a0f1:tests 16ddd4d:src` should print
    62f420c4cdf730ace1883962182a2bc3e4d18bff, c568fc6e78427de20bde1e7516727a4a3d12dc6c and
    95b90d93b84beef14ecafe59cf0e92a7d27771d5.
- The trial (plan :177-179). It is a report, and the plan says so. It agrees with section 1, including the thin place
  at 768 px and 200 %.
- The new row of What checks the pages (plan :189). It is true as an arrangement: Validation has the look at full
  width and at 820 px (plan :297-302). See 4.1.
- The human's look (plan :301-302). At 820 px, M = 293.6 px. The foot holds the email and the button, and the header
  holds the badge.
- Step 3 of Pipeline and order (plan :311-314).
  - r1 asked for changes. r2 approved, and found 2.1.
  - The session's git log shows e39bcfe and d0a5169 for r1, and 16ddd4d and 633a0f1 for r2.
  - That each commit holds only its own half is UNVERIFIED. `git show --stat 16ddd4d 633a0f1` settles it.
- The end of Branch review response (plan :375-385).
  - It matches r2: the verdict and its head, 2.1, and section 3, whose precisions r2 calls true in their context.
  - "What the colour test would miss occurs in no stylesheet today" still holds. The new rules use only
    var(--ev-border) and var(--ev-text), and both are defined (app.css:35, :38).
  - The author's 17.5 px agrees with r2's estimate of about 19 px.
  - The shorter badge's "two letters" agrees with my estimate of about 30 px for the email.

Precisions (low, observations; each is true in its context):
- css :195, "The header keeps the badge here, so the menu does not repeat it".
  - It is true from 768 px to 1279.98 px, where :207-209 takes effect.
  - The block also covers widths below 768 px. There :250-252 shows the badge in the drawer again, and neither line
    says why.
  - A reader could take :250-252 for a leftover that contradicts :195. A word on why the drawer keeps its badge would
    explain both lines.
- AccountActions.razor:3-4, "in the menu for a screen where the header has no room for it".
  - CSS shows that copy at every width below 1280 px. With the text at 100 %, the header would hold an account well
    below 1280 px.
  - "can be too narrow", the wording of css :1-2, would be exact.
- plan :380-381, "It keeps the button in its place". That holds with the text at 100 %.
  - Take 768 px with the text at 200 %. The shorter badge (about 110 px), the two gaps and the button (about 160 px)
    need about 294 px, and the header has 262.4 px.
  - So the button would also stand about 30 px past the padding (UNVERIFIED).
  - The plan's conclusion stands, and is stronger for it.
- plan :177-179, "at both text sizes nothing in the header overlaps". By my estimate this is true of `/`, whose
  heading is the short "Ürünler" (Home.razor:7).
  - Below 768 px with the text at 200 %, the short badge (about 110 px, plus the header's 8 px) is wider than the
    heading's 96 px right padding (css :274).
  - A heading that fills its line would run about 20 px under the badge. No such heading exists today (UNVERIFIED).
  - That rule did not change, and r2's 2.2 judged it at 100 %. I note it only because the sentence covers that range.

### 4. Other observations

4.1 The look misses the two tightest widths (medium, process).
- The new row (plan :189) is about "every width from 768 px". The look covers full width and 820 px (plan :297-302).
- It misses the two widths where the header has least room:
  - 768 px, the badge's tightest point (section 1);
  - 1280 px, where the account comes back to the header.
- Only the author's trial, which is a report, covers them. r2 asked for 768 px.
- To settle section 1's thin place, add 768 px and 1280 px to the look, signed in as the demo account, with the text
  at 100 % and at 200 %.

4.2 An empty banner (low).
- For an account without the badge, the `<header>` holds nothing from 768 px to 1279.98 px. The menu button and the
  header's account are display: none, and DemoBadge renders nothing.
- A screen reader lists a banner landmark with no content.
- This breaks no WCAG A or AA criterion. Nothing shows on screen, because the header is 0 px wide.

4.3 The heading keeps its 60 % (low).
- From 768 px to 1279.98 px, the header holds at most the badge (about 150 px, or 260 px at 200 %), or nothing.
- Yet the heading still leaves 60 % of main free (css :157).
- At 768 px that leaves the heading about 186 px, so a long title wraps sooner than it needs to. This is a choice, not
  a fault.

4.4 Block order and tests (low).
- The drawer's badge depends on the narrow block coming after the wide one. With the two swapped, the drawer would
  lose its badge, and no test would fail.
- The tests read markup, not layout, as What checks the pages says (plan :186-189).
- The look at 360 px as the demo account would catch it (plan :299-300), and so would 7b2's browser tests.

### 5. Seams

- The two forms now split at 1280 px instead of 768 px. These still hold:
  - AuthenticatedShellTests.cs:63, "for a wide and for a narrow screen";
  - its :76, "one sign-out form for each of its two widths";
  - Signatures (plan :242-243);
  - MainLayout.razor:6-8, which speaks of the menu's two forms.
- Decision 6 (plan :105-106) holds. From 768 px to 1279.98 px the visible button sits in the nav, before the h1. The
  h1 still follows both forms in the markup.
- C4's summary (plan :361-362) and the header's max-width (css :120-122) did not change, and both still hold.
- R3's question 53 asks for one scale of breakpoints (plan :53-57). Both breakpoints are on Radzen's scale.
- No file outside the patch still speaks of one breakpoint. I searched src, tests and docs.

## Required changes

None.
