Verdict: SECURITY_CLEAR
Reviewer: /security-review
Scope: whole branch
Range: 7d4a2763904611eabd14a12286fac53c2223cc6f..33f0592494ec62a451766594ee40ebe59e1b5e98
Head: 33f0592494ec62a451766594ee40ebe59e1b5e98

# Security Review: feat/pr7b1b-visual-identity

Range `7d4a2763904611eabd14a12286fac53c2223cc6f..33f0592494ec62a451766594ee40ebe59e1b5e98`.

**No HIGH or MEDIUM vulnerabilities found.** The review produced no candidate findings, so the false-positive filtering step had nothing to check. Everything below comes from reading code; the app was not run.

## What was examined, and why it was cleared

Paths are under `src/Envanex.Web/`.

- **Page access:** only the `@layout` lines changed among the pages' directives. `Login.razor:7`, `NotFound.razor:6` and `Error.razor:5` stay `[AllowAnonymous]`, `SignOut.razor:5` stays `[Authorize]`, and `Home.razor:5` keeps the `CanRead` policy. The login rate limit stays at `Login.razor:10`. No route was added. `Program.cs`, `Routes.razor`, the controllers and the authentication services are not in the diff.
- **New layouts (`LoginLayout.razor`, `MessageLayout.razor`):** they inject no service and make no authorization decision.
- **Shell sign-out form (`AccountActions.razor:12-16`):** still a POST to the fixed `sign-out` action with an antiforgery token and the same handler name. Only a CSS class was added. The handler (`SignOut.razor:37-45`) is unchanged.
- **Login form (`Login.razor:45-55,81-117`):** unchanged. The password is cleared before a failed form is rendered again. Both redirects go to the constant `/`, and no return URL is read, so there is no open redirect. The `notice` query value is only compared with a constant and never rendered.
- **Example labels on the login page (`LoginLayout.razor`):** the ten products are hardcoded. Nothing is read from the database, so an anonymous visitor sees no inventory data.
- **Shelf label (`ShelfLabel.razor:8-17,40-45`):** name, code, unit and price go through Razor's encoding, and the size class is one of three constants. Text that a user typed would be encoded too, which matters when PR 7b2 passes real products.
- **Barcode (`Code128.cs:41-68`):** the SVG path and view box are built only from integers. A character outside printable ASCII gives no barcode, and the input text never reaches the path.
- **Demo badge and email (`DemoBadge.razor`, `AccountActions.razor:11`):** the badge checks the same claim as before and shows no credentials. The email is encoded as text and as an attribute.
- **Skip link (`MainLayout.razor:43`):** the href is still the request's own path behind `./`, encoded as an attribute.
- **Error page (`Error.razor:9-14,24-25`):** shows a fixed message and a request or trace id, and no exception detail.
- **Scripts, styles and fonts:** no `MarkupString`, `innerHTML` or `eval(` was found in the web project. The four fonts are served locally, and no third-party script, stylesheet or font is loaded. The one new external address is a plain link to the GitHub repository (`LoginLayout.razor:28`). The deleted `app.js` only closed the old menu.
- **Secrets:** no key, password or token was added in the source files.

## Not checked

- Runtime behaviour: response headers, the antiforgery rejection, the redirects and the rendered HTML were not observed.
- The contents and origin of the binary files: `favicon.png` and the four `.woff2` fonts. That the fonts match the published npm packages is the author's statement.
- Part of the font licence text.
