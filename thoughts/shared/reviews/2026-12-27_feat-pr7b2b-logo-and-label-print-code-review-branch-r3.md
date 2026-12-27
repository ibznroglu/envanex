Verdict: APPROVED
Reviewer: code-reviewer
Scope: whole branch
Range: af62a2480afbd6aec2753f103cc01948c770eb20..f1982eb1f0cdb4821a973d00ced713c3ef30f5db
Head: f1982eb1f0cdb4821a973d00ced713c3ef30f5db

## Findings

### How this review was made

This is re-review r3, a short round on the answer to N1 of r2. Everything but these changes rests on the first two
rounds: r1 at 48e7967 and r2 at c52eb87. Their findings, observations and "What holds" stand. I did not read, trace,
count or judge any of that again.

I read:
- TestResults/7b2b-r3.patch, all of it
- r2's N1, its observations and its Required changes
- ShelfLabel.razor.css:84-98
- the plan at the head, to see the four changed places in their context
- docs/roadmap.md:60-104 and :215-249

To check what the changed sentences claim, and nothing else, I read:
- ShelfLabel.razor:50-54, the code's size by its length
- PrintLabelTests.cs:248-282, PrintAsync and RenderAsync, the helpers of the author's prints
- app.css:354-375, the named page and its margin
- the identity note:90-99
- .github/workflows/ci.yml

The plan and the roadmap on disk hold the patch's added lines, at plan:26-30, :111-113, :198 and :210-225 and
roadmap:232. That the commit holds only these two documents and the r2 review is the caller's word. That is UNVERIFIED
by me. `git diff --stat c52eb873b15db53d0d8b5b09e8945017f8c4f347 f1982eb1f0cdb4821a973d00ced713c3ef30f5db` settles it.

I ran, built and printed nothing. The prints are the author's. I judge them only where the code or another sentence
contradicts them.

### 1. Is N1 met? Yes.

- **The branch the author's prints chose.** r2's required change had three branches. The prints at c52eb87, in Chrome
  with the test's helpers on 100 x 50 mm, choose "the excess is carried over" (plan:212-215):
  - twelve W took two pages, and the margins cut the price on the second;
  - 50 M and 50 W took two pages, the second one empty;
  - WebKitGTK carries the rest over too.
- **That branch asked to correct the O3 answer.** Done: plan:198 now says "Under Non-goals", and plan:215-217 says why
  the first answer was wrong. The trial bullet needs no mark as a 48e7967 result, because that was asked only in the
  branch "cut".
- **The five statements now say one thing:** what does not fit on the paper goes on to another page, an empty edge too,
  and on that page Chrome's margins can cut the price.
  - The Non-goal (plan:28-30): on a roll such a label can be taller than its paper; what does not fit goes on to a
    second label; in Chrome the margins of the dialog can cut the price there.
  - The comment (ShelfLabel.razor.css:87): a fraction of a pixel too high and the label takes a second page. That
    excess is empty min-height, the same case as the empty second page of 50 M and 50 W. By r2's own reasoning (N1:
    an engine treats 1 px and 0.4 to 2.5 mm of empty label alike), that print settles the comment's case too.
  - The author's results: plan:212-215, which end "So the comment is right", and the trial bullet (plan:111-113): the
    12-letter W and M code takes a second page on most rolls, and a 50-character code in two lines takes one page.
  - The answer to r1's O3 (plan:198) points to the Non-goal and no longer says anything of its own.
  - The roadmap row (roadmap:232) has the Non-goal's two sentences nearly word for word, and the same PR, 7b4.
- **Nothing says the opposite any more.** No sentence of the plan, the roadmap or the comment says that the excess is
  cut or stays on its page. Statement (c) of N1 is gone.

### 2. Does a changed sentence say something false, or make another one false? No, as far as I can show.

Checked against the code:
- **"the code's size goes by the number of its letters and not by their width"** (roadmap:232): true.
  ShelfLabel.razor:50-54 switches on `Code.Length` alone.
- **"The label that it went by had a name of one line, and a name of two lines leaves less room"** (plan:216-217): not
  contradicted.
  - RenderAsync gives every label of the prints a name of 200 characters (PrintLabelTests.cs:263, :269).
  - On paper the name is clamped to two lines (ShelfLabel.razor.css:92-98).
  - So the new prints had a name of two lines, as the account needs.
- **"in Chrome the margins of the print dialog can cut the price there"** (plan:29, roadmap:232): not contradicted.
  - The margin of 0 belongs to the named page `label` (app.css:358-360), which body asks for (:371).
  - The helper prints with 10 mm on every side, standing for the dialog's margins (PrintLabelTests.cs:248-260).
  - So a second page that is not a `label` page has those margins. That Chromium does not name it so is runtime
    behaviour. The author's print speaks for it; UNVERIFIED by me.
  - "can" is the right strength, because a dialog set to no margins cuts nothing.
- **"On a roll" (plan:28) and "taller than its roll" (roadmap:232):** the right scope. On a sheet the label is
  100 x 50 mm on 297 mm of paper (r2, What holds).
- **PR 7b4:** roadmap:68 and :98-100 describe 7b4 by its main content and claim no complete list. The plan sent smaller
  points there before (plan:81-82, :202). Nothing there becomes false.
- **The identity note:** The label on paper (note:90-99) says nothing about a label taller than its paper.
- **"CI shows it"** (plan:223): ci.yml runs `dotnet test` on ubuntu-latest (:11, :28-29), the run that r2's O2 named.
  That the browser tests run there, and do not skip, is UNVERIFIED. The BrowserTests line of the PR's CI run settles
  it: Failed: 0, Skipped: 0.
- **O5 (plan:225):** it rests on the author's reading of the file, UNVERIFIED by me.
  `file src/Envanex.Web/wwwroot/favicon.png` and the alpha of pixel (0,0) settle it, as r2 said.

### Observations (brought by this change; none asks for a change before the merge)

**O1. The plan's 50 W print and r2's O3 cannot both hold for a code of four lines.** plan:214-215. Low, UNVERIFIED.
- The plan says: "Codes of 50 M and of 50 W took two pages as well, the second one empty."
- r2's O3 stands. It estimates that 50 W takes four lines, that the label is then 59.95cqi high, and that "its price
  is in the part past a 2:1 roll". Carried over, that price would be on the second page, which would not be empty.
- So either the print's code took three lines, because a W is narrower than r2's estimate of 0.64 em, or r2's height
  or the report is wrong.
- N1 does not depend on it. The Non-goal and the roadmap say only that what does not fit goes on and that the margins
  can cut the price, and that holds either way.
- PR 7b4 does depend on it: it needs to know whether a 50 W label loses its price.
- To settle it, say beside "50 W" in the plan how many lines the code took in that print, and whether its second page
  holds the price.

**O2. "Only ... takes two lines" now reads against the sentence after it.** plan:111-113. Low.
- The changed sentence says that the 50-character code "takes two lines". The sentence before it, which did not change,
  says "Only a code of twelve letters that are all W and M takes two lines".
- Both facts hold. At 12 characters the code has the large size, made for one line; at 50 it has the small one, where
  two lines are its normal case (ShelfLabel.razor:50-54; the Non-goal's "more than two").
- The plan does not say that two lines are a long code's normal case, though. A reader of the bullet alone meets two
  codes in two lines after "only".
- Wording such as "takes a line more than its size is made for" would remove the clash. It is not required, because no
  fact is false.

## Required changes

None. N1 is met. No changed sentence is shown false, and none makes another sentence of the plan or the roadmap false.
