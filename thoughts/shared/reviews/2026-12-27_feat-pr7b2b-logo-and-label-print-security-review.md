Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: af62a2480afbd6aec2753f103cc01948c770eb20..f1982eb1f0cdb4821a973d00ced713c3ef30f5db
Head: f1982eb1f0cdb4821a973d00ced713c3ef30f5db

# Security review: feat/pr7b2b-logo-and-label-print (af62a24..f1982eb)

**No findings.** I found no HIGH or MEDIUM vulnerability introduced by this PR.

The PR adds no endpoint, route, query, use case, permission, configuration key, package or secret. The new surface is one client-side click handler, one Razor component, one computed SVG attribute, print CSS and an icon.

## What was examined, and why it is safe

- **Product code into the HTML attribute** (`src/Envanex.Web/Components/Products/PrintLabel.razor:4`). `data-print-label="@Code"` is an ordinary Razor attribute expression, so it is encoded in the static render and set as an attribute value in the circuit. A code containing quotes or markup cannot leave the attribute.
- **Product code into the page title** (`src/Envanex.Web/wwwroot/app.js:206-214`). The value is read from `dataset.printLabel` and assigned to `Text.data` of existing text nodes. That is never parsed as HTML, so there is no DOM XSS. It is not used in a selector, URL or script.
- **Raw HTML sinks.** A search of `src/` for `MarkupString`, `AddMarkupContent`, `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write` and `eval(` found nothing. The `innerHTML` in `PrintLabelTests.cs` is test code only.
- **The SVG of the label** (`src/Envanex.Web/Components/Labels/ShelfLabel.razor:15-16, 57`).
  - The new `width` is a decimal computed from an integer module count, formatted with the invariant culture, plus `mm`.
  - The path data comes from numeric positions and widths only (`Code128.cs:52-63`). Characters outside printable ASCII give no barcode (`Code128.cs:41-44`).
  - Name, code, unit and price are encoded Razor text (`ShelfLabel.razor:10-11, 19`).
- **Event listeners** (`app.js:195-232`).
  - The click handler acts only on elements with `data-print-label`; only `PrintLabel.razor` emits that attribute.
  - The four listeners on the window do nothing but abort a controller. They read no key or pointer data and send nothing. The abort signal removes them.
  - A synthetic click could at most open the print dialog.
- **Authorization.** The button is rendered only through `ProductFacts.razor:22`, on two pages that keep `[Authorize(Policy = EnvanexPolicies.CanRead)]` (`ProductDetail.razor:9`, `ProductList.razor:11`). Printing makes no server call and shows only data the user already has on the page.
- **What remains after a session ends.**
  - `AuthorizeRouteView` still takes the page away (`Routes.razor:12-16`), and the script keeps no copy of the label.
  - Until the reader's next focus, pointer or key event, the script holds the old title's text and the `data-print` flag. Both are already known to that user and cross no privilege boundary.
  - Paper and PDF output are the deliberate result of the user's own action. A PDF is named after the product code, which is not a secret or PII.
- **Login page** (`LoginLayout.razor:36-53`). It shares `ShelfLabel`, but its products are hardcoded examples, so the change exposes no database content to anonymous visitors.
- **CSS and logo** (`app.css`, `ShelfLabel.razor.css`, `BrandMark.razor`, `ReconnectModal.razor` and their styles). Static content, with no external URLs and no user-controlled values. The print rules hide elements for layout and are not used as an access control.
- **Tests and markdown.** Excluded by the review rules. I read them in the diff and saw no credentials.

## Not checked

- `favicon.png` was viewed as an image only (red and blue triangles). The diff has no binary content, so its metadata and raw bytes were not inspected.
- Nothing was run: this was a static, read-only review. Real browser print dialogs and Blazor's title updates when a session ends during a print were judged from the source.
- I took the diff file as complete and did not compare it with git, since shell use was excluded.
