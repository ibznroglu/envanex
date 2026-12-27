# Visual identity decisions

- **Date:** 2026-12-25
- **Status:** decided by the project owner: logo 3 and direction A, "Etiket", out of five logos and three
  directions. This note records what is seen. It approves no security, hosting or data decision.
- **Changed by the owner on 2026-12-26:** the logo's two triangles have a colour each, a product's label can
  be printed, and the window for a lost connection is to say other things. **On 2026-12-27:** the icon in the
  browser's tab stands on white and no longer on yellow. Each has its place below.
- **Source:** the canvas "Envanex logo ve yeni tasarım" (a private claude.ai artifact), its pages
  "Logolar", "A Etiket" and, for the colours of the triangles, "Logo renkleri". The canvas shows how the pages
  look and answer. It is not production code and not a Radzen integration, and its products and prices are
  examples.

## What it replaces

It replaces the look in `2026-11-07_pr7-visual-design-decisions.md` ("the first note"), which the owner
found mediocre once it was built. Of that note:

| Part of the first note | Now |
|---|---|
| Decision 1 and the table "Direction B values" | Replaced by this note |
| Decision 2, Radzen's free Material theme as the base of the grid | Replaced in PR 7b2: the grid is Radzen's, and its look is the app's own (that PR's plan, Decision 5) |
| Decision 3, the demo as one click and no credentials on the page | Stays |
| Decision 4, the demo state as an amber badge and an amber notice | The words stay in the header, as information and never as a warning. They have no colour of their own: an information icon and bold text on the bar. The first-arrival notice takes these tokens too |
| Decisions 5 and 6, products after sign-in and the light theme only | Stay |
| Constraints: a semantic token for the demo, separate from the warning's | Met in another way: the demo has no colour, so it cannot be taken for a warning |
| Constraints: the three adaptations of the Material theme, no dark variant | Without the theme there is nothing to adapt. The rows are 46 px, and there is no dark variant |
| Application acceptance checks | Stay, except the frozen Code column at 360 px: a phone shows a list, not a table that scrolls sideways |
| Open points and the hosting measurement | Stay |

## The idea

A warehouse already has a visual language: the shelf label. It says a product's name, code, barcode and
price, in black on white, and it can be read from two metres. Envanex looks like that label. The label is
the one ornament, and it is made of the product's own data.

## The logo

ENVANEX in straight-cut capitals. The V and the A are two solid triangles, ▼ and ▲: stock going out and
stock coming in, which is what the app keeps track of. ▼ is brick red and ▲ is cobalt blue, and the other
five letters have the colour of the text around them. On its own the pair stands in the same two colours: as
the browser tab's icon and in the window for a lost connection. The mark has no gradient, outline or shadow.

The icon is a white square with round corners. It was yellow at first, and the owner found that the pair does
not look right on that. White gives both colours their best contrast and stands out from a dark row of tabs. On
a white tab only the triangles are seen.

The two colours mean the two directions and nothing else. When the app shows movements of stock (PR 10), out
and in have them too, each beside a word. The triangle in a heading that sorts stays black: a red ▼ beside
"Liste fiyatı" would read as a price that has fallen.

## Values

| Role | Value |
|---|---|
| Yellow: the bar, the login page's side, the message pages, a selected row, a row while it is pressed | #FFD100 |
| Page | #FFFFFF |
| Grey: the panel beside the list, a row under the pointer, a plain notice | #ECEFF1 |
| Lines / input border | #D3D8DC / #737B82 |
| Text and buttons / secondary text | #000000 / #565D63 |
| Button under the pointer | #333333 |
| Danger, and the word "Pasif" | #A80F1A, on #FDEAEA in a notice |
| ▼, stock going out / ▲, stock coming in | #C62A15 / #123A8C |
| Focus ring | 3 px black, 2 px away from the control. In the list it lies inside the edges of a row and of a heading, and right at the edge of the whole grid |
| Radius | 3 px, and 1 % of its width on a shelf label |
| Shadow, gradient, transparency | none, except the dialog's backdrop |
| Icons | 20 px, drawn with a line of 1.75 px that ends square |
| Text | Sofia Sans, 16 px / 1.4, weight 500; titles 800 |
| Codes in a list | Sofia Sans Condensed 700 |
| The label's code, the login page's sentence and the titles of the message pages | Sofia Sans Extra Condensed 850 |
| The label's price | Sofia Sans Extra Condensed 800 |

## The product page, for PR 7b2

- The bar carries the logo, the search field, the demo's words, the email and the sign-out button.
- The table has the code, the name, the list price with its currency, the unit and the reorder point. The
  selected row is yellow. Only an inactive product is marked, by the word "Pasif" and by a row in the grey of
  secondary text.
- The heading that sorts carries the logo's solid triangle, ▲ or ▼, in black. It is no icon.
- From about 1200 px a grey column stands on the right, up to the edge of the window. It holds the
  selected product's shelf label, its fields, "Kodu kopyala" and "Etiketi yazdır". It is not a card.
- Below that width a product opens as a page of its own, with the label on top.
- On a phone each product is two lines. 7b2 decided how RadzenDataGrid gets there: the same grid, laid out by
  its styles below 768 px, with the whole of a row as a link to the product's page.
- A long code's barcode is a grey band: at 50 characters, 585 modules share less than half of the label's
  width. 7b2 decided: a label draws one for a code of up to 20 characters.
- "Etiketi yazdır" is in the drawing, black beside the outlined "Kodu kopyala". The owner asked for it on
  2026-12-26, and PR 7b2b brings it.

## The label on paper, for PR 7b2b

- One product at a time, on a label of 100 by 50 mm, with nothing else on the paper. No list of labels to print
  at once.
- The printer's paper decides. A roll of that size is filled, and on a smaller one the label is smaller. On a
  sheet it stands in the upper left corner, at its real size, with a thin line to cut along.
- It is the label of the screen, arranged so that it can be used on a shelf. A long name takes two lines. The
  thinnest bar of the barcode is a quarter of a millimetre wide, whatever the label's size is, and both ends keep
  the empty space that a scanner needs. From 15 characters on, the price moves above the bars to make room for
  them. Where the whole barcode has no room, there is none.

## The window for a lost connection, for PR 7b4

The page does not send its reader to the login page when its connection is gone, because the session goes on. But
a counter that starts at five again and again says nothing. So the window goes through these steps, on top of
Blazor's own way to try again:

| When | What it says |
|---|---|
| The first 10 s or so | "Yeniden bağlanılıyor…", without a button |
| Up to about 50 s | "Sunucuya ulaşılamıyor. Birkaç saniyede bir yeniden deneniyor.", with the button "Şimdi dene" |
| After that | "Sunucuya ulaşılamıyor. 28 saniye sonra yeniden denenecek.", counting down, with the same button. An attempt can be seen for a second at least |
| After about 6 minutes | "Bağlantı kurulamadı", with "Yeniden dene", as before |

The logo's triangles take turns in the window: one of them is grey, then the other. In a reader's own colours
the grey is nearly the text's colour on a dark page, so the window needs another one there.

## What the look keeps away from

The pages should look made for a warehouse, and not like a template that any project could wear. The open
design skills that were compared on 2026-12-25 (Impeccable, Taste, Hallmark) list the usual signs of such
a template: a cream or beige page, one soft shadow under every card, cards inside cards, the same round
corners on boxes inside boxes, gradients, pills and status dots, small capitals above titles, an icon in a
tile, Inter, Roboto and the other default faces, and motion that nobody asked for.

A review of these pages measures them against that list as well. The author runs Impeccable's checker on
the rendered pages for it. The tool is no part of this repository, its build or its agents.
